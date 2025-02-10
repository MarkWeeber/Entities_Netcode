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
    private Task _rateLimit = Task.Delay(TimeSpan.FromSeconds(1f));
    private LobbyEventCallbacks _callbacks;

    private void OnEnable()
    {
        _lobbyManager = LobbyManager.Instance;
        _playerAuth = PlayerAuth.Instance;
        _callbacks = new LobbyEventCallbacks();
        Initialize();
    }

    private void OnDisable()
    {
        _polling = false;
        _pollTimer = pollingTime;
        ClearPlayerListContainer();
        frontCover.gameObject.SetActive(true);
    }

    private async void Update()
    {
        if (_polling)
        {
            if (_pollTimer > 0f)
            {
                _pollTimer -= Time.deltaTime;
            }
            else
            {
                _pollTimer = pollingTime;
                await _lobbyManager.RefreshJoinedLobby();
                FillPlayersList();
            }
        }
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
                ClearPlayerListContainer();
                foreach (var player in _lobbyManager.JoinedLobby.Players)
                {
                    AddNewPlayer(player);
                }
                //_polling = true;
                _pollTimer = pollingTime;
                if (await _lobbyManager.SubscribeToLobbyChangedEvent(_callbacks))
                {
                    Debug.Log("Assigning callbacks");
                    //_callbacks.LobbyChanged += OnLobbyCHanged;
                    _callbacks.LobbyDeleted += OnLobbyDeleted;
                    _callbacks.PlayerJoined += OnPlayerJoined;
                    _callbacks.PlayerLeft += OnPlayerLeft;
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
        foreach (var player in _lobbyManager.JoinedLobby.Players)
        {
            AddNewPlayer(player);
        }
    }

    private void ClearPlayerListContainer()
    {
        if (playersListContainer != null)
        {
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

    private void OnPlayerJoined(List<LobbyPlayerJoined> joinedPlayers)
    {
        foreach (var joinedPlayer in joinedPlayers)
        {
            AddNewPlayer(joinedPlayer.Player);
        }
    }

    private void OnPlayerLeft(List<int> list)
    {
        
    }

    private void AddNewPlayer(Player joinedPlayer)
    {
        var playerId = joinedPlayer.Id;
        var playerData = joinedPlayer.Data;
        if (playerData == null)
        {
            Debug.LogWarning("Player data is null");
            return;
        }
        var playerName = joinedPlayer.Data[PlayerAuth.PLAYER_NAME_KEY].Value;
        var readyState = joinedPlayer.Data[LobbyManager.READY_STATE_KEY].Value;
        var playerIsReady = (readyState == LobbyManager.READY_STATE_POSITIVE) ? true : false;
        if (playersListContainer != null)
        {
            var instantiatedItem = Instantiate(playerLobbyItemPrefab, playersListContainer);
            var playerListItem = instantiatedItem.GetComponent<PlayerLobbyItemUI>();
            playerListItem.SetPlayerLobbyItemDetails(playerId, playerName, playerIsReady);
        }
    }
}
