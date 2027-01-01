using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class SpatOscClient : MonoBehaviour
{
    [Header("SPAT Destination")]
    [SerializeField] private string spatIPAddress = "192.168.0.103";
    [SerializeField] private int spatPort = 9000;

    [Header("Unity OSC Receiver")]
    [SerializeField] private int unityReceivePort = 9001;

    [Header("Debug")]
    [SerializeField] private bool logOutgoingMessages = true;
    [SerializeField] private bool logIncomingMessages = true;

    private UdpClient udpClient;
    private IPEndPoint spatEndPoint;

    private bool isInitialized;

    public event Action<int, Vector3> SourcePositionReceived;
    public event Action<string, object[]> OscMessageReceived;

    public bool IsInitialized => isInitialized;

    private void Awake()
    {
        Initialize();
    }

    private void Update()
    {
        ReceiveMessages();
    }

    private void OnDestroy()
    {
        Shutdown();
    }

    private void Initialize()
    {
        try
        {
            if (!IPAddress.TryParse(spatIPAddress, out IPAddress spatAddress))
            {
                Debug.LogError(
                    $"Invalid SPAT IP address: {spatIPAddress}"
                );
                return;
            }

            spatEndPoint = new IPEndPoint(spatAddress, spatPort);

            udpClient = new UdpClient(unityReceivePort);

            isInitialized = true;

            Debug.Log(
                $"OSC client initialized. " +
                $"SPAT: {spatIPAddress}:{spatPort}, " +
                $"Unity receiver: {unityReceivePort}"
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to initialize OSC client: {exception.Message}"
            );

            Shutdown();
        }
    }

    public void SendMessage(string address, params object[] arguments)
    {
        if (!isInitialized || udpClient == null)
        {
            Debug.LogError("OSC client is not initialized.");
            return;
        }

        if (string.IsNullOrWhiteSpace(address) || !address.StartsWith("/"))
        {
            Debug.LogError("Invalid OSC address.");
            return;
        }

        try
        {
            byte[] packet = BuildOscMessage(address, arguments);

            udpClient.Send(
                packet,
                packet.Length,
                spatEndPoint
            );

            if (logOutgoingMessages)
            {
                Debug.Log(
                    $"OSC OUT: {address} {FormatArguments(arguments)}"
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"OSC transmission failed: {exception.Message}"
            );
        }
    }


    public void SendSourcePosition(
        int sourceIndex,
        Vector3 spatPosition)
    {
        if (!isInitialized || udpClient == null)
        {
            Debug.LogError(
                "Cannot send position: OSC client is not initialized."
            );
            return;
        }

        if (sourceIndex < 1)
        {
            Debug.LogWarning("Invalid SPAT source index.");
            return;
        }

        if (float.IsNaN(spatPosition.x) ||
            float.IsNaN(spatPosition.y) ||
            float.IsNaN(spatPosition.z) ||
            float.IsInfinity(spatPosition.x) ||
            float.IsInfinity(spatPosition.y) ||
            float.IsInfinity(spatPosition.z))
        {
            Debug.LogWarning("Invalid SPAT source position.");
            return;
        }

        string address = $"/source/{sourceIndex}/xyz";

        SendMessage(
            address,
            spatPosition.x,
            spatPosition.y,
            spatPosition.z
        );

        Debug.Log(
            $"Requested SPAT position update for source {sourceIndex}: " +
            $"{spatPosition}"
        );
    }

    private void ReceiveMessages()
    {
        if (!isInitialized || udpClient == null)
            return;

        try
        {
            // Process all currently available UDP packets.
            while (udpClient.Available > 0)
            {
                IPEndPoint remoteEndPoint =
                    new IPEndPoint(IPAddress.Any, 0);

                byte[] packet = udpClient.Receive(ref remoteEndPoint);

                ParseIncomingMessage(packet, remoteEndPoint);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"OSC reception error: {exception.Message}"
            );
        }
    }

    private void ParseIncomingMessage(
        byte[] packet,
        IPEndPoint remoteEndPoint)
    {
        try
        {
            int offset = 0;
            string address = ReadOscString(packet, ref offset);

            // Handle OSC bundles.
            if (address == "#bundle")
            {
                // Skip the 8-byte OSC timetag.
                offset += 8;

                while (offset + 4 <= packet.Length)
                {
                    int elementSize = ReadOscInt(packet, ref offset);

                    if (elementSize <= 0 ||
                        offset + elementSize > packet.Length)
                    {
                        Debug.LogWarning("Invalid OSC bundle element.");
                        return;
                    }

                    byte[] element = new byte[elementSize];

                    Array.Copy(
                        packet,
                        offset,
                        element,
                        0,
                        elementSize
                    );

                    offset += elementSize;

                    // Parse the individual message or nested bundle.
                    ParseIncomingMessage(element, remoteEndPoint);
                }

                return;
            }

            // Handle individual OSC messages.
            string typeTag = ReadOscString(packet, ref offset);

            if (string.IsNullOrEmpty(typeTag) ||
                !typeTag.StartsWith(","))
            {
                return;
            }

            List<object> arguments = new List<object>();

            for (int i = 1; i < typeTag.Length; i++)
            {
                switch (typeTag[i])
                {
                    case 'f':
                        arguments.Add(ReadOscFloat(packet, ref offset));
                        break;

                    case 'i':
                        arguments.Add(ReadOscInt(packet, ref offset));
                        break;

                    case 's':
                        arguments.Add(ReadOscString(packet, ref offset));
                        break;

                    case 'T':
                        arguments.Add(true);
                        break;

                    case 'F':
                        arguments.Add(false);
                        break;

                    default:
                        Debug.LogWarning(
                            $"Unsupported OSC type: {typeTag[i]}"
                        );
                        return;
                }
            }

            if (logIncomingMessages)
            {
                Debug.Log(
                    $"OSC IN from {remoteEndPoint}: " +
                    $"{address} {string.Join(", ", arguments)}"
                );
            }

            ProcessIncomingMessage(address, arguments);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"Could not parse incoming OSC packet: {exception.Message}"
            );
        }
    }

    private byte[] BuildOscMessage(
        string address,
        object[] arguments)
    {
        List<byte> packet = new List<byte>();

        // OSC address.
        WriteOscString(packet, address);

        // Construct OSC type tag.
        StringBuilder typeTag = new StringBuilder(",");

        foreach (object argument in arguments)
        {
            if (argument is float || argument is double)
                typeTag.Append('f');
            else if (argument is int)
                typeTag.Append('i');
            else if (argument is string)
                typeTag.Append('s');
            else if (argument is bool)
                typeTag.Append((bool)argument ? 'T' : 'F');
            else
                throw new ArgumentException(
                    $"Unsupported OSC argument type: {argument?.GetType()}"
                );
        }

        WriteOscString(packet, typeTag.ToString());

        // Write argument values.
        foreach (object argument in arguments)
        {
            if (argument is float floatValue)
            {
                WriteOscFloat(packet, floatValue);
            }
            else if (argument is double doubleValue)
            {
                WriteOscFloat(packet, (float)doubleValue);
            }
            else if (argument is int intValue)
            {
                WriteOscInt(packet, intValue);
            }
            else if (argument is string stringValue)
            {
                WriteOscString(packet, stringValue);
            }

            // OSC booleans T and F carry no additional data.
        }

        return packet.ToArray();
    }

    private void WriteOscString(List<byte> packet, string value)
    {
        byte[] stringBytes = Encoding.UTF8.GetBytes(value);

        packet.AddRange(stringBytes);
        packet.Add(0);

        while (packet.Count % 4 != 0)
        {
            packet.Add(0);
        }
    }

    private void WriteOscInt(List<byte> packet, int value)
    {
        byte[] bytes = BitConverter.GetBytes(value);

        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);

        packet.AddRange(bytes);
    }

    private void WriteOscFloat(List<byte> packet, float value)
    {
        byte[] bytes = BitConverter.GetBytes(value);

        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);

        packet.AddRange(bytes);
    }

    private string ReadOscString(byte[] packet, ref int offset)
    {
        int start = offset;

        while (offset < packet.Length && packet[offset] != 0)
        {
            offset++;
        }

        if (offset >= packet.Length)
            throw new Exception("Invalid OSC string.");

        string value = Encoding.UTF8.GetString(
            packet,
            start,
            offset - start
        );

        offset++;

        while (offset % 4 != 0)
        {
            offset++;
        }

        return value;
    }

    private int ReadOscInt(byte[] packet, ref int offset)
    {
        if (offset + 4 > packet.Length)
            throw new Exception("Invalid OSC integer.");

        byte[] bytes = new byte[4];

        Array.Copy(packet, offset, bytes, 0, 4);

        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);

        offset += 4;

        return BitConverter.ToInt32(bytes, 0);
    }

    private float ReadOscFloat(byte[] packet, ref int offset)
    {
        if (offset + 4 > packet.Length)
            throw new Exception("Invalid OSC float.");

        byte[] bytes = new byte[4];

        Array.Copy(packet, offset, bytes, 0, 4);

        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);

        offset += 4;

        return BitConverter.ToSingle(bytes, 0);
    }
    
    private void ProcessIncomingMessage(
        string address,
        List<object> arguments)
    {
        // Publish every successfully parsed OSC message.
        // Other components can subscribe to this event.
        OscMessageReceived?.Invoke(
            address,
            arguments.ToArray()
        );

        // Existing SPAT position processing.
        string[] parts = address.Split('/');

        if (parts.Length != 4 ||
            parts[1] != "source" ||
            parts[3] != "aed")
        {
            return;
        }

        if (!int.TryParse(parts[2], out int sourceIndex))
            return;

        if (arguments.Count < 3)
            return;

        if (!(arguments[0] is float azimuth) ||
            !(arguments[1] is float elevation) ||
            !(arguments[2] is float distance))
        {
            return;
        }

        float azimuthRad = azimuth * Mathf.Deg2Rad;
        float elevationRad = elevation * Mathf.Deg2Rad;

        float x = distance *
                Mathf.Sin(azimuthRad) *
                Mathf.Cos(elevationRad);

        float y = distance *
                Mathf.Cos(azimuthRad) *
                Mathf.Cos(elevationRad);

        float z = distance * Mathf.Sin(elevationRad);

        Vector3 spatPosition = new Vector3(x, y, z);

        SourcePositionReceived?.Invoke(
            sourceIndex,
            spatPosition
        );
    }

    private string FormatArguments(object[] arguments)
    {
        if (arguments == null || arguments.Length == 0)
            return "(no arguments)";

        return string.Join(", ", arguments);
    }

    private void Shutdown()
    {
        isInitialized = false;

        if (udpClient != null)
        {
            udpClient.Close();
            udpClient.Dispose();
            udpClient = null;
        }
    }

    [ContextMenu("Request SPAT Source IDs")]
    private void RequestSourceIds()
    {
        SendMessage("/global/project/source/remotenumber/?");
    }

    [ContextMenu("Request All SPAT Sources")]
    private void RequestAllSources()
    {
        SendMessage("/source/*/dump");
    }

    [ContextMenu("Request SPAT Source 1 Dump")]
    private void RequestSource1Dump()
    {
        SendMessage("/source/1/dump");
    }

    [ContextMenu("Test - Get SPAT Source Count")]
    private void TestGetSourceCount()
    {
        SendMessage("/global/project/source/count/get", 0);
    }
}