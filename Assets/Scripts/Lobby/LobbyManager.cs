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
    public const int RATE_LIMIT = 750;
    public const int HEARTBEAT_RATE_LIMIT = 8000;
    public const string LOBBY_NAME_KEY = "LobyName";
    public const string READY_STATE_KEY = "ReadyState";
    public const string READY_STATE_POSITIVE = "READY";
    public const string READY_STATE_NEGATIVE = "NOT READY";
    private bool _heartBeating;
    //private bool _creatingLobby, _gettingLobbies, _joiningLobby, _leavingLobby,
    //    _refreshingJoinedLobby, _updatingPlayerData, _subscribingToLobbyChangedEvent;
    private ServiceRateLimiter _heartBeatCooldown;
    private Task _heartBeatTask;
    private Lobby _joinedLobby;
    private string _busyBy;
    public Lobby JoinedLobby { get => _joinedLobby; }
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }
    public bool InLobby { get => (_joinedLobby != null) ? true : false; }
    private TimeLimiter _timeLimiter;

    public void Initialize()
    {
        _heartBeatCooldown = new ServiceRateLimiter(5, 30);
        _busyBy = "";
        _timeLimiter = TimeLimiter.GetFromMaxCountByInterval(1, TimeSpan.FromMilliseconds(RATE_LIMIT));
    }

    public async Task<bool> GetLobbiesList()
    {
        if (_busyBy == "GetLobbiesList")
        {
            return false;
        }
        _busyBy = "GetLobbiesList";
        await _timeLimiter;
        try
        {
            var options = new QueryLobbiesOptions();
            options.Count = 10;
            options.Filters = new List<QueryFilter>()
            {
                new QueryFilter(
                    field: QueryFilter.FieldOptions.AvailableSlots,
                    op: QueryFilter.OpOptions.GT,
                    value: "0"
                )
            };
            options.Order = new List<QueryOrder>()
            {
                new QueryOrder(
                    asc: false,
                    field: QueryOrder.FieldOptions.Created)
            };
            var queryResponse = await LobbyService.Instance.QueryLobbiesAsync(options);
            if (_listedLobbies == null)
            {
                _listedLobbies = new List<Lobby>();
            }
            _listedLobbies.Clear();
            foreach (var lobby in queryResponse.Results)
            {
                _listedLobbies.Add(lobby);
            }
            LogUI.Instance.SendLogInformation("LOBBIES FOUND: " + _listedLobbies.Count, LogUI.MessageType.NOTE);
            _busyBy = "";
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _busyBy = "";
            return false;
        }
        catch (Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES", LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
            _busyBy = "";
            return false;
        }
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
            var lobbyOptions = new CreateLobbyOptions
            {
                Data = new Dictionary<string, DataObject>
                {
                    {"LobbyName", new DataObject(DataObject.VisibilityOptions.Public, lobbyName)}
                },
                Player = PlayerAuth.Instance.Player
            };
            _joinedLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, 4, lobbyOptions);
            LogUI.Instance.SendLogInformation("LOBBY CREATED", LogUI.MessageType.SUCCESS);
            _busyBy = "";
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            StartHeartBeat();
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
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
            _joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            _busyBy = "";
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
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

    public async Task<bool> RefreshJoinedLobby()
    {
        if (!InLobby)
        {
            return false;
        }
        if (_busyBy == "RefreshJoinedLobby")
        {
            return false;
        }
        _busyBy = "RefreshJoinedLobby";
        await _timeLimiter;
        try
        {
            _joinedLobby = await LobbyService.Instance.GetLobbyAsync(_joinedLobby.Id);
            _busyBy = "";
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _busyBy = "";
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError("Lobby refresh error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY REFRESH ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return false;
        }
    }

    public async Task<bool> UpdatePlayerData(string key, string value)
    {
        if (!InLobby)
        {
            return false;
        }
        if (_busyBy == "UpdatePlayerData")
        {
            return false;
        }
        _busyBy = "UpdatePlayerData";
        await _timeLimiter;
        try
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            var player = _joinedLobby.Players.Where(i => i.Id == playerId).FirstOrDefault();
            if (player != null)
            {
                var playerDataObject = new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, value);
                player.Data.AddOrUpdate(key, playerDataObject);
                var lobbyId = _joinedLobby.Id;
                var options = new UpdatePlayerOptions();
                options.Data = player.Data;
                await LobbyService.Instance.UpdatePlayerAsync(lobbyId, playerId, options);
                _busyBy = "";
                return true;
            }
            else
            {
                Debug.LogError("Player not found in lobby");
                LogUI.Instance.SendLogInformation("PLAYER NOT FOUND", LogUI.MessageType.ERROR);
                _busyBy = "";
                return false;
            }

        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _busyBy = "";
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Player data update error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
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
            SendRateLimitExceedMessage(e);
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

    private async Task UpdatePlayerOnLobbyJoin(string lobbyId)
    {
        if (!InLobby)
        {
            return;
        }
        if (_busyBy == "SubscribeToLobbyChangedEvent")
        {
            return;
        }
        _busyBy = "SubscribeToLobbyChangedEvent";
        await _timeLimiter;
        try
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            var options = new UpdatePlayerOptions();
            options.Data = new Dictionary<string, PlayerDataObject>()
            {
                {
                    PlayerAuth.PLAYER_NAME_KEY,
                    new PlayerDataObject(
                        PlayerDataObject.VisibilityOptions.Member, PlayerAuth.Instance.Player.Data[PlayerAuth.PLAYER_NAME_KEY].Value
                        )
                },
                {
                    READY_STATE_KEY,
                    new PlayerDataObject(
                        PlayerDataObject.VisibilityOptions.Member, READY_STATE_NEGATIVE
                        )
                }
            };
            await LobbyService.Instance.UpdatePlayerAsync(lobbyId, playerId, options);
            _busyBy = "";
            return;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _busyBy = "";
            return;
        }
        catch (Exception e)
        {
            Debug.LogError("Update player on lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return;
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
        while (_heartBeating)
        {
            await Task.Delay(RATE_LIMIT);
        }
        _heartBeating = true;
        if (_heartBeatCooldown.IsCoolingDown)
        {
            _heartBeating = false;
            return;
        }
        await _heartBeatCooldown.QueueUntilCooldown();
        await LobbyService.Instance.SendHeartbeatPingAsync(_joinedLobby.Id);
        _heartBeating = false;
    }

    private void SendRateLimitExceedMessage(LobbyServiceException e)
    {
        if (e.Reason == LobbyExceptionReason.RateLimited)
        {
            Debug.LogError("Rate limit exceeded: " + e.Message);
            LogUI.Instance.SendLogInformation("RATE LIMIT EXCEED TRY AGAIN", LogUI.MessageType.ERROR);
        }
    }

    public async void Dispose()
    {
        _busyBy = "";
        _heartBeating = false;
        _joinedLobby = null;
        await LeaveLobby();
    }
}