using System.Linq;
using TMPro;
using UnityEngine;
public class PlayerAuthUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerInputText;
    private PlayerAuth playerAuth;

    private void Start()
    {
        playerAuth = PlayerAuth.Instance;
        RetreivePlayerPrefs();
    }

    public async void EnterPlayerButton(ButtonOnclickUI button = null)
    {
        var text = playerInputText.text;
        if (string.IsNullOrEmpty(text) || text.Length < 1)
        {
            LogUI.Instance.SendLogInformation("PLEASE GIVE PLAYER NAME", LogUI.MessageType.NOTE);
        }
        else
        {
            playerAuth.UpdatePlayerNameData(text);
            SavePlayerNamePrefs(text);
            if (await playerAuth.Authenticate())
            {
                button?.ApproveAction();
            }
        }
    }

    private void RetreivePlayerPrefs()
    {
        if (PlayerPrefs.HasKey(PlayerAuth.PLAYER_NAME_KEY))
        {
            var playerName = PlayerPrefs.GetString(PlayerAuth.PLAYER_NAME_KEY);
            playerAuth.UpdatePlayerNameData(playerName);
            if (playerInputText != null)
            {
                playerInputText.text = playerName;
            }
        }
    }

    private void SavePlayerNamePrefs(string playerName)
    {
        PlayerPrefs.SetString(PlayerAuth.PLAYER_NAME_KEY, playerName);
        PlayerPrefs.Save();
    }
}