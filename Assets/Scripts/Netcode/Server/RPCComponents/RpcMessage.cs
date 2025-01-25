using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

public struct RpcMessage : IRpcCommand
{
    public FixedString64Bytes Message;
}
