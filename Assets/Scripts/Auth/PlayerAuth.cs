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
    private string _playerName;
    public string PlayerName { get => _playerName; }

    public string PlayerId { get => AuthenticationService.Instance.PlayerId; }

    public void UpdatePlayerName(string playerName)
    {
        _playerName = playerName;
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