using Unity.Mathematics;
using Unity.Burst;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine.InputSystem;
using UnityEngine;

[UpdateInGroup(typeof(GhostInputSystemGroup))] // this group only exists in client worlds
partial struct PlayerInputClientISystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        // need to cache the Input system actions component
        var inputSystemActions = new InputSystem_Actions();
        inputSystemActions.Enable();
        var InputSystemReferenceComponent = new InputSystemReferenceComponent();
        InputSystemReferenceComponent.Value = inputSystemActions;
        inputSystemActions.Player.Attack.performed += InputSystemReferenceComponent.AttackPerormed;
        inputSystemActions.Player.Attack.canceled += InputSystemReferenceComponent.AttackCancelled;
        inputSystemActions.Player.Interact.performed += InputSystemReferenceComponent.InteractPerformed;
        inputSystemActions.Player.Interact.canceled += InputSystemReferenceComponent.InteractCancelled;
        inputSystemActions.Player.Jump.performed += InputSystemReferenceComponent.JumpPerormed;
        inputSystemActions.Player.Jump.canceled += InputSystemReferenceComponent.JumpCancelled;
        inputSystemActions.Player.Crouch.performed += InputSystemReferenceComponent.CrouchPerormed;
        inputSystemActions.Player.Crouch.canceled += InputSystemReferenceComponent.CrouchCancelled;
        state.EntityManager.AddComponentObject(state.SystemHandle, InputSystemReferenceComponent);
    }

    public void OnUpdate(ref SystemState state)
    {
        foreach (var input in SystemAPI.Query<RefRW<NetcodePlayerInputComponent>>().WithAll<GhostOwnerIsLocal>())
        {
            //input.ValueRW = default;
            var actions = state.EntityManager.GetComponentObject<InputSystemReferenceComponent>(state.SystemHandle);
            input.ValueRW.Move = actions.Value.Player.Move.ReadValue<Vector2>();
            input.ValueRW.Attack = actions.Attacking;
            input.ValueRW.Interact = actions.Interacting;
            input.ValueRW.Jump = actions.Jumping;
            input.ValueRW.Crouch = actions.Crouching;
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        var InputSystemReferenceComponent = state.EntityManager.GetComponentObject<InputSystemReferenceComponent>(state.SystemHandle);
        var inputSystemActions = InputSystemReferenceComponent.Value;
        inputSystemActions.Player.Attack.performed -= InputSystemReferenceComponent.AttackPerormed;
        inputSystemActions.Player.Attack.canceled -= InputSystemReferenceComponent.AttackCancelled;
        inputSystemActions.Player.Interact.performed -= InputSystemReferenceComponent.InteractPerformed;
        inputSystemActions.Player.Interact.canceled -= InputSystemReferenceComponent.InteractCancelled;
        inputSystemActions.Player.Jump.performed -= InputSystemReferenceComponent.JumpPerormed;
        inputSystemActions.Player.Jump.canceled -= InputSystemReferenceComponent.JumpCancelled;
        inputSystemActions.Player.Crouch.performed -= InputSystemReferenceComponent.CrouchPerormed;
        inputSystemActions.Player.Crouch.canceled -= InputSystemReferenceComponent.CrouchCancelled;
        inputSystemActions.Disable();
    }

}