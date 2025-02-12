using System.Linq;
using TMPro;
using UnityEngine;
public class LobbyListUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField _lobbyNameInputText;
    [SerializeField] private GameObject _lobbyItemUIPrefab;
    [SerializeField] private Transform _lobbyListContentContainer;
    private LobbyManager _lobbyManager;
    private LobbyDataProvider _lobbyDataProvider;
    private string _selectedLobbyId;
    public LobbyItemUISelectDelegate OnLobbyItemSelected;

    private void Start()
    {
        _lobbyManager = LobbyManager.Instance;
        _lobbyDataProvider = LobbyDataProvider.Instance;
        RetreivePrefsOnLobbyName();
    }

    private void OnEnable()
    {
        _selectedLobbyId = "";
        ClearLobbyListContainer();
    }

    private void OnDisable()
    {
        _selectedLobbyId = "";
        ClearLobbyListContainer();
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
        var lobbyName = _lobbyNameInputText.text;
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
        if (_selectedLobbyId == string.Empty)
        {
            LogUI.Instance.SendLogInformation("PLEASE SELECT LOBBY", LogUI.MessageType.NOTE);
        }
        else
        {
            if (await _lobbyManager.JoinLobbyByID(_selectedLobbyId))
            {
                button?.ApproveAction();
            }
        }
    }

    private void ClearLobbyListContainer()
    {
        _selectedLobbyId = string.Empty;
        if (_lobbyListContentContainer != null)
        {
            var childrenTransform =
                _lobbyListContentContainer.GetComponentsInChildren<Transform>(includeInactive: true)
                .Where(t => t != _lobbyListContentContainer);
            foreach (var childTransform in childrenTransform)
            {
                Destroy(childTransform.gameObject);
            }
        }
    }

    private void UpdateLobbiesList()
    {
        ClearLobbyListContainer();
        if (_lobbyDataProvider.ListedLobbies.Count > 0 && _lobbyItemUIPrefab != null && _lobbyListContentContainer != null)
        {
            foreach (var lobby in _lobbyDataProvider.ListedLobbies)
            {
                var playerCount = lobby.Players.Count;
                var maxPlayerCount = lobby.MaxPlayers;
                var instantiatedItem = GameObject.Instantiate(_lobbyItemUIPrefab, _lobbyListContentContainer);
                var lobbyItemUI = instantiatedItem.GetComponent<LobbyItemUI>();
                lobbyItemUI.SetLobbyItemDetails(lobby.Id, lobby.Name, playerCount.ToString() + " / " + maxPlayerCount.ToString());
                lobbyItemUI.OnPointerClickedEvent += LobbyItemSelected;
                OnLobbyItemSelected += lobbyItemUI.OnLobbySelected;
            }
        }
    }

    private void LobbyItemSelected(LobbyItemUI lobbyItemUI)
    {
        _selectedLobbyId = lobbyItemUI.LobbyId;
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
            if (_lobbyNameInputText != null)
            {
                _lobbyNameInputText.text = lobbyName;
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
