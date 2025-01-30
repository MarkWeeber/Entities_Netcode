using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
[UpdateAfter(typeof(AcceptInGameStateServerISystem))]
partial struct SpawnPlayerPrefabISystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerPrefabEntityComponent>();
        state.RequireForUpdate<NetworkId>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        var playerPrefab = SystemAPI.GetSingleton<PlayerPrefabEntityComponent>();
        foreach (var (receiveRpcCommandRequest, entity) in SystemAPI.Query<
                            RefRO<ReceiveRpcCommandRequest>>()
                            .WithAll<RequestPlayerPrefabSpawnRpc>()
                            .WithEntityAccess())
        {
            var clientConnectionEntity = receiveRpcCommandRequest.ValueRO.SourceConnection;
            var networkId = SystemAPI.GetComponent<NetworkId>(clientConnectionEntity);
            // instantiate
            var playerEntity = ecb.Instantiate(playerPrefab.Value);
            // place in random position
            ecb.SetComponent(playerEntity, LocalTransform.FromPosition(new float3
                    (
                        UnityEngine.Random.Range(-5f, 5f),
                        1.5f,
                        0f
                    )));
            // granting the ownership to client over this entity
            ecb.SetComponent(playerEntity, new GhostOwner
            {
                NetworkId = networkId.Value
            });
            // set body color based on network id
            var random = Random.CreateFromIndex((uint)networkId.Value);
            ecb.SetComponent(playerEntity, new PlayerBodyColorComponent
            {
                Value = new float4(random.NextFloat3(), 0f)
            });
            // making player prefab linked to connection, so when client is disconnected the prefabs would be gone too
            ecb.AppendToBuffer(clientConnectionEntity, new LinkedEntityGroup
            {
                Value = playerEntity
            });
        }
        ecb.Playback(state.EntityManager);
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }
}
