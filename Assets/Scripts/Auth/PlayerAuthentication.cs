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

    public void SetPlayerName(TMP_InputField textMeshProInputField)
    {
        var text = textMeshProInputField.text;
        Debug.Log(text);
        if (string.IsNullOrEmpty(text) || text.Length < 1)
        {
            LogUI.Instance.SendLogInformation("PLEASE GIVE PLAYER NAME", LogUI.MessageType.NOTE);
            Debug.Log("CHECK");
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
            try
            {
                await UnityServices.InitializeAsync();
            }
            catch (System.Exception e)
            {
                Debug.LogError("Failed to sign in anonymously: " + e.Message);
                LogUI.Instance.SendLogInformation("UGS SERVICES INIT FAILED", LogUI.MessageType.ERROR);
            }
            LogUI.Instance.SendLogInformation("UGS SERVICES INIT SUCCESS", LogUI.MessageType.SUCCESS);
        }
    }

    private async Task SignInAnonymously()
    {
        if (AuthenticationService.Instance.IsSignedIn)
        {
            Debug.LogWarning("Already signed-in");
            LogUI.Instance.SendLogInformation("ALREADY SIGNED-IN", LogUI.MessageType.WARNING);
            return;
        }
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to sign in anonymously: " + ex.Message);
            LogUI.Instance.SendLogInformation("FAILED TO SING-IN", LogUI.MessageType.ERROR);
        }
        LogUI.Instance.SendLogInformation("SIGN-IN SUCCESS", LogUI.MessageType.SUCCESS);
    }
}