using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class PlayerAuthentication : SingletonBehaviour<PlayerAuthentication>
{
    public const string PLAYER_NAME_KEY = "PlayerName";
    [SerializeField] private TMP_InputField playerInputText;
    private Player _player;
    public Player Player { get => _player; }
    private string _playerName;

    protected override void Awake()
    {
        base.Awake();
        _player = new Player();
        _player.Data = new Dictionary<string, PlayerDataObject>();

    }

    private void Start()
    {
        RetreivePlayerPrefs();
    }

    private void RetreivePlayerPrefs()
    {
        if (PlayerPrefs.HasKey(PLAYER_NAME_KEY))
        {
            _playerName = PlayerPrefs.GetString(PLAYER_NAME_KEY);
            UpdatePlayerData();
            if (playerInputText != null)
            {
                Debug.Log("CHECK " + _playerName);
                //playerInputText.SetText($"{_playerName.ToString()}");
                //playerInputText.text = $"{_playerName}";
                playerInputText.text = _playerName;
            }
        }
    }

    private void SavePlayerPrefs()
    {
        PlayerPrefs.SetString(PLAYER_NAME_KEY, _playerName);
        PlayerPrefs.Save();
    }

    private void UpdatePlayerData()
    {
        _player.Data.AddOrUpdate(PLAYER_NAME_KEY, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, _playerName));
    }

    public void SetPlayerName(TMP_Text textMeshPro)
    {
        var text = textMeshPro.text;
        if (string.IsNullOrEmpty(text))
        {
            // LOG MESSAGE ABOUT EMPTY INPUT FIELD
        }
        else
        {
            _playerName = text;
            UpdatePlayerData();
            SavePlayerPrefs();
            Authenticate();
        }

    }

    private async void Authenticate()
    {
        await Initialize();
        await SignInAnonymously();
    }

    private async Task Initialize()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            await UnityServices.InitializeAsync();
        }
    }

    private async Task SignInAnonymously()
    {
        if (AuthenticationService.Instance.IsSignedIn)
        {
            Debug.LogWarning("Already signed-in");
            return;
        }
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to sign in anonymously: " + ex.Message);
        }
    }
}