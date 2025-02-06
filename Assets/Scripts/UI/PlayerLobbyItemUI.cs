using TMPro;
using UnityEngine;

public class PlayerLobbyItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text playerIdText;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerStatusText;
    [SerializeField] private Color notReadyColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private Color readyColor = new Color(0f, 1f, 0f, 1f);
    private bool ready;
    public void SetPlayerLobbyItemDetails(string playerId, string playerName, string playerStatus)
    {
        playerIdText.text = playerId;
        playerNameText.text = playerName;
        playerStatusText.text = playerStatus;
        playerStatusText.color = notReadyColor;
        ready = false;
    }

    public void ToggleReady()
    {
        if (ready)
        {
            playerStatusText.color = notReadyColor;
        }
        else
        {
            playerStatusText.color = readyColor;
        }
        ready = !ready;
    }
}
