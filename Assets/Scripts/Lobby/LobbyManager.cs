using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using System.Threading.Tasks;

public class LobbyManager : MonoBehaviour
{
    [SerializeField] private string playerName = "Player123"; // Hardcoded player name
    private Lobby joinedLobby;

    async void Start()
    {
        // Initialize Unity Services
        await InitializeUnityServices();

        // Authenticate the player anonymously
        await SignInAnonymously();

        // Create or join a lobby
        //await CreateOrJoinLobby();

        // Update player data (e.g., player name)
        //await UpdatePlayerData();
    }

    private async Task InitializeUnityServices()
    {
        await UnityServices.InitializeAsync();
        Debug.Log("Unity Services Initialized");
    }

    private async Task SignInAnonymously()
    {
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("Signed in anonymously with Player ID: " + AuthenticationService.Instance.PlayerId);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to sign in anonymously: " + ex.Message);
        }
    }

    private async Task CreateOrJoinLobby()
    {
        try
        {
            // Create a new lobby or join an existing one
            var options = new CreateLobbyOptions
            {
                Data = new System.Collections.Generic.Dictionary<string, DataObject>
                {
                    // Example: Add lobby-level data (optional)
                    { "LobbyName", new DataObject(DataObject.VisibilityOptions.Public, "MyLobby") }
                },
                Player = new Player
                {
                    Data = new System.Collections.Generic.Dictionary<string, PlayerDataObject>
                    {
                        // Share the player's name as part of the player data
                        { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName) }
                    }
                }
            };

            // Create a new lobby
            joinedLobby = await LobbyService.Instance.CreateLobbyAsync("MyLobby", 4, options);
            Debug.Log("Created Lobby: " + joinedLobby.Id);

            // Alternatively, you can join an existing lobby using:
            // joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to create or join lobby: " + ex.Message);
        }
    }

    private async Task UpdatePlayerData()
    {
        if (joinedLobby != null)
        {
            try
            {
                // Update player data (e.g., player name)
                var updatePlayerOptions = new UpdatePlayerOptions
                {
                    Data = new System.Collections.Generic.Dictionary<string, PlayerDataObject>
                    {
                        // Update the player's name
                        { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, playerName) }
                    }
                };

                // Update the player's data in the lobby
                await LobbyService.Instance.UpdatePlayerAsync(joinedLobby.Id, AuthenticationService.Instance.PlayerId, updatePlayerOptions);
                Debug.Log("Updated Player Data");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("Failed to update player data: " + ex.Message);
            }
        }
    }

    private async Task ListLobbies()
    {
        try
        {
            // List available lobbies
            var queryResponse = await LobbyService.Instance.QueryLobbiesAsync();
            Debug.Log("Found " + queryResponse.Results.Count + " lobbies:");

            foreach (var lobby in queryResponse.Results)
            {
                Debug.Log("Lobby: " + lobby.Name + " (" + lobby.Id + ")");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to list lobbies: " + ex.Message);
        }
    }
}
