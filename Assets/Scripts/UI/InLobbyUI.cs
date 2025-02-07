using System.Linq;
using TMPro;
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
    [SerializeField] private UnityEvent OnLobbyExit;

    private MemberRole memberRole;
    // look if joined lobby is valid
    // if no connection or no joined lobby return to lobby list with log message
    // if joined lobby is valid then check if it's host or not
    // if it's host then send regular heartbeats
    // it it's not a host then...

    private LobbyManager lobbyManager;
    private PlayerAuth playerAuth;

    private void OnEnable()
    {
        lobbyManager = LobbyManager.Instance;
        playerAuth = PlayerAuth.Instance;
        if (lobbyManager.JoinedLobby != null)
        {
            // plot lobby name
            var lobbyName = lobbyManager.JoinedLobby.Name;
            lobbyNameUIText.text = lobbyName;
            // plot lobby joined players
            FillPlayersList();
            // assign callbacks
        }
        else
        {
            Debug.LogWarning("Not in lobby");
            LogUI.Instance.SendLogInformation("NOT IN LOBBY", LogUI.MessageType.WARNING);
            OnLobbyExit?.Invoke();
        }
    }

    public async void LeaveLobbyButton()
    {
        if (await lobbyManager.LeaveLobby())
        {
            OnLobbyExit?.Invoke();
        }

    }

    private void FillPlayersList()
    {
        ClearPlayerListContainer();
        foreach (var player in lobbyManager.JoinedLobby.Players)
        {
            var playerId = player.Id;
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
