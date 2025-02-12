using UnityEngine;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Unity.Services.Authentication;
using System.Linq;
using RateLimiter;
using ComposableAsync;

public class LobbyManager : SingletonInitializer<LobbyManager>, IDisposable, IInitializer
{
    public const int MAX_PLAYERS = 4;
    public const int RATE_LIMIT = 1100;
    public const int HEARTBEAT_RATE_LIMIT = 8000;
    public const string LOBBY_NAME_KEY = "LobyName";
    public const string READY_STATE_KEY = "ReadyState";
    public const string READY_STATE_POSITIVE = "READY";
    public const string READY_STATE_NEGATIVE = "NOT READY";
    private ServiceRateLimiter _heartBeatCooldown;
    private Task _heartBeatTask;
    private Lobby _joinedLobby;
    private string _busyBy;
    public Lobby JoinedLobby { get => _joinedLobby; }
    public bool InLobby { get => (_joinedLobby != null) ? true : false; }
    private TimeLimiter _timeLimiter;
    public TimeLimiter TimeLimiter { get => _timeLimiter; }
    private PlayerAuth _playerAuth;

    public void Initialize()
    {
        _playerAuth = PlayerAuth.Instance;
        _heartBeatCooldown = new ServiceRateLimiter(5, 30);
        _busyBy = "";
        _timeLimiter = TimeLimiter.GetFromMaxCountByInterval(1, TimeSpan.FromMilliseconds(RATE_LIMIT));
    }

    public void SetNewLobby(Lobby newLobby)
    {
        _joinedLobby = newLobby;
    }

    public async Task<bool> CreateLobby(string lobbyName) // it also automatically joins the host
    {
        if (_busyBy == "CreateLobby")
        {
            return false;
        }
        _busyBy = "CreateLobby";
        await _timeLimiter;
        try
        {
            var createLobbyOptions = new CreateLobbyOptions
            {
                Player = new Player(
                    id: _playerAuth.PlayerId,
                    data: CreateInitialPlayerData()),
            };
            _joinedLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, MAX_PLAYERS, createLobbyOptions);
            LogUI.Instance.SendLogInformation("LOBBY CREATED", LogUI.MessageType.SUCCESS);
            _busyBy = "";
            //await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            StartHeartBeat();
            return true;
        }
        catch (LobbyServiceException e)
        {
            ManageLobbyExceptions(e);
            _busyBy = "";
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError("Create Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY CREATE ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return false;
        }
    }

    public async Task<bool> JoinLobbyByID(string lobbyId)
    {
        if (_busyBy == "JoinLobbyByID")
        {
            return false;
        }
        _busyBy = "JoinLobbyByID";
        await _timeLimiter;
        try
        {
            var joinLobbyByIdOptions = new JoinLobbyByIdOptions
            {
                Player = new Player(
                                    id: _playerAuth.PlayerId,
                                    data: CreateInitialPlayerData()),
            };
            _joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId, joinLobbyByIdOptions);
            _busyBy = "";
            return true;
        }
        catch (LobbyServiceException e)
        {
            ManageLobbyExceptions(e);
            _busyBy = "";
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError("Join Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("JOIN LOBBY ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return false;
        }
    }

    public async Task<bool> LeaveLobby()
    {
        if (_busyBy == "LeaveLobby")
        {
            return false;
        }
        _busyBy = "LeaveLobby";
        await _timeLimiter;
        if (InLobby)
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            if (playerId == _joinedLobby.HostId)
            {
                await LobbyService.Instance.DeleteLobbyAsync(_joinedLobby.Id);
            }
            else
            {
                await LobbyService.Instance.RemovePlayerAsync(_joinedLobby.Id, playerId);
            }
            _joinedLobby = null;
            Debug.Log("Lobby left, InLobby value is " + InLobby.ToString());
            _busyBy = "";
            return true;
        }
        else
        {
            _busyBy = "";
            return false;
        }
    }

    public async Task<bool> SubscribeToLobbyChangedEvent(LobbyEventCallbacks callbacks)
    {
        if (!InLobby)
        {
            return false;
        }
        if (_busyBy == "SubscribeToLobbyChangedEvent")
        {
            return false;
        }
        _busyBy = "SubscribeToLobbyChangedEvent";
        //await _timeLimiter;
        try
        {
            var lobbyId = _joinedLobby.Id;
            await LobbyService.Instance.SubscribeToLobbyEventsAsync(lobbyId, callbacks);
            _busyBy = "";
            return true;
        }
        catch (LobbyServiceException e)
        {
            ManageLobbyExceptions(e);
            _busyBy = "";
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lobby event subscription error: " + e.Message);
            LogUI.Instance.SendLogInformation("EVENT SUBSCRIPTION ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return false;
        }
    }

    private void StartHeartBeat()
    {
        _heartBeatTask = HeartBeatLoop();
    }

    private async Task HeartBeatLoop()
    {
        while (InLobby)
        {
            await Task.Delay(HEARTBEAT_RATE_LIMIT);
            await SendHeartbeatPingAsync();
        }
    }

    private async Task SendHeartbeatPingAsync()
    {
        if (!InLobby)
        {
            return;
        }
        await _timeLimiter;
        if (_heartBeatCooldown.IsCoolingDown)
        {
            return;
        }
        await _heartBeatCooldown.QueueUntilCooldown();
        await LobbyService.Instance.SendHeartbeatPingAsync(_joinedLobby.Id);
    }

    public void ManageLobbyExceptions(LobbyServiceException e)
    {
        if (e.Reason == LobbyExceptionReason.RateLimited)
        {
            Debug.LogError("Rate limit exceeded: " + e.Message);
            LogUI.Instance.SendLogInformation("RATE LIMIT EXCEED TRY AGAIN", LogUI.MessageType.ERROR);
        }
    }

    private Dictionary<string, PlayerDataObject> CreateInitialPlayerData()
    {
        var data = new Dictionary<string, PlayerDataObject>();
        var playerName = new PlayerDataObject(
            PlayerDataObject.VisibilityOptions.Member, _playerAuth.PlayerName);
        var readyState = new PlayerDataObject(
            PlayerDataObject.VisibilityOptions.Member, READY_STATE_NEGATIVE);
        data.Add(PlayerAuth.PLAYER_NAME_KEY, playerName);
        data.Add(READY_STATE_KEY, readyState);
        return data;
    }

    public async void Dispose()
    {
        _busyBy = "";
        _joinedLobby = null;
        await LeaveLobby();
    }
}