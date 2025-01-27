using Unity.Entities;
using Unity.NetCode;
using UnityEngine;
using UnityEngine.InputSystem;

[UpdateInGroup(typeof(GhostInputSystemGroup))] // already makes a client simulation filter
public partial class PlayerInputSystemBase : SystemBase
{
    private InputSystem_Actions _inputActions;
    private NetcodePlayerInputComponent _netcodePlayerInputComponent;
    private bool _injected = false;
    private bool _attacking, _jumping, _interacting, _crouching;
    private InputSystem_Actions.IPlayerActions xx;

    protected override void OnCreate()
    {
        RequireForUpdate<NetworkStreamInGame>();
        RequireForUpdate<NetcodePlayerInputComponent>();
    }


    protected override void OnStartRunning()
    {
        if (_inputActions == null)
        {
            _inputActions = new InputSystem_Actions();
            _inputActions.Player.SetCallbacks(xx);
            SubsribeActions();
            _inputActions.Enable();
        }
    }

    protected override void OnDestroy()
    {
        UnsubscribeActions();
        _inputActions.Disable();
    }

    protected override void OnUpdate()
    {
        if (_injected)
        {
            foreach (var netcodePlayerInput in SystemAPI.Query<RefRW<NetcodePlayerInputComponent>>().WithAll<GhostOwnerIsLocal>())
            {
                netcodePlayerInput.ValueRW.Move = _inputActions.Player.Move.ReadValue<Vector2>();
                netcodePlayerInput.ValueRW.Attack = _attacking;
                netcodePlayerInput.ValueRW.Interact = _interacting;
                netcodePlayerInput.ValueRW.Jump = _jumping;
                netcodePlayerInput.ValueRW.Crouch = _crouching;
            }
        }
    }

    private void SubsribeActions()
    {
        _inputActions.Player.Attack.performed += AttackPerormed;
        _inputActions.Player.Attack.canceled += AttackCancelled;
        _inputActions.Player.Interact.performed += InteractPerformed;
        _inputActions.Player.Interact.canceled += InteractCancelled;
        _inputActions.Player.Jump.performed += JumpPerormed;
        _inputActions.Player.Jump.canceled += JumpCancelled;
        _inputActions.Player.Crouch.performed += CrouchPerormed;
        _inputActions.Player.Crouch.canceled += CrouchCancelled;
        _injected = true;
    }

    private void UnsubscribeActions()
    {
        if (_injected)
        {
            _inputActions.Player.Attack.performed -= AttackPerormed;
            _inputActions.Player.Attack.canceled -= AttackCancelled;
            _inputActions.Player.Interact.performed -= InteractPerformed;
            _inputActions.Player.Interact.canceled -= InteractCancelled;
            _inputActions.Player.Jump.performed -= JumpPerormed;
            _inputActions.Player.Jump.canceled -= JumpCancelled;
            _inputActions.Player.Crouch.performed -= CrouchPerormed;
            _inputActions.Player.Crouch.canceled -= CrouchCancelled;
        }
    }

    private void AttackPerormed(InputAction.CallbackContext context)
    {
        _attacking = true;
    }

    private void AttackCancelled(InputAction.CallbackContext context)
    {
        _attacking = false;
    }

    private void JumpPerormed(InputAction.CallbackContext context)
    {
        _jumping = true;
    }

    private void JumpCancelled(InputAction.CallbackContext context)
    {
        _jumping = false;
    }

    private void InteractPerformed(InputAction.CallbackContext context)
    {
        _interacting = true;
    }

    private void InteractCancelled(InputAction.CallbackContext context)
    {
        _interacting = false;
    }

    private void CrouchPerormed(InputAction.CallbackContext context)
    {
        _crouching = true;
    }

    private void CrouchCancelled(InputAction.CallbackContext context)
    {
        _crouching = false;
    }
}
