using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public delegate void LobbyItemUISelectDelegate(LobbyItemUI item);
public class LobbyItemUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color unselectedColor = new Color(1f, 1f, 1f, 0.392f);
    [SerializeField] private Color selectedColor = new Color(0f, 1f, 1f, 0.392f);
    [SerializeField] private TMP_Text lobbyIdText;
    [SerializeField] private TMP_Text lobbyName;
    [SerializeField] private TMP_Text lobbyPlayerNumber;
    private string _lobbyId;
    public LobbyItemUISelectDelegate OnPointerClickedEvent;
    public string LobbyId { get => _lobbyId; }

    public void SetLobbyItemDetails(string lobbyId, string name, string playerNumber)
    {
        this._lobbyId = lobbyId;
        lobbyIdText.text = lobbyId;
        lobbyName.text = name;
        lobbyPlayerNumber.text = playerNumber;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnPointerClickedEvent?.Invoke(this);
    }

    public void OnLobbySelected(LobbyItemUI item)
    {
        if (backgroundImage == null)
        {
            return;
        }
        if (item == this)
        {
            backgroundImage.color = selectedColor;
        }
        else
        {
            backgroundImage.color = unselectedColor;
        }
    }

    private void OnDestroy()
    {
        foreach (LobbyItemUISelectDelegate subscriber in OnPointerClickedEvent.GetInvocationList())
        {
            OnPointerClickedEvent -= subscriber;
        }
    }
}