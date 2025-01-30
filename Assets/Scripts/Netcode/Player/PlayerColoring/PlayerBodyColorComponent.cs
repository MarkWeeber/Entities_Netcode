using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Rendering;

// this property means that the value will be passed to shader
[MaterialProperty("_BaseColor")]
public struct PlayerBodyColorComponent : IComponentData
{
    [GhostField] public float4 Value; // GhostField attribute will mark this parameter to be synced as part of ghost-snapshots
}