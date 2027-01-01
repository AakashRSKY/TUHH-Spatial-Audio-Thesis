using UnityEngine;

public class SpeakerLabelBillboard : MonoBehaviour
{
    private Camera mainCamera;

    private void LateUpdate()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        // TextMesh faces its local positive Z direction.
        // Point that direction towards the camera.
        Vector3 direction =
            mainCamera.transform.position - transform.position;

        transform.rotation = Quaternion.LookRotation(
            direction,
            Vector3.up
        );
    }
}