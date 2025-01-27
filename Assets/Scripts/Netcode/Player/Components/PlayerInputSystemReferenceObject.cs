using Unity.Entities;
using UnityEngine.InputSystem;

public class PlayerInputSystemReferenceObject : IComponentData
{
    public InputActionAsset Value;
    public PlayerInputSystemReferenceObject()
    {

    }
}
