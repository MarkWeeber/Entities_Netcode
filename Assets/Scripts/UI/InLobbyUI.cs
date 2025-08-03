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
    [SerializeField] private TMP_Text lobbyNameUIText;
    [SerializeField] private Transform playersListContainer;
    [SerializeField] private GameObject playerLobbyItemPrefab;
    [SerializeField] private Transform frontCover;
    [SerializeField] private UnityEvent OnLobbyExit;
    private LobbyManager _lobbyManager;
    private PlayerAuth _playerAuth;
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
        ClearPlayerListContainer();
        frontCover.gameObject.SetActive(true);
        _callbacks = new LobbyEventCallbacks();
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
        var currentPlayerId = _playerAuth.PlayerId;
        var currentIndexedPlayerItem = _indexedPlayers.Where(i => i.Id == currentPlayerId).FirstOrDefault();
        if (currentIndexedPlayerItem != null)
        {
            currentIndexedPlayerItem.ReadyState = !currentIndexedPlayerItem.ReadyState;
            currentIndexedPlayerItem.SetPlayerItemWithCurrentData();
            await _lobbyManager.ToggleReadyState();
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
            FillPlayersList();
            if (await _lobbyManager.SubscribeToLobbyChangedEvent(_callbacks))
            {
                Debug.Log("Assigning callbacks");
                _callbacks.LobbyChanged += OnLobbyChanged;
                _callbacks.KickedFromLobby += OnKickedFromLobby;
                _callbacks.LobbyDeleted += OnLobbyDeleted;
                _callbacks.PlayerJoined += OnPlayerJoined;
                _callbacks.PlayerLeft += OnPlayerLeft;
                _callbacks.PlayerDataChanged += OnPlayerDataChanged;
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

    private void OnLobbyChanged(ILobbyChanges changes)
    {
        try
        {
            changes.ApplyToLobby(_lobbyManager.JoinedLobby);

            // Handle player leaves (including crashes)
            if (changes.PlayerLeft.Value != null && changes.PlayerLeft.Value.Count > 0)
            {
                Debug.Log("Some players left during lobby change, their count is: " + changes.PlayerLeft.Value.Count);
                foreach (var left in changes.PlayerLeft.Value)
                {
                    Debug.Log("Left Values: " + left);
                    // Update your UI here
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing lobby changes: {e.Message}");
        }
    }

    private void OnKickedFromLobby()
    {
        OnLobbyExit?.Invoke();
    }

    private void OnLobbyDeleted()
    {
        OnLobbyExit?.Invoke();
    }

    private void OnPlayerJoined(List<LobbyPlayerJoined> joinedPlayers)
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
        if (joinedPlayer.Data.TryGetValue(PlayerAuth.PLAYER_NAME_KEY, out PlayerDataObject nameDataObject))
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
            indexedPlayer.PlayerItemUI = playerListItem;
            indexedPlayer.SetPlayerItemWithCurrentData();
        }
        _indexedPlayers.Add(indexedPlayer);
    }

    private void OnPlayerDataChanged(
        Dictionary<int,
                        Dictionary<string, ChangedOrRemovedLobbyValue<PlayerDataObject>>
                    > playersDataChangedDictionary)
    {
        Debug.Log("CALLBACK REACHED");
        foreach (var item in playersDataChangedDictionary)
        {
            var playerIndex = item.Key;
            var indexedPlayerToBeChanged = _indexedPlayers.Where(i => i.Index == playerIndex).FirstOrDefault();
            if (indexedPlayerToBeChanged != null) // matching player found
            {
                Debug.Log("PLAYER FOUND");
                foreach (var changedData in item.Value) // circulate over changes
                {
                    var changedKey = changedData.Key;
                    var playerDataObject = changedData.Value.Value;
                    var newValue = playerDataObject.Value;
                    Debug.Log("Changed value found " + newValue + " key " + changedKey);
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
                    indexedPlayerToBeChanged.SetPlayerItemWithCurrentData();
                }
            }
            else
            {
                Debug.Log("PLAYER NOT FOUND");
            }

        }
    }

    [Serializable]
    private class IndexedPlayerData
    {
        public int Index;
        public string Id;
        public string Name;
        public bool ReadyState;
        public PlayerLobbyItemUI PlayerItemUI;
        public void SetPlayerItemWithCurrentData()
        {
            if (PlayerItemUI != null)
            {
                PlayerItemUI.SetPlayerLobbyItemDetails(Id, Name, ReadyState);
            }
        }
    }
}
