using UnityEngine;

public class RoomReferenceGeometry : MonoBehaviour
{
    [Header("Reference Area")]
    [SerializeField] private float floorSize = 10f;
    [SerializeField] private float gridSpacing = 1f;

    [Header("Grid Appearance")]
    [SerializeField] private float gridLineThickness = 0.01f;
    [SerializeField] private float gridLineHeight = 0.01f;

    [Header("Coordinate Axes")]
    [SerializeField] private float axisLength = 5.5f;
    [SerializeField] private float axisThickness = 0.035f;

    private Transform geometryRoot;

    private void Start()
    {
        BuildReferenceGeometry();
    }

    private void BuildReferenceGeometry()
    {
        geometryRoot = new GameObject("ReferenceGeometry").transform;
        geometryRoot.SetParent(transform, false);

        CreateFloor();
        CreateGrid();
        CreateAxes();
    }

    private void CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(
            PrimitiveType.Plane
        );

        floor.name = "ReferenceFloor";
        floor.transform.SetParent(geometryRoot, false);
        floor.transform.localPosition = Vector3.zero;

        // Unity Plane has a default size of 10 x 10 units.
        floor.transform.localScale =
            Vector3.one * (floorSize / 10f);
    }

    private void CreateGrid()
    {
        float halfSize = floorSize / 2f;

        for (float position = -halfSize;
             position <= halfSize + 0.001f;
             position += gridSpacing)
        {
            // Lines parallel to the X axis.
            CreateLine(
                "Grid_X_" + position,
                new Vector3(-halfSize, 0.01f, position),
                new Vector3(halfSize, 0.01f, position),
                gridLineThickness,
                gridLineHeight,
                Color.gray
            );

            // Lines parallel to the Z axis.
            CreateLine(
                "Grid_Z_" + position,
                new Vector3(position, 0.01f, -halfSize),
                new Vector3(position, 0.01f, halfSize),
                gridLineThickness,
                gridLineHeight,
                Color.gray
            );
        }
    }

    private void CreateAxes()
    {
        // X axis: red
        CreateLine(
            "Axis_X",
            new Vector3(-axisLength, 0.025f, 0f),
            new Vector3(axisLength, 0.025f, 0f),
            axisThickness,
            axisThickness,
            Color.red
        );

        // Z axis: blue
        CreateLine(
            "Axis_Z",
            new Vector3(0f, 0.025f, -axisLength),
            new Vector3(0f, 0.025f, axisLength),
            axisThickness,
            axisThickness,
            Color.blue
        );

        // Y axis: green, vertical
        CreateLine(
            "Axis_Y",
            new Vector3(0f, 0f, 0f),
            new Vector3(0f, axisLength, 0f),
            axisThickness,
            axisThickness,
            Color.green
        );
    }

    private void CreateLine(
        string objectName,
        Vector3 start,
        Vector3 end,
        float width,
        float height,
        Color color)
    {
        GameObject line = GameObject.CreatePrimitive(
            PrimitiveType.Cube
        );

        line.name = objectName;
        line.transform.SetParent(geometryRoot, false);

        Vector3 difference = end - start;
        Vector3 midpoint = (start + end) / 2f;

        line.transform.localPosition = midpoint;
        line.transform.localRotation = Quaternion.LookRotation(
            difference.normalized
        );

        line.transform.localScale = new Vector3(
            width,
            height,
            difference.magnitude
        );

        Renderer lineRenderer = line.GetComponent<Renderer>();
        lineRenderer.material.color = color;

        Collider lineCollider = line.GetComponent<Collider>();

        if (lineCollider != null)
        {
            Destroy(lineCollider);
        }
    }
}