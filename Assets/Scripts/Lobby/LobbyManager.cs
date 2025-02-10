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
    private AsyncCaller _asyncCaller = new AsyncCaller();
    //private bool _creatingLobby, _gettingLobbies, _joiningLobby, _leavingLobby,
    //    _refreshingJoinedLobby, _updatingPlayerData, _subscribingToLobbyChangedEvent;
    private ServiceRateLimiter _deleteLobbyCooldown = new ServiceRateLimiter(2, 1f);
    private ServiceRateLimiter _heartBeatCooldown = new ServiceRateLimiter(5, 30);
    private Task _heartBeatTask;
    private Lobby _joinedLobby;
    public Lobby JoinedLobby { get => _joinedLobby; }
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }
    public bool InLobby { get => (_joinedLobby != null) ? true : false; }
    private ParallelTimer _parallelTimer;


    public async Task<bool> GetLobbiesList()
    {
        // while (true)
        // {
        //     // if (!_serviceRateLimiter.IsActive)
        //     //     break;
        // }
        _parallelTimer = ParallelTimer.Instance;
        return false;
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
            //_serviceRateLimiter.QueueTimer();
            Debug.Log("RELEASED BY GetLobbiesList T");
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            //_serviceRateLimiter.QueueTimer();
            return false;
        }
        catch (System.Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES", LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
            //_serviceRateLimiter.QueueTimer();
            return false;
        }
    }

    public async Task<bool> CreateLobby(string lobbyName) // it also automatically joins the host
    {
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "CreateLobby")
            {
                return false;
            }
            Debug.Log("Create lobby stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("Create lobby released");
        }
        _asyncCaller.Book("CreateLobby");
        Debug.Log("TAKEN BY CreateLobby");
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
            Debug.Log("Lobby created");
            LogUI.Instance.SendLogInformation("LOBBY CREATED", LogUI.MessageType.SUCCESS);
            _asyncCaller.Release();
            Debug.Log("RELEASED BY CreateLobby T");
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            StartHeartBeat();
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Create Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY CREATE ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
            return false;
        }
    }

    public async Task<bool> JoinLobbyByID(string lobbyId)
    {
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "JoinLobbyByID")
            {
                return false;
            }
            Debug.Log("Join lobby stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("Join lobby released");
        }
        _asyncCaller.Book("JoinLobbyByID");
        Debug.Log("TAKEN BY JoinLobbyByID");
        try
        {
            _joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            Debug.Log("RELEASED BY JoinLobbyByID T");
            _asyncCaller.Release();
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Join Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("JOIN LOBBY ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
            return false;
        }
    }

    public async Task<bool> RefreshJoinedLobby()
    {
        if (!InLobby)
        {
            return false;
        }
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "RefreshJoinedLobby")
            {
                return false;
            }
            Debug.Log("RefreshJoinedLobby stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("RefreshJoinedLobby released");
        }
        _asyncCaller.Book("RefreshJoinedLobby");
        Debug.Log("TAKEN BY RefreshJoinedLobby");
        try
        {
            _joinedLobby = await LobbyService.Instance.GetLobbyAsync(_joinedLobby.Id);
            _asyncCaller.Release();
            Debug.Log("RELEASED BY RefreshJoinedLobby T");
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lobby refresh error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY REFRESH ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
            return false;
        }
    }

    public async Task<bool> UpdatePlayerData(string key, string value)
    {
        if (!InLobby)
        {
            return false;
        }
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "UpdatePlayerData")
            {
                return false;
            }
            Debug.Log("UpdatePlayerData stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("UpdatePlayerData released");
        }
        _asyncCaller.Book("UpdatePlayerData");
        Debug.Log("TAKEN BY UpdatePlayerData");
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
                _asyncCaller.Release();
                Debug.Log("RELEASED BY UpdatePlayerData T");
                return true;
            }
            else
            {
                Debug.LogError("Player not found in lobby");
                LogUI.Instance.SendLogInformation("PLAYER NOT FOUND", LogUI.MessageType.ERROR);
                _asyncCaller.Release();
                return false;
            }

        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Player data update error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
            return false;
        }
    }

    public async Task<bool> LeaveLobby()
    {
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "LeaveLobby")
            {
                return false;
            }
            Debug.Log("LeaveLobby stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("LeaveLobby released");
        }
        _asyncCaller.Book("LeaveLobby");
        Debug.Log("TAKEN BY LeaveLobby");
        if (InLobby)
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            await LobbyService.Instance.RemovePlayerAsync(_joinedLobby.Id, playerId);
            _joinedLobby = null;
            Debug.Log("Lobby left, InLobby value is " + InLobby.ToString());
            _asyncCaller.Release();
            Debug.Log("RELEASED BY LeaveLobby T");
            return true;
        }
        else
        {
            _asyncCaller.Release();
            return false;
        }
    }

    public async Task<bool> SubscribeToLobbyChangedEvent(LobbyEventCallbacks callbacks)
    {
        if (!InLobby)
        {
            return false;
        }
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "SubscribeToLobbyChangedEvent")
            {
                return false;
            }
            Debug.Log("SubscribeToLobbyChangedEvent stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("SubscribeToLobbyChangedEvent released");
        }
        _asyncCaller.Book("SubscribeToLobbyChangedEvent");
        Debug.Log("TAKEN BY SubscribeToLobbyChangedEvent");
        try
        {
            var lobbyId = _joinedLobby.Id;
            await LobbyService.Instance.SubscribeToLobbyEventsAsync(lobbyId, callbacks);
            _asyncCaller.Release();
            Debug.Log("RELEASED BY SubscribeToLobbyChangedEvent T");
            return true;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lobby event subscription error: " + e.Message);
            LogUI.Instance.SendLogInformation("EVENT SUBSCRIPTION ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
            return false;
        }
    }

    private async Task UpdatePlayerOnLobbyJoin(string lobbyId)
    {
        if (!InLobby)
        {
            return;
        }
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "UpdatePlayerOnLobbyJoin")
            {
                return;
            }
            Debug.Log("UpdatePlayerOnLobbyJoin stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("UpdatePlayerOnLobbyJoin released");
        }
        _asyncCaller.Book("UpdatePlayerOnLobbyJoin");
        Debug.Log("TAKEN BY UpdatePlayerOnLobbyJoin");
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
            _asyncCaller.Release();
            Debug.Log("RELEASED BY UpdatePlayerOnLobbyJoin T");
            return;
        }
        catch (LobbyServiceException e)
        {
            SendRateLimitExceedMessage(e);
            _asyncCaller.Release();
            return;
        }
        catch (Exception e)
        {
            Debug.LogError("Update player on lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
            _asyncCaller.Release();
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
        while (_asyncCaller.Busy)
        {
            if (_asyncCaller.TakenBy == "SendHeartbeatPingAsync")
            {
                return;
            }
            Debug.Log("SendHeartbeatPingAsync stucked");
            await Task.Delay(RATE_LIMIT);
            Debug.Log("SendHeartbeatPingAsync released");
        }
        _asyncCaller.Book("SendHeartbeatPingAsync");
        Debug.Log("TAKEN BY SendHeartbeatPingAsync");
        if (_heartBeatCooldown.IsCoolingDown)
        {
            Debug.Log("RELEASED BY SendHeartbeatPingAsync T");
            _asyncCaller.Release();
            return;
        }
        await _heartBeatCooldown.QueueUntilCooldown();
        await LobbyService.Instance.SendHeartbeatPingAsync(_joinedLobby.Id);
        _asyncCaller.Release();
        Debug.Log("RELEASED BY SendHeartbeatPingAsync T");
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
        _asyncCaller.Release();
        _joinedLobby = null;
        await LeaveLobby();
    }

    private class AsyncCaller
    {
        public bool Busy = false;
        public string TakenBy = "";
        public void Release()
        {
            Busy = false;
            TakenBy = "NONE";
        }
        public void Book(string takenBy)
        {
            Busy = true;
            TakenBy = takenBy;
        }
    }
}
