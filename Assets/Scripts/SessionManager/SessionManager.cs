using System;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using System.Threading.Tasks;
using System.Collections.Generic;

/// <summary>
/// monobehaviour to create sessions
/// sessions are same as lobby + relay
/// lobby was deprecitaed so this is the new way of creating and joining
/// </summary>
public class SessionManager : SingletonBehaviour<SessionManager>
{
    const string playerNamePropertyKey = "playerName";

    [SerializeField] private int _maxPlayers = 4;

    private ISession activeSession;
    public ISession ActiveSession
    {
        get => activeSession;
        set
        {
            activeSession = value;
            if (activeSession != null)
            {
                SubsribeToEvents();
            }
            else
            {
                UnsubsribeToEvents();
            }
        }
    }


    private async void Start()
    {
        //await InitializeServices();
    }

    private async Task InitializeServices()
    {
        try
        {
            await UnityServices.InitializeAsync(); // initialize UGS
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private async Task<Dictionary<string, PlayerProperty>> GetPlayerPropertios()
    {
        var playerName = await AuthenticationService.Instance.GetPlayerNameAsync();
        var playerNameProperty = new PlayerProperty(playerName, VisibilityPropertyOptions.Member);
        return new Dictionary<string, PlayerProperty> { { playerNamePropertyKey, playerNameProperty } };
    }

    public async void StartSessionAsHost()
    {
        var playerProperties = await GetPlayerPropertios();
        var options = new SessionOptions
        {
            MaxPlayers = _maxPlayers,
            IsLocked = false,
            IsPrivate = false,
            PlayerProperties = playerProperties
        }.WithRelayNetwork();
        ActiveSession = await MultiplayerService.Instance.CreateSessionAsync(options);
        Debug.Log($"Session id: {ActiveSession.Id} created! Join code: {ActiveSession.Code}");
    }

    public async Task JoinSessionById(string sessionId)
    {
        ActiveSession = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId);
        Debug.Log($"Joined to session with Id: {ActiveSession.Id}, which has Join code of: {ActiveSession.Code}");
    }

    public async Task JoinSessionByCode(string sessionCode)
    {
        ActiveSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(sessionCode);
        Debug.Log($"Joined to session with Id: {ActiveSession.Id}");
    }

    public async Task KickPlayer(string playerId)
    {
        if (ActiveSession.IsHost)
        {
            await ActiveSession.AsHost().RemovePlayerAsync(playerId);
        }
    }

    public async Task<IList<ISessionInfo>> QuerySessions()
    {
        var sessionQueryOptions = new QuerySessionsOptions();
        var results = await MultiplayerService.Instance.QuerySessionsAsync(sessionQueryOptions);
        return results.Sessions;
    }

    public async Task LeaveSessions()
    {
        if (ActiveSession != null)
        {
            try
            {
                await ActiveSession.LeaveAsync();
            }
            catch
            {
                // ignore, as we need to just leave session
            }
            finally
            {
                ActiveSession = null;
            }
        }
    }

    private void SubsribeToEvents()
    {
        ActiveSession.Changed += ActiveSessionChanged;
        ActiveSession.PlayerJoined += ActiveSessionPlayerJoined;
        ActiveSession.PlayerLeaving += ActiveSessionPlayerLeft;
        ActiveSession.Deleted += ActiveSessionDeleted;
        ActiveSession.PlayerPropertiesChanged += ActiveSessionPlayerPropertiesChanged;
    }

    private void UnsubsribeToEvents()
    {
        ActiveSession.Changed += ActiveSessionChanged;
        ActiveSession.PlayerJoined += ActiveSessionPlayerJoined;
        ActiveSession.PlayerLeaving += ActiveSessionPlayerLeft;
        ActiveSession.Deleted += ActiveSessionDeleted;
        ActiveSession.PlayerPropertiesChanged += ActiveSessionPlayerPropertiesChanged;
    }

    private void ActiveSessionPlayerPropertiesChanged()
    {
        
    }

    private void ActiveSessionDeleted()
    {
        
    }

    private void ActiveSessionPlayerLeft(string obj)
    {
        
    }

    private void ActiveSessionPlayerJoined(string obj)
    {
        
    }

    private void ActiveSessionChanged()
    {
        
    }
}

