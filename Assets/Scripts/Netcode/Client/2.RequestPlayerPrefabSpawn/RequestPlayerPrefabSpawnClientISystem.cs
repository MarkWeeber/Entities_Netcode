using Unity.Burst;
using Unity.Entities;
using Unity.NetCode;
using Unity.Collections;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
[UpdateAfter(typeof(RequestInGameStateClientISystem))]
partial struct RequestPlayerPrefabSpawnClientISystem : ISystem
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
        foreach (var (networkId, entitiy) in
            SystemAPI.Query<RefRO<NetworkId>>().WithNone<PlayerPrefabSpawnRequested>().WithEntityAccess())
        {
            // add for this client connection as requested
            ecb.AddComponent(entitiy, new PlayerPrefabSpawnRequested());
            // make rpc call to server to player prefab spawn
            var rpcEntity = state.EntityManager.CreateEntity();
            ecb.AddComponent(rpcEntity, new SendRpcCommandRequest
            {
                TargetConnection = entitiy
            });
            ecb.AddComponent(rpcEntity, new RequestPlayerPrefabSpawnRpc());
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
