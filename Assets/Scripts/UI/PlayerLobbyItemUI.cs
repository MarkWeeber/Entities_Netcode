using TMPro;
using UnityEngine;

public class PlayerLobbyItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text playerIdText;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerStatusText;
    [SerializeField] private Color notReadyColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private Color readyColor = new Color(0f, 1f, 0f, 1f);
    public void SetPlayerLobbyItemDetails(string playerId, string playerName, bool playerIsReady)
    {
        playerIdText.text = playerId;
        playerNameText.text = playerName;
        if (playerIsReady)
        {
            playerStatusText.color = readyColor;
            playerStatusText.text = LobbyManager.READY_STATE_POSITIVE;
        }
        else
        {
            playerStatusText.color = notReadyColor;
            playerStatusText.text = LobbyManager.READY_STATE_NEGATIVE;
        }
    }
}
