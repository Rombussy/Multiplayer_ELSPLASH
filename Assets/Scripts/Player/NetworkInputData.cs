using Fusion;
using UnityEngine;

public struct NetworkInputData : INetworkInput
{
    public Vector2 move;
    public float yaw;
    public float pitch;
    public bool fire;
    public bool reload;
}
