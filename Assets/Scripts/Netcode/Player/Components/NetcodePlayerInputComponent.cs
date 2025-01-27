using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

public struct NetcodePlayerInputComponent : IInputComponentData
{
    public float2 Move;
    public float2 Look;
    public bool Attack;
    public bool Interact;
    public bool Crouch;
    public bool Jump;
}
