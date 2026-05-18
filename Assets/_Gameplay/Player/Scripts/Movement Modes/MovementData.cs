using UnityEngine;

// struct for passing data from the player move function to the movement mode and vice versa
public struct MovementData
{
    public Vector2 Input;
    public Vector3 MoveDirection;
    public Vector3 Velocity;
}
