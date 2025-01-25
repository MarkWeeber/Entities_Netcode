using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
partial struct ServerISystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        
    }

    //[BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        // tracking each clinet being connected
        foreach (var (id, entity) in SystemAPI.Query<RefRO<NetworkId>>()
                .WithNone<InitializedComponent>()
                .WithEntityAccess())
        {
            Debug.Log("SERVER Client connected with id = " + id.ValueRO.Value);
            ecb.AddComponent(entity, new InitializedComponent());
            SendMessageRpc("CLIENT a new client connected with id = " + id.ValueRO.Value, state.EntityManager); // sending message to all clients about newly connected ones
        }

        // testing receive RPC by server
        foreach (var (request, command, entity)
                 in SystemAPI.Query
                     <RefRO<ReceiveRpcCommandRequest>, RefRO<RpcMessage>>()
                     .WithEntityAccess())
        {
            Debug.Log("SERVER Message from client " + command.ValueRO.Message + "\nIndex: " + request.ValueRO.SourceConnection.Index + " Version " + request.ValueRO.SourceConnection.Version);
            ecb.DestroyEntity(entity);
        }
        
        
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private void SendMessageRpc(string message, EntityManager entityManager, Entity target = default)
    {
        var entity = entityManager.CreateEntity(typeof(SendRpcCommandRequest), typeof(RpcMessage));
        entityManager.SetComponentData(entity, new RpcMessage
        {
            Message = (FixedString64Bytes) message
        });
        if (target != Entity.Null)
        {
            entityManager.SetComponentData(entity, new SendRpcCommandRequest
            {
                TargetConnection = target
            });
        }
    }
}
