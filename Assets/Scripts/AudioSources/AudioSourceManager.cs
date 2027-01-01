
using System;
using System.Collections.Generic;
using UnityEngine;

public class AudioSourceManager : MonoBehaviour
{
    [Serializable]
    public class AudioSourceDefinition
    {
        public string sourceName = "Audio Source";

        [Min(1)]
        public int spatSourceIndex = 1;

        public Vector3 initialPosition =
            new Vector3(0f, 1.5f, 2f);
    }

    [Header("SPAT Connection")]
    [SerializeField] private SpatOscClient spatClient;

    [Header("Audio Sphere")]
    [SerializeField] private GameObject audioSpherePrefab;

    [Header("Initial Sources")]
    [SerializeField]
    private List<AudioSourceDefinition> initialSources =
        new List<AudioSourceDefinition>();
    
    [SerializeField]
    private int firstRuntimeSourceIndex = 1;

    private readonly Dictionary<int, GameObject> activeSources =
        new Dictionary<int, GameObject>();

    private int nextSourceIndex = 1;

    public IReadOnlyDictionary<int, GameObject> ActiveSources =>
        activeSources;

    private void Start()
    {
        InitializeSources();
    }

    private void InitializeSources()
    {
        nextSourceIndex = firstRuntimeSourceIndex;

        if (spatClient == null || audioSpherePrefab == null)
        {
            Debug.LogError(
                "AudioSourceManager: Missing SPAT client or sphere prefab."
            );
            return;
        }

        foreach (AudioSourceDefinition definition in initialSources)
        {
            if (CreateAudioSource(
                definition.sourceName,
                definition.spatSourceIndex,
                definition.initialPosition) != null)
            {
                nextSourceIndex = Mathf.Max(
                    nextSourceIndex,
                    definition.spatSourceIndex + 1
                );
            }
        }

        Debug.Log(
            $"AudioSourceManager initialized. " +
            $"Active sources: {activeSources.Count}"
        );
    }

    public GameObject AddAudioSource(
        string sourceName,
        Vector3 initialPosition)
    {
        while (activeSources.ContainsKey(nextSourceIndex))
        {
            nextSourceIndex++;
        }

        int index = nextSourceIndex++;

        return CreateAudioSource(
            sourceName,
            index,
            initialPosition
        );
    }

    private GameObject CreateAudioSource(
        string sourceName,
        int sourceIndex,
        Vector3 initialPosition)
    {
        if (sourceIndex < 1)
        {
            Debug.LogError("Invalid SPAT source index.");
            return null;
        }

        if (activeSources.ContainsKey(sourceIndex))
        {
            Debug.LogError(
                $"SPAT source index {sourceIndex} is already in use."
            );
            return null;
        }

        if (audioSpherePrefab == null || spatClient == null)
        {
            Debug.LogError("AudioSourceManager is not configured.");
            return null;
        }

        GameObject sphere = Instantiate(
            audioSpherePrefab,
            initialPosition,
            Quaternion.identity,
            transform
        );

        sphere.name = $"AudioSource_{sourceIndex}_{sourceName}";

        AudioSphereController controller =
            sphere.GetComponent<AudioSphereController>();

        if (controller == null)
        {
            Debug.LogError(
                "Audio sphere prefab has no AudioSphereController."
            );

            Destroy(sphere);
            return null;
        }

        controller.ConfigureSource(spatClient, sourceIndex, sourceName);

        activeSources.Add(sourceIndex, sphere);

        Debug.Log(
            $"Created audio source: {sphere.name}, " +
            $"SPAT index: {sourceIndex}"
        );

        return sphere;
    }

    public bool RemoveAudioSource(int sourceIndex)
    {
        if (!activeSources.TryGetValue(
            sourceIndex,
            out GameObject sphere))
        {
            Debug.LogWarning(
                $"Audio source {sourceIndex} was not found."
            );
            return false;
        }

        activeSources.Remove(sourceIndex);

        Destroy(sphere);

        Debug.Log(
            $"Removed Unity audio source with SPAT index {sourceIndex}."
        );

        return true;
    }

    public GameObject GetSource(int sourceIndex)
    {
        if (activeSources.TryGetValue(
            sourceIndex,
            out GameObject source))
        {
            return source;
        }

        return null;
    }
}