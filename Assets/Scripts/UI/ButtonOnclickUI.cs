using UnityEngine;
using UnityEngine.Events;

public class ButtonOnclickUI : MonoBehaviour
{
    [SerializeField] private UnityEvent onButtonApproved;
    public void ApproveAction()
    {
        onButtonApproved?.Invoke();
    }
}
