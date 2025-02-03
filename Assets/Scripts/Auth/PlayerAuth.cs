using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class PlayerAuth : Singleton<PlayerAuth>
{
    public const string PLAYER_NAME_KEY = "PlayerName";
    [SerializeField] private TMP_InputField playerInputText;
    private Player _player;
    public Player Player
    {
        get
        {
            if (_player == null)
            {
                _player = new Player();
                _player.Data = new Dictionary<string, PlayerDataObject>();
                return _player;
            }
            else
            {
                return _player;
            }
        }
        private set => _player = value;
    }

    public void UpdatePlayerData(string playerName)
    {
        if (_player == null)
        {
            _player = new Player();
            _player.Data = new Dictionary<string, PlayerDataObject>();
        }
        _player.Data.AddOrUpdate(PLAYER_NAME_KEY, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName));
    }

    public async void Authenticate()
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