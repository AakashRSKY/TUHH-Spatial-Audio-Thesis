
using UnityEngine;

public class AudioSphereController : MonoBehaviour
{
    [Header("SPAT Connection")]
    [SerializeField] private SpatOscClient spatClient;

    [Header("SPAT Source")]
    [SerializeField] private int sourceIndex = 1;

    [Header("Position Update")]
    [SerializeField] private float updateInterval = 0.05f;
    [SerializeField] private float positionThreshold = 0.01f;

    [Header("Coordinate Mapping")]
    [SerializeField] private bool swapYAndZ = true;
    [SerializeField] private Vector3 coordinateOffset = Vector3.zero;

    [Header("Source Identity")]
    [SerializeField] private string sourceName = "Audio Source";

    [Header("Audio Parameters")]
    [SerializeField] private float gainDb = 0f;
    [SerializeField] private bool isMuted = false;

    private Vector3 lastSentPosition;
    private float updateTimer;
    private bool hasSentInitialPosition;

    public int SourceIndex => sourceIndex;
    public string SourceName => sourceName;
    public float GainDb => gainDb;
    public bool IsMuted => isMuted;

    public void ConfigureSource(SpatOscClient client, int index, string name)
    {
        spatClient = client;
        sourceIndex = index;
        sourceName = name;
    }

    private void Start()
    {
        if (spatClient == null)
        {
            spatClient = FindFirstObjectByType<SpatOscClient>();
        }

        if (spatClient == null)
        {
            Debug.LogError(
                "AudioSphereController: SpatOscClient not found."
            );

            enabled = false;
            return;
        }

        if (sourceIndex < 1)
        {
            Debug.LogError(
                "SPAT source index must be 1 or higher."
            );

            enabled = false;
            return;
        }

        // Subscribe to incoming SPAT position updates.
        spatClient.SourcePositionReceived += OnSpatPositionReceived;

        Debug.Log(
            $"AudioSphereController: Connected to SPAT source {sourceIndex}."
        );
    }

    public void RenameSource(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            Debug.LogWarning("Source name cannot be empty.");
            return;
        }

        sourceName = newName.Trim();
        gameObject.name = $"AudioSource_{sourceIndex}_{sourceName}";

        if (spatClient != null && spatClient.IsInitialized)
        {
            spatClient.SendMessage(
                $"/source/{sourceIndex}/name",
                sourceName
            );
        }

        Debug.Log($"Source {sourceIndex} renamed to {sourceName}.");
    }

    public void SetGain(float newGainDb)
    {
        gainDb = Mathf.Clamp(newGainDb, -60f, 12f);

        if (spatClient != null && spatClient.IsInitialized)
        {
            spatClient.SendMessage(
                $"/source/{sourceIndex}/gain",
                gainDb
            );
        }

        Debug.Log($"Source {sourceIndex} gain set to {gainDb} dB.");
    }

    public void SetMuted(bool muted)
    {
        isMuted = muted;

        if (spatClient != null && spatClient.IsInitialized)
        {
            spatClient.SendMessage(
                $"/source/{sourceIndex}/mute",
                muted ? 1 : 0
            );
        }

        Debug.Log($"Source {sourceIndex} mute state: {isMuted}.");
    }

    private void OnDestroy()
    {
        if (spatClient != null)
        {
            spatClient.SourcePositionReceived -= OnSpatPositionReceived;
        }
    }

    private void Update()
    {
        if (spatClient == null || !spatClient.IsInitialized)
            return;

        updateTimer += Time.deltaTime;

        if (updateTimer < updateInterval)
            return;

        updateTimer = 0f;

        Vector3 spatPosition = ConvertToSpatCoordinates(
            transform.position
        );

        if (!hasSentInitialPosition ||
            Vector3.Distance(
                spatPosition,
                lastSentPosition
            ) > positionThreshold)
        {
            SendPosition(spatPosition);
        }
    }

    // Receives position updates from SPAT.
    private void OnSpatPositionReceived(
        int receivedSourceIndex,
        Vector3 spatPosition)
    {
        // Ignore updates belonging to other sources.
        if (receivedSourceIndex != sourceIndex)
            return;

        // Convert SPAT coordinates into Unity coordinates.
        Vector3 unityPosition = ConvertToUnityCoordinates(
            spatPosition
        );

        // Update the sphere position.
        transform.position = unityPosition;

        // Prevent Unity from immediately sending the same
        // position back to SPAT.
        lastSentPosition = spatPosition;
        hasSentInitialPosition = true;

        Debug.Log(
            $"SPAT source {sourceIndex} updated Unity position: " +
            $"{unityPosition}"
        );
    }

    private Vector3 ConvertToSpatCoordinates(
        Vector3 unityPosition)
    {
        Vector3 position;

        if (swapYAndZ)
        {
            position = new Vector3(
                unityPosition.x,
                unityPosition.z,
                unityPosition.y
            );
        }
        else
        {
            position = unityPosition;
        }

        return position + coordinateOffset;
    }

    private Vector3 ConvertToUnityCoordinates(
        Vector3 spatPosition)
    {
        // Reverse the coordinate offset.
        Vector3 position = spatPosition - coordinateOffset;

        if (swapYAndZ)
        {
            position = new Vector3(
                position.x,
                position.z,
                position.y
            );
        }

        return position;
    }

    private void SendPosition(Vector3 position)
    {
        string address = $"/source/{sourceIndex}/xyz";

        spatClient.SendMessage(
            address,
            position.x,
            position.y,
            position.z
        );

        lastSentPosition = position;
        hasSentInitialPosition = true;
    }
}