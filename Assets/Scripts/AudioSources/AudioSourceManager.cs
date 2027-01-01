
using System;
using System.Collections.Generic;
using UnityEngine;

public class AudioSourceManager : MonoBehaviour
{
    [Header("SPAT Connection")]
    [SerializeField] private SpatOscClient spatClient;

    [Header("Audio Sphere")]
    [SerializeField] private GameObject audioSpherePrefab;

    private class SourceState
    {
        public string sourceName = "Audio Source";
        public Color color = Color.white;
        public Vector3 spatPosition;

        public bool hasName;
        public bool hasColor;
        public bool hasPosition;

        public float gainDb;
        public bool isMuted;

        public bool hasGain;
        public bool hasMute;
    }

    private readonly Dictionary<int, SourceState> sourceStates =
        new Dictionary<int, SourceState>();

    private readonly Dictionary<int, GameObject> activeSources =
        new Dictionary<int, GameObject>();

    public IReadOnlyDictionary<int, GameObject> ActiveSources =>
        activeSources;

    private void Start()
    {
        if (spatClient == null)
        {
            Debug.LogError(
                "AudioSourceManager: SPAT client is missing."
            );
            return;
        }

        if (audioSpherePrefab == null)
        {
            Debug.LogError(
                "AudioSourceManager: Audio sphere prefab is missing."
            );
            return;
        }

        spatClient.OscMessageReceived += OnOscMessageReceived;
        spatClient.SourcePositionReceived += OnSourcePositionReceived;

        Debug.Log("AudioSourceManager: Listening for SPAT sources.");

        RequestAllSources();
    }

    private void OnDestroy()
    {
        if (spatClient == null)
            return;

        spatClient.OscMessageReceived -= OnOscMessageReceived;
        spatClient.SourcePositionReceived -= OnSourcePositionReceived;
    }

    [ContextMenu("Refresh SPAT Sources")]
    public void RequestAllSources()
    {
        if (spatClient == null || !spatClient.IsInitialized)
        {
            Debug.LogWarning(
                "AudioSourceManager: SPAT client is not initialized."
            );
            return;
        }

        Debug.Log("Requesting all SPAT source information.");

        spatClient.SendMessage("/source/*/dump");
    }

    private void OnOscMessageReceived(
        string address,
        object[] arguments)
    {
        string[] parts = address.Split('/');

        if (parts.Length != 4 ||
            parts[1] != "source" ||
            !int.TryParse(parts[2], out int sourceIndex) ||
            sourceIndex < 1)
        {
            return;
        }

        string parameter = parts[3];

        SourceState state = GetOrCreateState(sourceIndex);

        switch (parameter)
        {
            case "name":
                if (arguments.Length < 1 ||
                    !(arguments[0] is string sourceName))
                    return;

                if (string.IsNullOrWhiteSpace(sourceName))
                    return;

                state.sourceName = sourceName.Trim();
                state.hasName = true;

                UpdateOrCreateSphere(sourceIndex, state);
                break;

            case "color":
                if (arguments.Length < 1 ||
                    !(arguments[0] is string colorString))
                    return;

                if (!ColorUtility.TryParseHtmlString(
                    colorString,
                    out Color sourceColor))
                {
                    Debug.LogWarning(
                        $"Invalid SPAT colour for source {sourceIndex}: " +
                        colorString
                    );
                    return;
                }

                state.color = sourceColor;
                state.hasColor = true;

                UpdateOrCreateSphere(sourceIndex, state);
                break;

            case "gain":
                if (arguments.Length < 1)
                    return;

                if (arguments[0] is float gainFloat)
                {
                    state.gainDb = gainFloat;
                }
                else if (arguments[0] is int gainInt)
                {
                    state.gainDb = gainInt;
                }
                else
                {
                    return;
                }

                state.hasGain = true;
                UpdateOrCreateSphere(sourceIndex, state);
                break;

            case "mute":
                if (arguments.Length < 1)
                    return;

                if (arguments[0] is int muteInt)
                {
                    state.isMuted = muteInt != 0;
                }
                else if (arguments[0] is float muteFloat)
                {
                    state.isMuted = muteFloat != 0f;
                }
                else if (arguments[0] is bool muteBool)
                {
                    state.isMuted = muteBool;
                }
                else
                {
                    return;
                }

                state.hasMute = true;
                UpdateOrCreateSphere(sourceIndex, state);
                break;
        }
    }

    private void OnSourcePositionReceived(
        int sourceIndex,
        Vector3 spatPosition)
    {
        if (sourceIndex < 1)
            return;

        SourceState state = GetOrCreateState(sourceIndex);

        state.spatPosition = spatPosition;
        state.hasPosition = true;

        UpdateOrCreateSphere(sourceIndex, state);
    }

    private SourceState GetOrCreateState(int sourceIndex)
    {
        if (!sourceStates.TryGetValue(
            sourceIndex,
            out SourceState state))
        {
            state = new SourceState();
            sourceStates.Add(sourceIndex, state);
        }

        return state;
    }

    private void UpdateOrCreateSphere(
        int sourceIndex,
        SourceState state)
    {
        // Wait until SPAT provides the source name.
        if (!state.hasName)
            return;

        if (!activeSources.TryGetValue(
            sourceIndex,
            out GameObject sphere))
        {
            Vector3 initialPosition = state.hasPosition
                ? ConvertToUnityCoordinates(state.spatPosition)
                : Vector3.zero;

            sphere = Instantiate(
                audioSpherePrefab,
                initialPosition,
                Quaternion.identity,
                transform
            );

            AudioSphereController controller =
                sphere.GetComponent<AudioSphereController>();

            if (controller == null)
            {
                Debug.LogError(
                    "AudioSphere prefab has no AudioSphereController."
                );

                Destroy(sphere);
                return;
            }

            controller.ConfigureSource(
                spatClient,
                sourceIndex,
                state.sourceName
            );

            activeSources.Add(sourceIndex, sphere);

            Debug.Log(
                $"Created visual sphere for SPAT source " +
                $"{sourceIndex}: {state.sourceName}"
            );
        }

        AudioSphereController sphereController =
            sphere.GetComponent<AudioSphereController>();

        sphereController.UpdateSourceIdentity(
            sourceIndex,
            state.sourceName
        );

        if (state.hasPosition)
        {
            sphereController.SetSpatPosition(
                ConvertToUnityCoordinates(state.spatPosition)
            );
        }

        if (state.hasColor)
        {
            sphereController.SetSourceColor(state.color);
        }

        if (state.hasGain || state.hasMute)
        {
            sphereController.UpdateAudioParameters(
                state.gainDb,
                state.isMuted,
                state.hasGain,
                state.hasMute
            );
        }
    }

    private Vector3 ConvertToUnityCoordinates(
        Vector3 spatPosition)
    {
        // SPAT: X, Y, Z (Z is vertical)
        // Unity: X, Y, Z (Y is vertical)
        return new Vector3(
            spatPosition.x,
            spatPosition.z,
            spatPosition.y
        );
    }

    public GameObject GetSource(int sourceIndex)
    {
        activeSources.TryGetValue(
            sourceIndex,
            out GameObject sphere
        );

        return sphere;
    }
}