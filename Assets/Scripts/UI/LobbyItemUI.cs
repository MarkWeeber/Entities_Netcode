using TMPro;
using UnityEngine;
public class LobbyItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text lobbyName;
    [SerializeField] private TMP_Text lobbyPlayerNumber;

    public void SetLobbyItemDetails(string name, string playerNumber)
    {
        lobbyName.text = name;
        lobbyPlayerNumber.text = playerNumber;
    }
}