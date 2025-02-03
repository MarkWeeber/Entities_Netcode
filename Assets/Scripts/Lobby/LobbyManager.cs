using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;
using System.Collections.Generic;

public class LobbyManager : Singleton<LobbyManager>
{
    private Lobby _joinedLobby;
    public Lobby JoinedLobby { get => _joinedLobby; }
    private List<Lobby> _listedLobbies;
    public List<Lobby> ListedLobbies { get => _listedLobbies; }
    

    public async Task ListLobbies()
    {
        try
        {
            var queryResponse = await LobbyService.Instance.QueryLobbiesAsync();
            _listedLobbies.Clear();
            foreach (var lobby in queryResponse.Results)
            {
                _listedLobbies.Add(lobby);
            }
        }
        catch (System.Exception ex)
        {
            LogUI.Instance.SendLogInformation("FAILED TO LIST LOBBIES",LogUI.MessageType.ERROR);
            Debug.LogError("Failed to list lobbies: " + ex.Message);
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
