using UnityEngine;

public class ConstructionToolMovementMode : MovementMode
{
    // Movement mode for when in the construction tool.
    // gets rid of the camera relative movement in the third-person movement mode and instead only used input for movement
    public override MovementData Move(MovementData data)
    {
        data.MoveDirection = new Vector3(data.Input.x, 0, data.Input.y).normalized;
        return data;
    }
}
