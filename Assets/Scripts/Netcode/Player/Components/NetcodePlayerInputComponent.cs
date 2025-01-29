using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;

// We only need need set this component once per frame
// Netcode will append the value to the client's input buffer
[GhostComponent(PrefabType = GhostPrefabType.AllPredicted)]
public struct NetcodePlayerInputComponent : IInputComponentData
{
    public float2 Move;
    public float2 Look;
    public bool Attack;
    public bool Interact;
    public bool Crouch;
    public bool Jump;
}
