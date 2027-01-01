
using UnityEngine;

public class AudioSourceManagerTest : MonoBehaviour
{
    [SerializeField]
    private AudioSourceManager sourceManager;

    private GameObject testSource;

    [ContextMenu("Test - Add Audio Source")]
    private void TestAddSource()
    {
        testSource = sourceManager.AddAudioSource(
            "Runtime_Test",
            new Vector3(1f, 1.5f, 2f)
        );
    }

    [ContextMenu("Test - Remove Audio Source")]
    private void TestRemoveSource()
    {
        if (testSource == null)
        {
            Debug.LogWarning("No test source to remove.");
            return;
        }

        int index = testSource
            .GetComponent<AudioSphereController>()
            .SourceIndex;

        sourceManager.RemoveAudioSource(index);
        testSource = null;
    }

    [ContextMenu("Test - Rename Source")]
    private void TestRenameSource()
    {
        if (testSource == null)
            return;

        testSource
            .GetComponent<AudioSphereController>()
            .RenameSource("Renamed_Source");
    }

    [ContextMenu("Test - Set Gain")]
    private void TestSetGain()
    {
        if (testSource == null)
            return;

        testSource
            .GetComponent<AudioSphereController>()
            .SetGain(-6f);
    }

    [ContextMenu("Test - Mute Source")]
    private void TestMuteSource()
    {
        if (testSource == null)
            return;

        testSource
            .GetComponent<AudioSphereController>()
            .SetMuted(true);
    }

    [ContextMenu("Test - Unmute Source")]
    private void TestUnmuteSource()
    {
        if (testSource == null)
            return;

        testSource
            .GetComponent<AudioSphereController>()
            .SetMuted(false);
    }
}