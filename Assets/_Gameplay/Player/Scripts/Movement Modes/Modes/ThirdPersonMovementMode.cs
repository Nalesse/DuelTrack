using UnityEngine;

public class ThirdPersonMovementMode : MovementMode
{
    // movement mode for standard third-person movement. This is the default movement mode
    public override MovementData Move(MovementData data)
    {
        Transform playerCamTransform = CameraManager.Instance.PlayerCameraTransform;
        
        // creates camera relative movement by using the cameras' polar coordinates and multiplying it with the input vector
        // project on plane gets rid of the y so that looking up/down does not affect movement
        Vector3 camForward = Vector3.ProjectOnPlane(playerCamTransform.forward, Vector3.up).normalized;
        // cross creates a vector that is perpendicular to the camForward. if they are not aligned,
        // then it can create movement issues like the movement speed being affected by the camera rotation
        Vector3 camRight = Vector3.Cross(Vector3.up, camForward);
        
        data.MoveDirection = camRight * data.Input.x + camForward * data.Input.y;
        
        return data;
    }
}
