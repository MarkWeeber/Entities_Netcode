using System;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public delegate void LobbyItemUISelectDelegate(LobbyItemUI item);
public class LobbyItemUI : MonoBehaviour
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color unselectedColor = new Color(1f, 1f, 1f, 0.392f);
    [SerializeField] private Color selectedColor = new Color(0f, 1f, 1f, 0.392f);
    [SerializeField] private TMP_Text lobbyIdText;
    [SerializeField] private TMP_Text lobbyName;
    [SerializeField] private TMP_Text lobbyPlayerNumber;
    private string lobbyId;
    public LobbyItemUISelectDelegate OnPointerClickedEvent;
    public string LobbyId { get => lobbyId; }

    public void SetLobbyItemDetails(string lobbyId, string name, string playerNumber)
    {
        this.lobbyId = lobbyId;
        lobbyIdText.text = lobbyId;
        lobbyName.text = name;
        lobbyPlayerNumber.text = playerNumber;
    }

    public void SubsribeForSelectionOfOtherItems(LobbyItemUISelectDelegate action)
    {
        action += CheckItemSelection;
    }

    public void OnPointerClicked()
    {
        OnPointerClickedEvent?.Invoke(this);
        if (backgroundImage != null)
        {
            backgroundImage.color = selectedColor;
        }
    }

    private void CheckItemSelection(LobbyItemUI item)
    {
        if (item != this)
        {
            backgroundImage.color = unselectedColor;
        }
        else
        {
            Debug.Log("Same selected");
        }
    }

    // public void OnClickedFromUI()
    // {
    //     Debug.Log("Click");
    //     if (_pointerIsOver)
    //     {
    //         OnPointerClickedEvent?.Invoke(this);
    //         if (backgroundImage != null)
    //         {
    //             backgroundImage.color = selectedColor;
    //         }
    //     }
    //     else
    //     {
    //         if (backgroundImage != null)
    //         {
    //             backgroundImage.color = unselectedColor;
    //         }
    //     }

    // }

    // public void OnPointerOver()
    // {
    //     _pointerIsOver = true;
    //     Debug.Log("Enter");
    // }

    // public void OnPointerRemoved()
    // {
    //     _pointerIsOver = false;
    //     Debug.Log("Exit");
    // }

    // public void Test1()
    // {
    //     Debug.Log("Test1");
    // }

    // public void Test2()
    // {
    //     Debug.Log("Test2");
    // }
}