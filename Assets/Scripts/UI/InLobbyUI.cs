using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.Events;

public class InLobbyUI : MonoBehaviour
{
    enum MemberRole
    {
        Host = 0,
        Client = 1,
    }

    [SerializeField] private TMP_Text lobbyNameUIText;
    [SerializeField] private Transform playersListContainer;
    [SerializeField] private GameObject playerLobbyItemPrefab;
    [SerializeField] private Transform frontCover;
    [SerializeField] private UnityEvent OnLobbyExit;
    [SerializeField] private float pollingTime = 15f;
    private MemberRole memberRole;

    private LobbyManager _lobbyManager;
    private PlayerAuth _playerAuth;
    private bool _polling;
    private float _pollTimer;
    private LobbyEventCallbacks _callbacks;
    private List<IndexedPlayerData> _indexedPlayers;
    private void OnEnable()
    {
        _lobbyManager = LobbyManager.Instance;
        _playerAuth = PlayerAuth.Instance;
        _callbacks = new LobbyEventCallbacks();
        _indexedPlayers = new List<IndexedPlayerData>();
        ClearPlayerListContainer();
        Initialize();
    }

    private void OnDisable()
    {
        _polling = false;
        _pollTimer = pollingTime;
        ClearPlayerListContainer();
        frontCover.gameObject.SetActive(true);
    }

    private void Update()
    {
        // if (_polling)
        // {
        //     if (_pollTimer > 0f)
        //     {
        //         _pollTimer -= Time.deltaTime;
        //     }
        //     else
        //     {
        //         _pollTimer = pollingTime;
        //         await _lobbyManager.RefreshJoinedLobby();
        //         FillPlayersList();
        //     }
        // }
    }

    public async void LeaveLobbyButton()
    {
        if (await _lobbyManager.LeaveLobby())
        {
            OnLobbyExit?.Invoke();
        }
    }

    public async void ToggleReadyState()
    {
        var playerId = _playerAuth.PlayerId;
        var player = _lobbyManager.JoinedLobby.Players.Where(i => i.Id == playerId).FirstOrDefault();
        var playerData = player.Data;
        if (playerData != null)
        {
            var currentReadyState = playerData[LobbyManager.READY_STATE_KEY].Value;
            var newReadyState = (currentReadyState == LobbyManager.READY_STATE_POSITIVE) ? LobbyManager.READY_STATE_NEGATIVE : LobbyManager.READY_STATE_POSITIVE;
            await _lobbyManager.UpdatePlayerData(LobbyManager.READY_STATE_KEY, newReadyState);
        }
    }

    private async void Initialize()
    {
        frontCover.gameObject.SetActive(true);
        await Task.Delay(LobbyManager.RATE_LIMIT);
        frontCover.gameObject.SetActive(false);
        if (_lobbyManager.InLobby)
        {
            var lobbyName = _lobbyManager.JoinedLobby.Name;
            lobbyNameUIText.text = lobbyName;
            if (await _lobbyManager.RefreshJoinedLobby())
            {
                FillPlayersList();
                //_polling = true;
                //_pollTimer = pollingTime;
                if (await _lobbyManager.SubscribeToLobbyChangedEvent(_callbacks))
                {
                    Debug.Log("Assigning callbacks");
                    //_callbacks.LobbyChanged += OnLobbyCHanged;
                    _callbacks.LobbyDeleted += OnLobbyDeleted;
                    _callbacks.PlayerJoined += OnPlayerJoined;
                    _callbacks.PlayerLeft += OnPlayerLeft;
                    _callbacks.PlayerDataChanged += OnPlayerDataChanged;
                }
            }
        }
        else
        {
            Debug.LogWarning("Not in lobby");
            LogUI.Instance.SendLogInformation("NOT IN LOBBY", LogUI.MessageType.WARNING);
            OnLobbyExit?.Invoke();
        }
    }

    private void FillPlayersList()
    {
        ClearPlayerListContainer();
        var players = _lobbyManager.JoinedLobby.Players;
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            AddNewPlayer(i, player);
        }
    }

    private void ClearPlayerListContainer()
    {
        if (playersListContainer != null)
        {
            foreach (var indexedPlayer in _indexedPlayers)
            {
                if (indexedPlayer.PlayerItemUI != null)
                {
                    Destroy(indexedPlayer.PlayerItemUI.gameObject);
                }
            }
            var childrenTransform =
                playersListContainer.GetComponentsInChildren<Transform>(includeInactive: true)
                .Where(t => t != playersListContainer);
            foreach (var childTransform in childrenTransform)
            {
                Destroy(childTransform.gameObject);
            }
        }
    }

    private async void OnLobbyDeleted()
    {
        OnLobbyExit?.Invoke();
        await _lobbyManager.LeaveLobby();
    }

    private async void OnPlayerJoined(List<LobbyPlayerJoined> joinedPlayers)
    {
        if (await _lobbyManager.RefreshJoinedLobby())
        {
            if (joinedPlayers.Count == 0)
            {
                Debug.Log("Empty list");
            }
            foreach (var joinedPlayer in joinedPlayers)
            {
                if (joinedPlayer.Player == null)
                {
                    Debug.Log("Player is Null at " + joinedPlayer.PlayerIndex);
                }
                AddNewPlayer(joinedPlayer.PlayerIndex, joinedPlayer.Player);
            }
        }
    }

    private void OnPlayerLeft(List<int> playersLeftIndices)
    {
        foreach (var playerLeftIndex in playersLeftIndices)
        {
            var indexedPlayer = _indexedPlayers.Where(i => i.Index == playerLeftIndex).FirstOrDefault();
            if (indexedPlayer != null)
            {
                Destroy(indexedPlayer.PlayerItemUI.gameObject);
                _indexedPlayers.Remove(indexedPlayer);
            }
        }
    }

    private void AddNewPlayer(int index, Player joinedPlayer)
    {
        var readyState = "";
        var name = "";
        if (joinedPlayer.Data == null)
        {
            Debug.Log("NO DATA FOUND");
            return;
        }
        if (joinedPlayer.Data.TryGetValue(LobbyManager.READY_STATE_KEY, out PlayerDataObject readyDataObject))
        {
            readyState = readyDataObject.Value;
        }
        if (joinedPlayer.Data.TryGetValue(LobbyManager.READY_STATE_KEY, out PlayerDataObject nameDataObject))
        {
            name = nameDataObject.Value;
        }
        var indexedPlayer = new IndexedPlayerData
        {
            Index = index,
            Id = joinedPlayer.Id,
            Name = name,
            ReadyState = (readyState == LobbyManager.READY_STATE_POSITIVE) ? true : false,
        };
        if (playersListContainer != null)
        {
            var instantiatedItem = Instantiate(playerLobbyItemPrefab, playersListContainer);
            var playerListItem = instantiatedItem.GetComponent<PlayerLobbyItemUI>();
            playerListItem.SetPlayerLobbyItemDetails(indexedPlayer.Id, indexedPlayer.Name, indexedPlayer.ReadyState);
            indexedPlayer.PlayerItemUI = playerListItem;
        }
        _indexedPlayers.Add(indexedPlayer);
    }

    private void OnPlayerDataChanged(Dictionary<int, Dictionary<string, ChangedOrRemovedLobbyValue<PlayerDataObject>>> playersDataChangedDictionary)
    {
        foreach (var item in playersDataChangedDictionary)
        {
            var playerIndex = item.Key;
            var indexedPlayerToBeChanged = _indexedPlayers.Where(i => i.Index == playerIndex).FirstOrDefault();
            if (indexedPlayerToBeChanged != null)
            {
                foreach (var changedData in item.Value)
                {
                    if (changedData.Value.Changed)
                    {
                        var changedKey = changedData.Key;
                        var playerDataObject = changedData.Value.Value;
                        var newValue = playerDataObject.Value;
                        switch (changedKey)
                        {
                            case PlayerAuth.PLAYER_NAME_KEY:
                                indexedPlayerToBeChanged.Name = newValue;
                                break;
                            case LobbyManager.READY_STATE_KEY:
                                indexedPlayerToBeChanged.ReadyState = (newValue == LobbyManager.READY_STATE_POSITIVE) ? true : false;
                                break;
                            default: break;
                        }
                        var indexedPlayerUIItem = indexedPlayerToBeChanged.PlayerItemUI;
                        if (indexedPlayerUIItem != null)
                        {
                            indexedPlayerUIItem.SetPlayerLobbyItemDetails(
                                indexedPlayerToBeChanged.Id, indexedPlayerToBeChanged.Name, indexedPlayerToBeChanged.ReadyState);
                        }
                    }
                }
            }

        }
    }

    private class IndexedPlayerData
    {
        public int Index;
        public string Id;
        public string Name;
        public bool ReadyState;
        public PlayerLobbyItemUI PlayerItemUI;
    }
}
