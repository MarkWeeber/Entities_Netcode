using UnityEngine;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;
using System.Collections.Generic;

public class LobbyManager : Singleton<LobbyManager>
{
    public const string LOBBY_NAME_KEY = "LobyName";
    private bool creatingLobby, gettingLobbies;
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
        catch (System.Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES", LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
            gettingLobbies = false;
            return false;
        }
    }

    public async Task<bool> CreateLobby(string lobbyName) // it also automatically joins the client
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
            Debug.Log("Lobby created");
            LogUI.Instance.SendLogInformation("LOBBY CREATED", LogUI.MessageType.SUCCESS);
            creatingLobby = false;
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Create Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("LOBBY CREATE ERROR", LogUI.MessageType.ERROR);
            creatingLobby = false;
            return false;
        }

    }

    public async Task DisconnectFromLobby(string lobbyId, string playerId)
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(lobbyId, playerId);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Disconnect From Lobby error: " + e.Message);
            LogUI.Instance.SendLogInformation("DISCONNECT FROM LOBBY ERROR", LogUI.MessageType.ERROR);
        }
    }

    // private async Task CreateLobby()
    // {
    //     try
    //     {
    //         // Create a new lobby or join an existing one
    //         var options = new CreateLobbyOptions
    //         {
    //             Data = new System.Collections.Generic.Dictionary<string, DataObject>
    //             {
    //                 // Example: Add lobby-level data (optional)
    //                 { "LobbyName", new DataObject(DataObject.VisibilityOptions.Public, "MyLobby") }
    //             },
    //             Player = new Player
    //             {
    //                 Data = new System.Collections.Generic.Dictionary<string, PlayerDataObject>
    //                 {
    //                     // Share the player's name as part of the player data
    //                     { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName) }
    //                 }
    //             }
    //         };

    //         // Create a new lobby
    //         _joinedLobby = await LobbyService.Instance.CreateLobbyAsync("MyLobby", 4, options);
    //         Debug.Log("Created Lobby: " + _joinedLobby.Id);

    //         // Alternatively, you can join an existing lobby using:
    //         // joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
    //     }
    //     catch (System.Exception ex)
    //     {
    //         Debug.LogError("Failed to create or join lobby: " + ex.Message);
    //     }
    // }

    // private async Task UpdatePlayerData()
    // {
    //     if (_joinedLobby != null)
    //     {
    //         try
    //         {
    //             // Update player data (e.g., player name)
    //             var updatePlayerOptions = new UpdatePlayerOptions
    //             {
    //                 Data = new System.Collections.Generic.Dictionary<string, PlayerDataObject>
    //                 {
    //                     // Update the player's name
    //                     { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName) }
    //                 }
    //             };

    //             // Update the player's data in the lobby
    //             await LobbyService.Instance.UpdatePlayerAsync(_joinedLobby.Id, AuthenticationService.Instance.PlayerId, updatePlayerOptions);
    //             Debug.Log("Updated Player Data");
    //         }
    //         catch (System.Exception ex)
    //         {
    //             Debug.LogError("Failed to update player data: " + ex.Message);
    //         }
    //     }
    // }


}
