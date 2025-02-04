using System.Threading.Tasks;
using TMPro;
using Unity.Services.Lobbies.Models;
using UnityEngine;
public class LobbyUI : MonoBehaviour
{
    public const string PLAYER_NAME_KEY = "PlayerName";
    public const string LOBBY_NAME_KEY = "LobyName";
    [SerializeField] private TMP_InputField playerInputText;
    [SerializeField] private TMP_InputField lobbyNameInputText;
    [SerializeField] private GameObject lobbyItemUIPrefab;
    [SerializeField] private Transform lobbyListContentContainer;
    private PlayerAuth playerAuth;
    private LobbyManager lobbyManager;

    private void Start()
    {
        playerAuth = PlayerAuth.Instance;
        lobbyManager = LobbyManager.Instance;
        RetreivePlayerPrefs();
    }

    private void RetreivePlayerPrefs()
    {
        if (PlayerPrefs.HasKey(PLAYER_NAME_KEY))
        {
            var playerName = PlayerPrefs.GetString(PLAYER_NAME_KEY);
            playerAuth.UpdatePlayerData(playerName);
            if (playerInputText != null)
            {
                playerInputText.text = playerName;
            }
        }
    }

    public async void EnterPlayer(ButtonOnclickUI button = null)
    {
        var text = playerInputText.text;
        if (string.IsNullOrEmpty(text) || text.Length < 1)
        {
            LogUI.Instance.SendLogInformation("PLEASE GIVE PLAYER NAME", LogUI.MessageType.NOTE);
        }
        else
        {
            playerAuth.UpdatePlayerData(text);
            SavePlayerNamePrefs(text);
            if (await playerAuth.Authenticate())
            {
                button?.ApproveAction();
            }
        }
    }

    public void RetreiveLobbyList()
    {

    }

    public async void CreateLobby(ButtonOnclickUI button = null)
    {
        var lobbyName = lobbyNameInputText.text;
        if (string.IsNullOrEmpty(lobbyName) || lobbyName.Length < 1)
        {
            LogUI.Instance.SendLogInformation("PLEASE GIVE LOBBY NAME", LogUI.MessageType.NOTE);
        }
        else
        {
            if (await lobbyManager.CreateLobby(lobbyName))
            {
                button?.ApproveAction();
            }
        }
    }

    private void SavePlayerNamePrefs(string playerName)
    {
        PlayerPrefs.SetString(PLAYER_NAME_KEY, playerName);
        PlayerPrefs.Save();
    }

    private void SaveLobbyNamePrefs(string lobbyName)
    {
        PlayerPrefs.SetString(LOBBY_NAME_KEY, lobbyName);
        PlayerPrefs.Save();
    }

}
