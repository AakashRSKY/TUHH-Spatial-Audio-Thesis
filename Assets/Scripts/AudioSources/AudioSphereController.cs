
using UnityEngine;
using TMPro;

public class AudioSphereController : MonoBehaviour
{
    [Header("SPAT Source")]
    [SerializeField] private int sourceIndex;
    [SerializeField] private string sourceName = "Audio Source";

    [Header("Source Label")]
    [SerializeField] private TMP_Text sourceLabel;

    public int SourceIndex => sourceIndex;
    public string SourceName => sourceName;

    [Header("Audio Parameters")]
    [SerializeField] private float gainDb;
    [SerializeField] private bool isMuted;

    public float GainDb => gainDb;
    public bool IsMuted => isMuted;

    [Header("SPAT Connection")]
    [SerializeField] private SpatOscClient spatClient;

    public void ConfigureSource(
        SpatOscClient client,
        int index,
        string name)
    {
        spatClient = client;
        sourceIndex = index;
        sourceName = name;

        UpdateObjectName();
        UpdateLabel();
    }

    public void UpdateSourceIdentity(int index, string name)
    {
        sourceIndex = index;
        sourceName = name;

        UpdateObjectName();
        UpdateLabel();
    }

    public void SetSpatPosition(Vector3 unityPosition)
    {
        transform.position = unityPosition;
    }

    public void RequestPositionChange(Vector3 unityPosition)
    {
        if (!CanSendCommand())
            return;

        Vector3 spatPosition =
            CoordinateConverter.UnityToSpat(unityPosition);

        spatClient.SendSourcePosition(
            sourceIndex,
            spatPosition
        );

        Debug.Log(
            $"Unity requested position change for source " +
            $"{sourceIndex}. " +
            $"Unity: {unityPosition}, SPAT: {spatPosition}"
        );
    }

    public void SetSourceColor(Color sourceColor)
    {
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        foreach (Renderer sphereRenderer in renderers)
        {
            MaterialPropertyBlock propertyBlock =
                new MaterialPropertyBlock();

            sphereRenderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor(
                "_BaseColor",
                sourceColor
            );

            propertyBlock.SetColor(
                "_Color",
                sourceColor
            );

            sphereRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void UpdateObjectName()
    {
        gameObject.name =
            $"AudioSource_{sourceIndex}_{sourceName}";
    }

    private void UpdateLabel()
    {
        if (sourceLabel == null)
        {
            sourceLabel = GetComponentInChildren<TMP_Text>(true);
        }

        if (sourceLabel == null)
        {
            Debug.LogWarning(
                $"Source label missing on source {sourceIndex}."
            );
            return;
        }

        string gainText = $"{gainDb:0.0} dB";
        string muteText = isMuted ? "MUTED" : "ACTIVE";

        sourceLabel.text = 
            $"{sourceIndex} | {sourceName}\n" +
            $"Gain: {gainText} | {muteText}";
    }

    public void UpdateAudioParameters(
        float newGainDb,
        bool newIsMuted,
        bool hasGain,
        bool hasMute)
    {
        if (hasGain)
            gainDb = newGainDb;

        if (hasMute)
            isMuted = newIsMuted;

        UpdateLabel();
    }

    public void RequestGainChange(float newGainDb)
    {
        if (!CanSendCommand())
            return;

        if (float.IsNaN(newGainDb) ||
            float.IsInfinity(newGainDb))
        {
            Debug.LogWarning("Invalid gain value.");
            return;
        }

        string address = $"/source/{sourceIndex}/gain";

        spatClient.SendMessage(address, newGainDb);

        Debug.Log(
            $"Requested gain change for source {sourceIndex}: " +
            $"{newGainDb:0.0} dB"
        );
    }

    public void RequestMuteChange(bool newIsMuted)
    {
        if (!CanSendCommand())
            return;

        string address = $"/source/{sourceIndex}/mute";

        int muteValue = newIsMuted ? 1 : 0;

        spatClient.SendMessage(address, muteValue);

        Debug.Log(
            $"Requested mute change for source {sourceIndex}: " +
            $"{newIsMuted}"
        );
    }

    private bool CanSendCommand()
    {
        if (spatClient == null)
        {
            Debug.LogError("SPAT client reference is missing.");
            return false;
        }

        if (!spatClient.IsInitialized)
        {
            Debug.LogWarning("SPAT client is not initialized.");
            return false;
        }

        if (sourceIndex < 1)
        {
            Debug.LogWarning("Invalid SPAT source index.");
            return false;
        }

        return true;
    }

    [ContextMenu("Test/Set Gain to -6 dB")]
    private void TestGain()
    {
        RequestGainChange(-6f);
    }

    [ContextMenu("Test/Mute Source")]
    private void TestMute()
    {
        RequestMuteChange(true);
    }

    [ContextMenu("Test/Unmute Source")]
    private void TestUnmute()
    {
        RequestMuteChange(false);
    }

    [ContextMenu("Test/Move Source +1m Unity X")]
    private void TestMoveSourceRight()
    {
        Vector3 targetPosition =
            transform.position + Vector3.right;

        RequestPositionChange(targetPosition);
    }

    [ContextMenu("Test/Move Source +1m Unity Z")]
    private void TestMoveSourceForward()
    {
        Vector3 targetPosition =
            transform.position + Vector3.forward;

        RequestPositionChange(targetPosition);
    }
}