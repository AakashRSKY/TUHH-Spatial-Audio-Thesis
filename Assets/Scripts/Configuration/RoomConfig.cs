using System;

[Serializable]
public class RoomConfig
{
    public string roomName;
    public string coordinateSystem;
    public string coordinateUnit;
    public SpeakerConfig[] speakers;
}

[Serializable]
public class SpeakerConfig
{
    public int id;
    public int channel;
    public string name;
    public PositionConfig position;
    public float yaw;
    public float pitch;
}

[Serializable]
public class PositionConfig
{
    public float x;
    public float y;
    public float z;
}