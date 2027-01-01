using UnityEngine;

public static class CoordinateConverter
{
    // SPAT coordinates: X, Y, Z
    // Unity coordinates: X, Y, Z (Y is vertical)

    public static Vector3 SpatToUnity(
        float x,
        float y,
        float z)
    {
        return new Vector3(x, z, y);
    }
}