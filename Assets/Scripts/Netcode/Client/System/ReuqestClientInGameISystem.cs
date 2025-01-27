using Unity.Burst;
using Unity.Entities;
using Unity.NetCode;
using Unity.Collections;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
partial struct ReuqestClientInGameISystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerPrefabEntityComponent>();
        state.RequireForUpdate<NetworkId>();
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (networkId, entitiy) in 
            SystemAPI.Query<RefRO<NetworkId>>().WithNone<NetworkStreamInGame>().WithEntityAccess())
        {
            ecb.AddComponent(entitiy, new NetworkStreamInGame());
            SendGoInGameRpc(ecb);
            Debug.Log("Setting this client as in-game");
        }
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }

    private void SendGoInGameRpc(EntityCommandBuffer ecb)
    {
        var entity = ecb.CreateEntity();
        ecb.AddComponent(entity, new SendRpcCommandRequest());
        ecb.AddComponent(entity, new GoInGameRequestRpc());
    }
}
