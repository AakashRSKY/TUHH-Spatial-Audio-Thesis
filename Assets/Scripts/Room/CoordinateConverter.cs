using UnityEngine;

public static class CoordinateConverter
{
    // SPAT: X, Y, Z (Z is vertical)
    // Unity: X, Y, Z (Y is vertical)

    public static Vector3 SpatToUnity(Vector3 spatPosition)
    {
        return new Vector3(
            spatPosition.x,
            spatPosition.z,
            spatPosition.y
        );
    }

    // Compatibility overload for scripts passing three floats.
    public static Vector3 SpatToUnity(float x, float y, float z)
    {
        return SpatToUnity(new Vector3(x, y, z));
    }

    public static Vector3 UnityToSpat(Vector3 unityPosition)
    {
        return new Vector3(
            unityPosition.x,
            unityPosition.z,
            unityPosition.y
        );
    }
}