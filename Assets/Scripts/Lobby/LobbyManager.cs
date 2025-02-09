using UnityEngine;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Unity.Services.Authentication;
using System.Linq;

public class LobbyManager : Singleton<LobbyManager>, IDisposable
{
    public const int RATE_LIMIT = 1000;
    public const int HEARTBEAT_RATE_LIMIT = 8000;
    public const string LOBBY_NAME_KEY = "LobyName";
    public const string READY_STATE_KEY = "ReadyState";
    public const string READY_STATE_POSITIVE = "READY";
    public const string READY_STATE_NEGATIVE = "NOT READY";
    private bool _busy;
    private bool _creatingLobby, _gettingLobbies, _joiningLobby, _leavingLobby,
        _refreshingJoinedLobby, _updatingPlayerData, _subscribingToLobbyChangedEvent;
    private ServiceRateLimiter _deleteLobbyCooldown = new ServiceRateLimiter(2, 1f);
    private ServiceRateLimiter _heartBeatCooldown = new ServiceRateLimiter(5, 30);
    private Task _heartBeatTask;
    private Lobby _joinedLobby;
    public Lobby JoinedLobby { get => _joinedLobby; }
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }
    public bool InLobby { get => (_joinedLobby != null) ? true : false; }
    
    public async Task<bool> GetLobbiesList()
    {
        if (_gettingLobbies)
        {
            return false;
        }
        _gettingLobbies = true;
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
            Debug.Log("Query lobbies success, lobbies found: " + _listedLobbies.Count);
            _gettingLobbies = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _gettingLobbies = false;
            return false;
        }
        catch (System.Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES", LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
            _gettingLobbies = false;
            return false;
        }
    }

    public async Task<bool> CreateLobby(string lobbyName) // it also automatically joins the host
    {
        if (_creatingLobby)
        {
            return false;
        }
        _creatingLobby = true;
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
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            StartHeartBeat();
            Debug.Log("Lobby created");
            LogUI.Instance.SendLogInformation("LOBBY CREATED", LogUI.MessageType.SUCCESS);
            _creatingLobby = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _creatingLobby = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Create Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY CREATE ERROR", LogUI.MessageType.ERROR);
            _creatingLobby = false;
            return false;
        }
    }

    public async Task<bool> JoinLobbyByID(string lobbyId)
    {
        if (_joiningLobby)
        {
            return false;
        }
        _joiningLobby = true;
        try
        {
            _joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            _joiningLobby = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _joiningLobby = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Join Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("JOIN LOBBY ERROR", LogUI.MessageType.ERROR);
            _joiningLobby = false;
            return false;
        }
    }

    public async Task<bool> RefreshJoinedLobby()
    {
        if (!InLobby)
        {
            return false;
        }
        if (_refreshingJoinedLobby)
        {
            return false;
        }
        _refreshingJoinedLobby = true;
        try
        {
            _joinedLobby = await LobbyService.Instance.GetLobbyAsync(_joinedLobby.Id);
            _refreshingJoinedLobby = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _refreshingJoinedLobby = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lobby refresh error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY REFRESH ERROR", LogUI.MessageType.ERROR);
            _refreshingJoinedLobby = false;
            return false;
        }
    }

    public async Task<bool> LeaveLobby()
    {
        if (_leavingLobby)
        {
            return false;
        }
        _leavingLobby = true;
        if (InLobby)
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            await LobbyService.Instance.RemovePlayerAsync(_joinedLobby.Id, playerId);
            _joinedLobby = null;
            Debug.Log("Lobby left, InLobby value is " + InLobby.ToString());
            _leavingLobby = false;
            return true;
        }
        else
        {
            _leavingLobby = false;
            return false;
        }
    }

    public async Task<bool> UpdatePlayerData(string key, string value)
    {
        if (!InLobby || _updatingPlayerData)
        {
            return false;
        }
        _updatingPlayerData = true;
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
                _updatingPlayerData = false;
                return true;
            }
            else
            {
                Debug.LogError("Player not found in lobby");
                LogUI.Instance.SendLogInformation("PLAYER NOT FOUND", LogUI.MessageType.ERROR);
                _updatingPlayerData = false;
                return false;
            }
            
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _updatingPlayerData = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Player data update error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
            _updatingPlayerData = false;
            return false;
        }
    }

    public async Task<bool> SubscribeToLobbyChangedEvent(LobbyEventCallbacks callbacks)
    {
        if (!InLobby || _subscribingToLobbyChangedEvent)
        {
            return false;
        }
        _subscribingToLobbyChangedEvent = true;
        try
        {
            var lobbyId = _joinedLobby.Id;
            await LobbyService.Instance.SubscribeToLobbyEventsAsync(lobbyId, callbacks);
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _subscribingToLobbyChangedEvent = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lobby event subscription error: " + e.Message);
            LogUI.Instance.SendLogInformation("EVENT SUBSCRIPTION ERROR", LogUI.MessageType.ERROR);
            _subscribingToLobbyChangedEvent = false;
            return false;
        }
    }

    private async Task UpdatePlayerOnLobbyJoin(string lobbyId)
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
        if (_heartBeatCooldown.IsCoolingDown)
        {
            return;
        }
        await _heartBeatCooldown.QueueUntilCooldown();
        await LobbyService.Instance.SendHeartbeatPingAsync(_joinedLobby.Id);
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
        _joinedLobby = null;
        await LeaveLobby();
    }
}
