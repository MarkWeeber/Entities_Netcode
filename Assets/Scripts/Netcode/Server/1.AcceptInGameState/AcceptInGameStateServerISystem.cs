using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Unity.NetCode;
using Unity.Transforms;
using Unity.Mathematics;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct AcceptInGameStateServerISystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<NetworkId>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (receiveRpcCommandRequest, entity) in SystemAPI.Query
            <RefRO<ReceiveRpcCommandRequest>>()
            .WithAll<RequestInGameStateRpc>()
            .WithNone<NetworkStreamInGame>()
            .WithEntityAccess())
        {
            var clientConnectionEntity = receiveRpcCommandRequest.ValueRO.SourceConnection;
            ecb.AddComponent(clientConnectionEntity, new NetworkStreamInGame()); // make this connection from which rpc originated, as in-game
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
