using Unity.NetCode;
using UnityEngine;

public class AutoConnectBootstrap : ClientServerBootstrap
{
    public override bool Initialize(string defaultWorldName)
    {
        return false;
    }
}
