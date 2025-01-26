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

        // tracking each clinet being connected and sending rpc to all connected clients
        foreach (var (id, entity) in SystemAPI.Query<RefRO<NetworkId>>()
                .WithNone<InitializedComponent>()
                .WithEntityAccess())
        {
            Debug.Log("SERVER Client connected with id = " + id.ValueRO.Value);
            ecb.AddComponent(entity, new InitializedComponent());
            SendMessageRpc("A new client connected with id = " + id.ValueRO.Value, ref ecb); // sending message to all clients about newly connected ones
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

        // testing sending RPC by server to all entities
        if (Input.GetKeyDown(KeyCode.K))
        {
            SendMessageRpc("Message from server", ref ecb);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {

    }

    private void SendMessageRpc(string message, ref EntityCommandBuffer entityCommandBuffer, Entity target = default)
    {
        var entity = entityCommandBuffer.CreateEntity();
        entityCommandBuffer.AddComponent(entity, new SendRpcCommandRequest());
        entityCommandBuffer.AddComponent(entity, new RpcMessage
        {
            Message = (FixedString64Bytes) message
        });
        if (target != Entity.Null)
        {
            entityCommandBuffer.SetComponent(entity, new SendRpcCommandRequest
            {
                TargetConnection = target
            });
        }
    }
}
