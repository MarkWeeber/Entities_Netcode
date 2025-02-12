using System.Linq;
using TMPro;
using UnityEngine;
public class LobbyListUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField lobbyNameInputText;
    [SerializeField] private GameObject lobbyItemUIPrefab;
    [SerializeField] private Transform lobbyListContentContainer;
    private LobbyManager _lobbyManager;
    private LobbyDataProvider _lobbyDataProvider;
    private string selectedLobbyId;
    public LobbyItemUISelectDelegate OnLobbyItemSelected;

    private void Start()
    {
        _lobbyManager = LobbyManager.Instance;
        _lobbyDataProvider = LobbyDataProvider.Instance;
        RetreivePrefsOnLobbyName();
    }

    public async void RetreiveLobbyList()
    {
        if (await _lobbyDataProvider.GetLobbiesList())
        {
            UpdateLobbiesList();
        }
    }

    public async void CreateLobbyButton(ButtonOnclickUI button = null)
    {
        var lobbyName = lobbyNameInputText.text;
        if (string.IsNullOrEmpty(lobbyName) || lobbyName.Length < 1)
        {
            LogUI.Instance.SendLogInformation("PLEASE GIVE LOBBY NAME", LogUI.MessageType.NOTE);
        }
        else
        {
            SaveLobbyNamePrefs(lobbyName);
            if (await _lobbyManager.CreateLobby(lobbyName))
            {
                button?.ApproveAction();
            }
        }
    }

    public async void JoinSelectedLobby(ButtonOnclickUI button = null)
    {
        if (selectedLobbyId == string.Empty)
        {
            LogUI.Instance.SendLogInformation("PLEASE SELECT LOBBY", LogUI.MessageType.NOTE);
        }
        else
        {
            if (await _lobbyManager.JoinLobbyByID(selectedLobbyId))
            {
                button?.ApproveAction();
            }
        }
    }

    private void ClearLobbyListContainer()
    {
        selectedLobbyId = string.Empty;
        if (lobbyListContentContainer != null)
        {
            var childrenTransform =
                lobbyListContentContainer.GetComponentsInChildren<Transform>(includeInactive: true)
                .Where(t => t != lobbyListContentContainer);
            foreach (var childTransform in childrenTransform)
            {
                Destroy(childTransform.gameObject);
            }
        }
    }

    private void UpdateLobbiesList()
    {
        ClearLobbyListContainer();
        if (_lobbyDataProvider.ListedLobbies.Count > 0 && lobbyItemUIPrefab != null && lobbyListContentContainer != null)
        {
            foreach (var lobby in _lobbyDataProvider.ListedLobbies)
            {
                var playerCount = lobby.Players.Count;
                var maxPlayerCount = lobby.MaxPlayers;
                var instantiatedItem = GameObject.Instantiate(lobbyItemUIPrefab, lobbyListContentContainer);
                var lobbyItemUI = instantiatedItem.GetComponent<LobbyItemUI>();
                lobbyItemUI.SetLobbyItemDetails(lobby.Id, lobby.Name, playerCount.ToString() + " / " + maxPlayerCount.ToString());
                lobbyItemUI.OnPointerClickedEvent += LobbyItemSelected;
                OnLobbyItemSelected += lobbyItemUI.OnLobbySelected;
            }
        }
    }

    private void LobbyItemSelected(LobbyItemUI lobbyItemUI)
    {
        selectedLobbyId = lobbyItemUI.LobbyId;
        OnLobbyItemSelected?.Invoke(lobbyItemUI);
    }

    private void SaveLobbyNamePrefs(string lobbyName)
    {
        PlayerPrefs.SetString(LobbyManager.LOBBY_NAME_KEY, lobbyName);
        PlayerPrefs.Save();
    }

    private void RetreivePrefsOnLobbyName()
    {
        if (PlayerPrefs.HasKey(LobbyManager.LOBBY_NAME_KEY))
        {
            var lobbyName = PlayerPrefs.GetString(LobbyManager.LOBBY_NAME_KEY);
            if (lobbyNameInputText != null)
            {
                lobbyNameInputText.text = lobbyName;
            }
        }
    }

    private void OnDestroy()
    {
        if (OnLobbyItemSelected != null)
        {
            foreach (LobbyItemUISelectDelegate subscriber in OnLobbyItemSelected.GetInvocationList())
            {
                OnLobbyItemSelected -= subscriber;
            }
        }
    }
}
