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

public class LobbyDataProvider : SingletonInitializer<LobbyDataProvider>, IInitializer
{
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }
    private string _busyBy;
    private LobbyManager _lobbyManager;
    public void Initialize()
    {
        _lobbyManager = LobbyManager.Instance;
        _busyBy = "";
    }

    public async Task<bool> GetLobbiesList()
    {
        if (_busyBy == "GetLobbiesList")
        {
            return false;
        }
        _busyBy = "GetLobbiesList";
        await _lobbyManager.TimeLimiter;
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
            _lobbyManager.ManageLobbyExceptions(e);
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

    public async Task<bool> UpdatePlayerData(string key, string value)
    {
        if (!_lobbyManager.InLobby)
        {
            return false;
        }
        if (_busyBy == "UpdatePlayerData")
        {
            return false;
        }
        _busyBy = "UpdatePlayerData";
        await _lobbyManager.TimeLimiter;
        try
        {
            var playerId = AuthenticationService.Instance.PlayerId;
            var player = _lobbyManager.JoinedLobby.Players.Where(i => i.Id == playerId).FirstOrDefault();
            if (player != null)
            {
                var playerDataObject = new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, value);
                player.Data.AddOrUpdate(key, playerDataObject);
                var lobbyId = _lobbyManager.JoinedLobby.Id;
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
            _lobbyManager.ManageLobbyExceptions(e);
            _busyBy = "";
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError("Player data update error: " + e.Message);
            LogUI.Instance.SendLogInformation("PLAYER UPDATE ERROR", LogUI.MessageType.ERROR);
            _busyBy = "";
            return false;
        }
    }

    public async Task<bool> ToggleReadyState()
    {
        var playerId = PlayerAuth.Instance.PlayerId;
        var player = _lobbyManager.JoinedLobby.Players.Where(i => i.Id == playerId).FirstOrDefault();
        var playerData = player.Data;
        if (playerData != null)
        {
            var currentReadyState = playerData[LobbyManager.READY_STATE_KEY].Value;
            var newReadyState =
                (currentReadyState == LobbyManager.READY_STATE_POSITIVE) ?
                    LobbyManager.READY_STATE_NEGATIVE : LobbyManager.READY_STATE_POSITIVE;
            return await UpdatePlayerData(LobbyManager.READY_STATE_KEY, newReadyState);
        }
        else
        {
            Debug.Log("Player data was NOT found");
            return true;
        }
    }

    public async Task<bool> RefreshJoinedLobby()
    {
        if (!_lobbyManager.InLobby)
        {
            return false;
        }
        if (_busyBy == "RefreshJoinedLobby")
        {
            return false;
        }
        _busyBy = "RefreshJoinedLobby";
        await _lobbyManager.TimeLimiter;
        try
        {
            _lobbyManager.SetNewLobby(await LobbyService.Instance.GetLobbyAsync(_lobbyManager.JoinedLobby.Id));
            _busyBy = "";
            return true;
        }
        catch (LobbyServiceException e)
        {
            _lobbyManager.ManageLobbyExceptions(e);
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

}