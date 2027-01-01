using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class SpeakerDirectionIndicator : MonoBehaviour
{
    [SerializeField] private float arrowLength = 0.8f;
    [SerializeField] private float lineWidth = 0.025f;

    private void Awake()
    {
        LineRenderer line = GetComponent<LineRenderer>();

        line.positionCount = 2;
        line.useWorldSpace = false;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.material = new Material(
            Shader.Find("Sprites/Default")
        );

        line.startColor = Color.yellow;
        line.endColor = Color.yellow;

        line.SetPosition(0, Vector3.zero);
        line.SetPosition(1, Vector3.forward * arrowLength);
    }
}