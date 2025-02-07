using UnityEngine;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Unity.Services.Authentication;

public class LobbyManager : Singleton<LobbyManager>, IDisposable
{
    public const string LOBBY_NAME_KEY = "LobyName";
    public const string READY_STATE_KEY = "ReadyState";
    private bool creatingLobby, gettingLobbies, joiningLobby, leavingLobby;
    private ServiceRateLimiter _deleteLobbyCooldown = new ServiceRateLimiter(2, 1f);
    private ServiceRateLimiter _heartBeatCooldown = new ServiceRateLimiter(5, 30);
    private Task _heartBeatTask;
    private Lobby _joinedLobby;
    public Lobby JoinedLobby { get => _joinedLobby; }
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }


    public async Task<bool> GetLobbiesList()
    {
        if (gettingLobbies)
        {
            return false;
        }
        gettingLobbies = true;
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
            gettingLobbies = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            if (e.Reason == LobbyExceptionReason.RateLimited)
            {
                Debug.LogError("Rate limit exceeded: " + e.Message);
                LogUI.Instance.SendLogInformation("RATE LIMIT EXCEED TRY AGAIN", LogUI.MessageType.ERROR);
            }
            gettingLobbies = false;
            return false;
        }
        catch (System.Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES", LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
            gettingLobbies = false;
            return false;
        }
    }

    public async Task<bool> CreateLobby(string lobbyName) // it also automatically joins the host
    {
        if (creatingLobby)
        {
            return false;
        }
        creatingLobby = true;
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
            creatingLobby = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            if (e.Reason == LobbyExceptionReason.RateLimited)
            {
                Debug.LogError("Rate limit exceeded: " + e.Message);
                LogUI.Instance.SendLogInformation("RATE LIMIT EXCEED TRY AGAIN", LogUI.MessageType.ERROR);
            }
            creatingLobby = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Create Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY CREATE ERROR", LogUI.MessageType.ERROR);
            creatingLobby = false;
            return false;
        }
    }

    public async Task<bool> JoinLobbyByID(string lobbyId)
    {
        if (joiningLobby)
        {
            return false;
        }
        joiningLobby = true;
        try
        {
            _joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
            //_joinedLobby = await LobbyService.Instance.GetLobbyAsync(_joinedLobby.Id);
            await UpdatePlayerOnLobbyJoin(_joinedLobby.Id);
            joiningLobby = false;
            return true;
        }
        catch (LobbyServiceException e)
        {
            if (e.Reason == LobbyExceptionReason.RateLimited)
            {
                Debug.LogError("Rate limit exceeded: " + e.Message);
                LogUI.Instance.SendLogInformation("RATE LIMIT EXCEED TRY AGAIN", LogUI.MessageType.ERROR);
            }
            joiningLobby = false;
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Join Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("JOIN LOBBY ERROR", LogUI.MessageType.ERROR);
            joiningLobby = false;
            return false;
        }
    }

    public async Task<bool> LeaveLobby()
    {
        if (leavingLobby)
        {
            return false;
        }
        leavingLobby = true;
        if (_joinedLobby != null)
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            await LobbyService.Instance.RemovePlayerAsync(_joinedLobby.Id, playerId);
            leavingLobby = false;
            return true;
        }
        else
        {
            leavingLobby = false;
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
                    PlayerDataObject.VisibilityOptions.Member, "NOT READY"
                    )
            }
        };
        await LobbyService.Instance.UpdatePlayerAsync(lobbyId, playerId, options);
    }

    private void StartHeartBeat()
    {
#pragma warning disable 4014
        _heartBeatTask = HeartBeatLoop();
#pragma warning restore 4014
    }

    private async Task HeartBeatLoop()
    {
        while (_joinedLobby != null)
        {
            await SendHeartbeatPingAsync();
            await Task.Delay(8000);
        }
    }

    private async Task SendHeartbeatPingAsync()
    {
        if (_joinedLobby == null)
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

    public void Dispose()
    {
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        LeaveLobby();
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
    }
}
