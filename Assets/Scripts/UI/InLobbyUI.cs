using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Lobbies;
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
    private MemberRole memberRole;
    // look if joined lobby is valid
    // if no connection or no joined lobby return to lobby list with log message
    // if joined lobby is valid then check if it's host or not
    // if it's host then send regular heartbeats
    // it it's not a host then...

    private LobbyManager _lobbyManager;
    private PlayerAuth _playerAuth;
    private bool _polling;
    private float _pollTimer = 5f;
    private Task _rateLimit = Task.Delay(TimeSpan.FromSeconds(1f));

    private void OnEnable()
    {
        _lobbyManager = LobbyManager.Instance;
        _playerAuth = PlayerAuth.Instance;
        Initialize();
    }

    private void OnDisable()
    {
        _polling = false;
        _pollTimer = 5f;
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
                _pollTimer = 5f;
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

    }

    private async void Initialize()
    {
        frontCover.gameObject.SetActive(true);
        await Task.Delay(LobbyManager.RATE_LIMIT);
        frontCover.gameObject.SetActive(false);
        if (_lobbyManager.InLobby)
        {
            // plot lobby name
            var lobbyName = _lobbyManager.JoinedLobby.Name;
            lobbyNameUIText.text = lobbyName;
            if (await _lobbyManager.RefreshJoinedLobby())
            {
                // plot lobby joined players
                FillPlayersList();
                // make coroutine to periodically poll lobby
                _polling = true;
                _pollTimer = 5f;
                // assign callbacks    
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
            var playerId = player.Id;
            Debug.Log("Player ID: " + playerId.ToString());
            var playerData = player.Data;
            if (playerData == null)
            {
                Debug.LogWarning("Player data is null");
                return;
            }
            var playerName = player.Data[PlayerAuth.PLAYER_NAME_KEY].Value;
            var readyState = player.Data[LobbyManager.READY_STATE_KEY].Value;
            if (playersListContainer != null)
            {
                var instantiatedItem = Instantiate(playerLobbyItemPrefab, playersListContainer);
                var playerListItem = instantiatedItem.GetComponent<PlayerLobbyItemUI>();
                playerListItem.SetPlayerLobbyItemDetails(playerId, playerName, readyState);
            }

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


}
