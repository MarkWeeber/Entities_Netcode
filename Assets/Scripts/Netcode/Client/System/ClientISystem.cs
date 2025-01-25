using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
partial struct ClientISystem : ISystem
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

        foreach (var (request, command, entity) in SystemAPI.Query
                     <RefRO<ReceiveRpcCommandRequest>, RefRO<RpcMessage>>()
                     .WithEntityAccess())
        {
            Debug.Log(command.ValueRO.Message);
            ecb.DestroyEntity(entity);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            SendMessageRpc("Hi!", state.EntityManager);
        }
        
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }

    private void SendMessageRpc(string message, EntityManager entityManager)
    {
        var entity = entityManager.CreateEntity(typeof(SendRpcCommandRequest), typeof(RpcMessage));
        entityManager.SetComponentData(entity, new RpcMessage
        {
            Message = (FixedString64Bytes)message
        });
    }
}
