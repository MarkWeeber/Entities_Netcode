using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class PlayerAuth : Singleton<PlayerAuth>, IDisposable
{
    public const string PLAYER_NAME_KEY = "PlayerName";    
    private bool authenticating;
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
    public string PlayerId { get => AuthenticationService.Instance.PlayerId; }

    public void UpdatePlayerNameData(string playerName)
    {
        CheckDataInitialized();
        _player.Data.AddOrUpdate(PLAYER_NAME_KEY, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName));
        _player.Data.AddOrUpdate(
            LobbyManager.READY_STATE_KEY, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, LobbyManager.READY_STATE_NEGATIVE));
    }

    public async Task<bool> Authenticate()
    {
        if (authenticating)
        {
            return false;
        }
        authenticating = true;
        bool initResult = await Initialize();
        bool signInResult = await SignInAnonymously();
        authenticating = false;
        return initResult && signInResult;
    }

    private void CheckDataInitialized()
    {
        if (_player == null)
        {
            _player = new Player();
            _player.Data = new Dictionary<string, PlayerDataObject>();
        }
    }

    private async Task<bool> Initialize()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            try
            {
                await UnityServices.InitializeAsync();
                LogUI.Instance.SendLogInformation("UGS SERVICES INIT SUCCESS", LogUI.MessageType.SUCCESS);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError("Failed to sign in anonymously: " + e.Message);
                LogUI.Instance.SendLogInformation("UGS SERVICES INIT FAILED", LogUI.MessageType.ERROR);
                return false;
            }
        }
        return false;
    }

    private async Task<bool> SignInAnonymously()
    {
        if (AuthenticationService.Instance.IsSignedIn)
        {
            Debug.LogWarning("Already signed-in");
            LogUI.Instance.SendLogInformation("ALREADY SIGNED-IN", LogUI.MessageType.WARNING);
            return false;
        }
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            LogUI.Instance.SendLogInformation("SIGN-IN SUCCESS", LogUI.MessageType.SUCCESS);
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to sign in anonymously: " + ex.Message);
            LogUI.Instance.SendLogInformation("FAILED TO SING-IN", LogUI.MessageType.ERROR);
        }
        return false;
    }

    public void Dispose()
    {
        
    }
}