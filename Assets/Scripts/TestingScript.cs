using Unity.NetCode;
using Unity.Networking.Transport;
using UnityEngine;

public class TestingScript : MonoBehaviour
{
    [SerializeField] private float checkTimer = 3f;
    [SerializeField] private EndpointStruct defaultConnectAddress;
    [SerializeField] private EndpointStruct defaultListenAddress;
    [SerializeField] private ushort autoConnectPort;
    [SerializeField] private Vector2 moveInput;

    private void Awake()
    {
        GetClientServerBootstrapValues();
    }

    private void Update()
    {
        if (checkTimer > 0f)
        {
            GetClientServerBootstrapValues();
            checkTimer -= Time.deltaTime;
        }
    }

    private void GetClientServerBootstrapValues()
    {
        defaultConnectAddress.IP = System.Text.Encoding.Default.GetString(ClientServerBootstrap.DefaultConnectAddress.GetRawAddressBytes().ToArray());
        defaultConnectAddress.Port = ClientServerBootstrap.DefaultConnectAddress.Port;
        defaultListenAddress.IP = System.Text.Encoding.Default.GetString(ClientServerBootstrap.DefaultListenAddress.GetRawAddressBytes().ToArray());
        defaultListenAddress.Port = ClientServerBootstrap.DefaultListenAddress.Port;
        autoConnectPort = ClientServerBootstrap.AutoConnectPort;

    }

    [System.Serializable]
    private struct EndpointStruct
    {
        public string IP;
        public ushort Port;
    }
}
