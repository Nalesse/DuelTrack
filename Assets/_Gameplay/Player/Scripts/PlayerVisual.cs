using System;
using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerController))]
// listener for player events. Handles all the animations and other visual changes for the player 
public class PlayerVisual : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController playerController;
    
    // stores all the animation IDs as hashes to avoid issues from spelling mistakes by having the string in one place.
    private static readonly int SpeedID = Animator.StringToHash("Speed");
    private static readonly int MotionSpeedID = Animator.StringToHash("MotionSpeed");
    private static readonly int JumpID = Animator.StringToHash("Jump");
    private static readonly int GroundedID = Animator.StringToHash("Grounded");
    private static readonly int FreeFallID = Animator.StringToHash("FreeFall");
    private static readonly int OnCleanupToolEnteredID = Animator.StringToHash("OnCleanupToolEntered");
    private static readonly int CleanupToolExitedID = Animator.StringToHash("OnCleanupToolExited");
    
    private float lastBlendSpeed;

    private void Awake()
    {
        // subscribes to the player events
        playerController.OnPlayerMove += SetMovementBlend;
        playerController.OnPlayerLand += PlayLandAnimation;
        playerController.OnPlayerJump += PlayJumpAnimation;
        playerController.OnPlayerFall += PlayFreeFallAnimation;
        
        CleanupTool.OnMountToggled += HandleToggleMount;
    }

    private void OnDestroy()
    {
        playerController.OnPlayerMove -= SetMovementBlend;
        playerController.OnPlayerLand -= PlayLandAnimation;
        playerController.OnPlayerJump -= PlayJumpAnimation;
        playerController.OnPlayerFall -= PlayFreeFallAnimation;
        
        CleanupTool.OnMountToggled -= HandleToggleMount;
    }

    private void Start()
    {
        animator.SetFloat(MotionSpeedID, 1);
    }

    // sets the walk, run, idle blend based on the player speed 
    private void SetMovementBlend(float speed)
    {
        if (!Mathf.Approximately(speed, lastBlendSpeed))
        {
            lastBlendSpeed = speed;
            animator.SetFloat(SpeedID, speed);
        }
    }

    private void PlayJumpAnimation()
    {
        animator.SetBool(GroundedID, false);
        animator.SetBool(JumpID, true);
    }

    private void PlayLandAnimation()
    {
        animator.SetBool(JumpID, false);
        animator.SetBool(FreeFallID, false);
        animator.SetBool(GroundedID, true);
    }

    private void PlayFreeFallAnimation()
    {
        animator.SetBool(GroundedID, false);
        animator.SetBool(FreeFallID, true);
    }
    
    // Clean up tool

    // placeholder for when we have animations for the cleanup tool. Right now it just sets the player to the idle so it doesn't play the movement animations
    private void HandleToggleMount(bool toggle)
    {
        animator.SetTrigger(toggle ? OnCleanupToolEnteredID : CleanupToolExitedID);
    }
}
