using UnityEngine;

public class SpeakerPlacer : MonoBehaviour
{
    [Header("Room Configuration")]
    [SerializeField] private TextAsset roomConfigFile;

    [Header("Speaker Appearance")]
    [SerializeField] private GameObject speakerPrefab;

    [Header("Speaker Labels")]
    [SerializeField] private float labelHeight = 0.6f;
    [SerializeField] private float labelSize = 0.05f;

    [Header("Direction Indicators")]
    [SerializeField] private float arrowLength = 0.8f;
    [SerializeField] private float arrowWidth = 0.025f;

    private RoomConfig roomConfig;

    private void Start()
    {
        LoadRoomConfiguration();
    }

    private void LoadRoomConfiguration()
    {
        if (roomConfigFile == null)
        {
            Debug.LogError("Room configuration file is missing.");
            return;
        }

        roomConfig = JsonUtility.FromJson<RoomConfig>(
            roomConfigFile.text
        );

        if (roomConfig == null || roomConfig.speakers == null)
        {
            Debug.LogError("Invalid room configuration JSON.");
            return;
        }

        Debug.Log(
            $"Loaded room: {roomConfig.roomName}. " +
            $"Speakers: {roomConfig.speakers.Length}"
        );

        CreateSpeakers();
    }

    private void CreateSpeakers()
    {
        foreach (SpeakerConfig speaker in roomConfig.speakers)
        {
            Vector3 position = CoordinateConverter.SpatToUnity(
                speaker.position.x,
                speaker.position.y,
                speaker.position.z
            );

            Quaternion rotation =
                SpeakerOrientationConverter.SpatToUnity(
                    speaker.yaw,
                    speaker.pitch
                );

            GameObject speakerObject;

            if (speakerPrefab != null)
            {
                speakerObject = Instantiate(
                    speakerPrefab,
                    position,
                    rotation,
                    transform
                );
            }
            else
            {
                speakerObject = GameObject.CreatePrimitive(
                    PrimitiveType.Cube
                );

                speakerObject.transform.SetParent(transform);
                speakerObject.transform.position = position;
                speakerObject.transform.rotation = rotation;
            }

            speakerObject.name =
                $"Speaker_{speaker.id}_{speaker.name}";

            speakerObject.transform.localScale = Vector3.one;

            CreateSpeakerLabel(position, speaker);
            CreateDirectionIndicator(speakerObject.transform);
        }
    }

    private void CreateSpeakerLabel(
        Vector3 speakerPosition,
        SpeakerConfig speaker)
    {
        GameObject labelObject = new GameObject("SpeakerLabel");

        labelObject.transform.SetParent(transform, false);

        labelObject.transform.position =
            speakerPosition + Vector3.up * labelHeight;

        TextMesh textMesh = labelObject.AddComponent<TextMesh>();

        textMesh.text =
            $"SPK {speaker.id:D2}\n{speaker.name}\nCH {speaker.channel}";

        textMesh.characterSize = 0.03f;
        textMesh.fontSize = 32;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.black;

        labelObject.AddComponent<SpeakerLabelBillboard>();
    }

    private void CreateDirectionIndicator(Transform speakerTransform)
    {
        GameObject indicator = new GameObject("DirectionIndicator");

        indicator.transform.SetParent(speakerTransform, false);
        indicator.transform.localPosition = Vector3.zero;
        indicator.transform.localRotation = Quaternion.identity;

        LineRenderer line = indicator.AddComponent<LineRenderer>();

        line.positionCount = 2;
        line.useWorldSpace = false;
        line.startWidth = arrowWidth;
        line.endWidth = arrowWidth;

        line.material = new Material(
            Shader.Find("Sprites/Default")
        );

        line.startColor = Color.yellow;
        line.endColor = Color.yellow;

        line.SetPosition(0, Vector3.zero);
        line.SetPosition(1, Vector3.forward * arrowLength);
    }
}