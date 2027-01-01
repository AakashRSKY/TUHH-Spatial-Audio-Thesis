
using UnityEngine;

public class SourceLabelBillboard : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] private Camera targetCamera;

    [Header("Billboard Settings")]
    [SerializeField] private bool keepUpright = true;

    private void LateUpdate()
    {
        // Find the active XR camera if no camera is assigned.
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera == null)
            return;

        Vector3 direction =
            targetCamera.transform.position - transform.position;

        // Prevent the label from tilting vertically.
        if (keepUpright)
        {
            direction.y = 0f;
        }

        if (direction.sqrMagnitude < 0.0001f)
            return;

        transform.rotation = Quaternion.LookRotation(
            direction.normalized,
            Vector3.up
        );
    }
}