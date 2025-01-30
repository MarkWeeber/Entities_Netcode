using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;

[UpdateInGroup(typeof(PredictedSimulationSystemGroup))] // this group exists both on server and clients
partial struct NetcodePlayerMovementISystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (netcodePlayerInput, localTransform) in SystemAPI.Query<
            RefRO<NetcodePlayerInputComponent>, RefRW<LocalTransform>>().WithAll<Simulate, PlayerTagComponent>())
        {
            float3 moveVector = new float3(netcodePlayerInput.ValueRO.Move.x, 0f, netcodePlayerInput.ValueRO.Move.y);
            localTransform.ValueRW.Position += moveVector * 10f * SystemAPI.Time.DeltaTime;
        }
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }
}
