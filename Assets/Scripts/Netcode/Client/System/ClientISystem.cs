using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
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
            Debug.Log("CLIENT " + command.ValueRO.Message);
            ecb.DestroyEntity(entity);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            SendMessageRpc("Hi!", ref ecb);
        }
        
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        
    }

    private void SendMessageRpc(string message, ref EntityCommandBuffer entityCommandBuffer)
    {
        var entity = entityCommandBuffer.CreateEntity();
        entityCommandBuffer.AddComponent(entity, new SendRpcCommandRequest());
        entityCommandBuffer.AddComponent(entity, new RpcMessage
        {
            Message = (FixedString64Bytes)message
        });
    }
}
