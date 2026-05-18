using System;
using System.Collections;
using UnityEngine;

// controls player movement and interactions between the player and other systems. This script is getting too large, so the player movement should be split into its own script.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    #region Events
    // player controller -> player visual events
    public event Action<float> OnPlayerMove;
    public event Action OnPlayerJump;
    public event Action OnPlayerLand;
    public event Action OnPlayerFall;
    #endregion
    
    #region Movement Variables

    // enum that tracks the current direction the player is facing. Used by the grid system for placing objects
    public Direction CurrentFacingDirection { get; private set; } = Direction.North;

    [Header("References")]
    [SerializeField] private MovementInputReaderSO inputReader; // reads input for moving the player
    [Header("Settings")]
    [SerializeField] private float walkSpeed = 3;
    [SerializeField] private float runSpeed = 6;
    
    private float idleSpeed;
    private float currentSpeed;
    // speed coroutines for creating smoother player positions
    private Quaternion previousRotation;
    private Coroutine rotationCoroutine;
    private Coroutine speedCoroutine;
    private CharacterController characterController;
    //used to change the player between different styles of movement when switching tools
    private MovementMode currentMovementMode; 
    #endregion

    #region Jump Variables
    
    [SerializeField] private float jumpHeight;
    private readonly float gravity = Physics.gravity.y;
    private Vector3 velocity; // Velocity is only used for falling, and the x and z values never change.
    private bool wasGrounded;
    private bool fallTriggered;
    private bool disableGravity;

    #endregion
    
    
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        SwitchMovementMode(MovementModeType.ThirdPerson);
    }
    
    private void Start()
    {
        CameraManager.Instance.OnCameraChange += HandleOnCameraChange;
        CleanupTool.OnMountToggled += HandleCleanupToolMountToggle;
        velocity = characterController.velocity;
        previousRotation = transform.rotation;
    }
    
    private void OnDestroy()
    {
        CameraManager.Instance.OnCameraChange -= HandleOnCameraChange;
        CleanupTool.OnMountToggled -= HandleCleanupToolMountToggle;
    }

    private void Update()
    {
        // calls movement functions every frame
        
        Move();

        // skips the fall and jump if gravity is turned off. Used for the cleanup tool when mounting the broom 
        if (disableGravity) { return; }

        Fall();
        Jump();
    }
    
    // listens for camera changes to switch players between different movement modes.
    // This is not a great way to detect when to switch movement modes, but I was in a rush and went with the quick and dirty solution.
    private void HandleOnCameraChange(CameraType cameraType)
    {
        switch (cameraType)
        {
            case CameraType.PlayerCamera:
                SwitchMovementMode(MovementModeType.ThirdPerson);
                break;
            case CameraType.BuildCamera:
                SwitchMovementMode(MovementModeType.ConstructionTool);
                break;
            default:
                SwitchMovementMode(MovementModeType.ThirdPerson);
                Debug.LogWarning("The passed in camera type does not exist. Defaulting to ThirdPerson movement mode.");
                break;
        }
    }
    
    // When mounting, the cleanup tool disables gravity to create the floating broom effect. This should be changed to a disable gravity function and called by the cleanup tool, so we are not mixing responsibilities
    private void HandleCleanupToolMountToggle(bool mounted)
    {
        disableGravity = mounted;

        if (mounted)
        {
            velocity.y = 0;
            wasGrounded = characterController.isGrounded;
        }
        else
        {
            // force a fall state when dismounting
            velocity.y = -0.2f;
            wasGrounded = false;

            if (!characterController.isGrounded)
            {
                OnPlayerFall?.Invoke();
            }
        }

        fallTriggered = false;
    }
    
    #region Movement

    // switches the player between different styles of movement
    public void SwitchMovementMode(MovementModeType mode)
    {
        currentMovementMode = mode switch
        {
            MovementModeType.ThirdPerson => new ThirdPersonMovementMode(),
            MovementModeType.ConstructionTool => new ConstructionToolMovementMode(),
            _ => currentMovementMode,
        };
    }
    
    private void Move()
    {
        Vector2 input = inputReader.InputVector.normalized;
        MovementData data = GetMovementData(input); // Movement modes override different properties in the move function like the moveDirection and the velocity to create different movement styles

        Vector3 moveDir = data.MoveDirection;
        
        // only rotate player if pressing button
        const float rotationInputThreshold = 0.1f;
        if (moveDir.sqrMagnitude > rotationInputThreshold)
        {
            RotatePlayer(moveDir);
        }
        
        // speed slowly ramps up to create smoother transition
        CalculateSpeed(moveDir);
        
        // the final movement vector to use after adding velocity from jumping to the movement
        Vector3 finalMove = (moveDir * currentSpeed) + (data.Velocity.y * Vector3.up);

        // only move if the vector is not zero. Fixes issues when mounted on the broom
        if (finalMove != Vector3.zero)
        {
            characterController.Move(finalMove *  Time.deltaTime);
        }
        

        OnPlayerMove?.Invoke(currentSpeed);
    }

    // packs data for the movement Mode into a struct to make it easy to pass around. Future proofing if movement modes start needing a lot of references 
    private MovementData GetMovementData(Vector2 input)
    {
        // We send the movement data to the movement mode.
        // Then the movement mode sends it back with modifications depending on the current movement mode.
        var data = new MovementData
        {
            Input = input,
            Velocity = this.velocity,
        };
        
        return currentMovementMode.Move(data);
    }
    
    // controls the player rotation transitions
    private void RotatePlayer(Vector3 movement)
    {
        // the new rotation we want to rotate to
        Quaternion newRotation = Quaternion.LookRotation(movement, Vector3.up);

        // make sure we are not wasting resources if the rotation is the same
        if (newRotation == previousRotation || rotationCoroutine != null) { return; }
        
        // calculate the angle difference between our current rotation and our new one 
        float angle = Quaternion.Angle(newRotation, previousRotation);
        
        // makes the transition longer for larger angle differences. Through testing larger angle differences felt too fast, but if I increased the transition, then the smaller angles felt off.
        // To fix this, we calculate the transition time based on how large the angle is.
        const float shortTransition = 0.1f;
        const float longTransition = 0.2f;
        
        float duration = Mathf.Lerp(shortTransition, longTransition, angle / 180f);
        rotationCoroutine = StartCoroutine(SmoothRotation(newRotation, duration)); // starts a coroutine that rotates the player overtime
    }

    private void UpdateFacingDirection()
    {
        Vector3 forward = transform.forward;
        forward.y = 0;
        forward.Normalize();
        
        float angle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        //Keeps angle positive 
        if (angle < 0f)
        {
            angle += 360f;
        }
        
        // splits the player direction into 8 segments each equaling 45 degrees.
        // By getting the remainder of the players (current angle / 45) / 8 we get the index of which direction they are facing. We then convert the index to the direction enum.
        //This methode is more accurate than relying on the dot product of the players forward vector 
        int sector = Mathf.RoundToInt(angle / 45) % 8;
        CurrentFacingDirection = (Direction)sector;
    }

    private void CalculateSpeed(Vector3 movement)
    {
        // decides what speed to move towards depending on the animator state
        
        const float transitionSpeed = 0.2f;
        // ? = if else
        float desiredSpeed = inputReader.InputVector != Vector2.zero ? walkSpeed : idleSpeed;

        if (inputReader.SprintPressed & movement != Vector3.zero)
        {
            desiredSpeed = runSpeed;
        }

        if (speedCoroutine == null & !Mathf.Approximately(currentSpeed, desiredSpeed))
        {
            // slowly moves the speed to the desired speed overtime to create a smoother transition.
            speedCoroutine = StartCoroutine(LerpSpeed(desiredSpeed, transitionSpeed));
        }
    }

    // increments speed over multiple frames to create a smoother transition
    private IEnumerator LerpSpeed(float targetSpeed, float duration)
    {
        float elapsedTime = 0;
        // keeps looping untill we reach the transition duration
        while (elapsedTime <= duration)
        {
            elapsedTime += Time.deltaTime; // increases the timer
            float interpolationValue = elapsedTime / duration; // calculates what percentage of the full speed to apply based on how much time has passed.
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, interpolationValue); // moves the current speed towards the full speed based on the interpolation value
            yield return null; // pauses execution for a frame to give the main thread time to run
        }
        
        // with lerp sometimes it does not fully reach the end value. if that happens, we just snap to the end
        currentSpeed = targetSpeed;
        speedCoroutine = null; // we store the coroutine so only one runs at a time. At the end we set it to null to allow a new instance
    }

    // rotates the player over multiple frames
    // works the same as the speed coroutine
    private IEnumerator SmoothRotation(Quaternion targetRotation, float duration)
    {
        float elapsedTime = 0;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float interpolationValue = elapsedTime / duration;
            transform.rotation = Quaternion.Slerp(previousRotation, targetRotation, interpolationValue); // works like lerp but interpolates spherically, which is better for rotation 
            UpdateFacingDirection();
            yield return null;
        }
        
        // resets coroutine
        transform.rotation = targetRotation;
        previousRotation = targetRotation;
        UpdateFacingDirection();
        rotationCoroutine = null;
    }
    
    private void Jump()
    {
        if (!inputReader.JumpWasPerformed || !characterController.isGrounded) { return; }

        // calculates the required velocity so that the player reaches the jump height at the peak of the jump
        velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        OnPlayerJump?.Invoke();
    }
    
    private void Fall()
    {
        const float safetyFallThreshold = -0.5f;
        switch (characterController.isGrounded)
        {
            // first bool checks characterController.isGrounded anything after the "when" keyword is an additional bool check.
            // you can think of each switch case as being an && check. 
            case true when velocity.y < 0 && !wasGrounded:
                velocity.y = 0;
                OnPlayerLand?.Invoke();
                break;
            case false when wasGrounded:
                OnPlayerFall?.Invoke();
                break;
            // safety check for rare case when walking off a ledge and wasGrounded is not set correctly 
            case false when !fallTriggered && velocity.y < safetyFallThreshold:
                fallTriggered = true;
                OnPlayerFall?.Invoke();
                break;
        }
        
        wasGrounded = characterController.isGrounded;
        velocity.y += gravity * Time.deltaTime;
    }

    #endregion
}
