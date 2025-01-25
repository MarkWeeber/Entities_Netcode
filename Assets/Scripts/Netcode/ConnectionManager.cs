using System.Net;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;
using UnityEngine;

public class ConnectionManager : MonoBehaviour
{
    [SerializeField] private string _ip = "127.0.0.1";
    [SerializeField] private ushort _port = 7979;

    public static World ServerWorld = null;
    public static World ClientWorld = null;

    public enum Role
    {
        ServerClient = 0,
        Server = 1,
        Client = 2
    }
    
    private static Role _role = Role.ServerClient;

    private NetworkStreamDriver _networkStreamDriver;
    private NetworkEndpoint _networkEndPoint;
    
    private void Start()
    {
        ManageCurrentMachineRole();
        Connect();
    }

    private void ManageCurrentMachineRole()
    {
        if (Application.isEditor)
        {
            _role = Role.ServerClient;
        }
        else if (
            Application.platform == RuntimePlatform.WindowsServer ||
            Application.platform == RuntimePlatform.LinuxServer ||
            Application.platform == RuntimePlatform.OSXServer
            )
        {
            _role = Role.Server;
        }
        else
        {
            _role = Role.Client;
        }
    }
    private void Connect()
    {
        if (_role == Role.ServerClient || _role == Role.Server)
        {
            ServerWorld = ClientServerBootstrap.CreateServerWorld("ServerWorld");
        }

        if (_role == Role.ServerClient || _role == Role.Client)
        {
            ClientWorld = ClientServerBootstrap.CreateClientWorld("ClientWorld");
        }

        foreach (var world in World.All) // delete default world
        {
            if (world.Flags == WorldFlags.Game)
            {
                world.Dispose();
                break;
            }
        }

        if (ServerWorld != null)
        {
            World.DefaultGameObjectInjectionWorld = ServerWorld;
        }
        else if (ClientWorld != null)
        {
            World.DefaultGameObjectInjectionWorld = ClientWorld;
        }

        if (ServerWorld != null) // make server world to listen to port
        {
            using var query = ServerWorld.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamDriver>());
            query.GetSingletonRW<NetworkStreamDriver>().ValueRW.Listen((ClientServerBootstrap.DefaultListenAddress.WithPort(_port)));
        }

        if (ClientWorld != null) // make client to connect to server
        {
            var serverAddress = IPAddress.Parse(_ip);
            var nativeArrayAddress = new NativeArray<byte>(serverAddress.GetAddressBytes().Length, Allocator.Temp);
            nativeArrayAddress.CopyFrom(serverAddress.GetAddressBytes());
            var networkEndpoint = NetworkEndpoint.AnyIpv4;
            networkEndpoint.SetRawAddressBytes(nativeArrayAddress);
            networkEndpoint.Port = _port;

            using var query = ClientWorld.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamDriver>());
            query.GetSingletonRW<NetworkStreamDriver>().ValueRW.Connect(ClientWorld.EntityManager, networkEndpoint);
        }
    }
}
