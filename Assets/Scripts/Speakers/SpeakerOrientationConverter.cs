using UnityEngine;

public static class SpeakerOrientationConverter
{
    public static Quaternion SpatToUnity(float yaw, float pitch)
    {
        float yawRad = yaw * Mathf.Deg2Rad;
        float pitchRad = pitch * Mathf.Deg2Rad;

        // Direction in SPAT coordinates:
        // X and Y are horizontal; Z is vertical.
        Vector3 spatDirection = new Vector3(
            Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
            Mathf.Cos(yawRad) * Mathf.Cos(pitchRad),
            -Mathf.Sin(pitchRad)
        );

        // Convert SPAT coordinates to Unity coordinates.
        Vector3 unityDirection = new Vector3(
            spatDirection.x,
            spatDirection.z,
            spatDirection.y
        );

        return Quaternion.LookRotation(
            -unityDirection.normalized,
            Vector3.up
        );
    }
}