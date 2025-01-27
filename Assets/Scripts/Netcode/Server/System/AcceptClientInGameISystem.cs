using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Unity.NetCode;
using UnityEngine;
using Unity.Transforms;
using Unity.Mathematics;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct AcceptClientInGameISystem : ISystem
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

        if (SystemAPI.TryGetSingleton<PlayerPrefabEntityComponent>(out var playerPrefab))
        {
            foreach (var (receiveRpcCommandRequest, entity) in SystemAPI.Query<
                    RefRO<ReceiveRpcCommandRequest>>()
                    .WithAll<GoInGameRequestRpc>()
                    .WithEntityAccess())
            {
                var clientConnectionEntity = receiveRpcCommandRequest.ValueRO.SourceConnection;
                ecb.AddComponent<NetworkStreamInGame>(clientConnectionEntity);
                
                var playerEntity = ecb.Instantiate(playerPrefab.Value);
                ecb.SetComponent(playerEntity, LocalTransform.FromPosition(new float3
                (
                    UnityEngine.Random.Range(-5f,5f),
                    1.5f,
                    0f
                )));
                // granting the ownership
                var networkId = SystemAPI.GetComponent<NetworkId>(clientConnectionEntity);
                ecb.AddComponent(playerEntity, new GhostOwner
                {
                   NetworkId = networkId.Value
                });
                // making player prefab linked to connection, so when client is disconnected the prefabs would be gone too
                ecb.AppendToBuffer(clientConnectionEntity, new LinkedEntityGroup
                {
                    Value = playerEntity
                });

                // destroy the rpc sending entity
                ecb.DestroyEntity(entity);
                Debug.Log("Client is In game");
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
