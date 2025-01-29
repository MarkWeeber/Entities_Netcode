using Unity.Entities;
using UnityEngine.InputSystem;

public class InputSystemReferenceComponent : IComponentData
{
    public InputSystem_Actions Value;
    public bool Attacking;
    public bool Jumping;
    public bool Interacting;
    public bool Crouching;
    public InputSystemReferenceComponent()
    {

    }

    public void AttackPerormed(InputAction.CallbackContext context)
    {
        Attacking = true;
    }

    public void AttackCancelled(InputAction.CallbackContext context)
    {
        Attacking = false;
    }

    public void JumpPerormed(InputAction.CallbackContext context)
    {
        Jumping = true;
    }

    public void JumpCancelled(InputAction.CallbackContext context)
    {
        Jumping = false;
    }

    public void InteractPerformed(InputAction.CallbackContext context)
    {
        Interacting = true;
    }

    public void InteractCancelled(InputAction.CallbackContext context)
    {
        Interacting = false;
    }

    public void CrouchPerormed(InputAction.CallbackContext context)
    {
        Crouching = true;
    }

    public void CrouchCancelled(InputAction.CallbackContext context)
    {
        Crouching = false;
    }
}