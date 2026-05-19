using System;
using UnityEngine;

public class CleanupTool : Tool
{
    [SerializeField] private CleanupToolInputReaderSO inputReader; // handles reading input for the cleanup tool
    [SerializeField] private GameObject broomPrefab;
    [SerializeField] private Vector3 broomOffset; // sets how far off the ground to spawn the broom
    
    // event to notify other classes when the broom has been mounted/dismounted.
    // Static makes it global. This is separate from the input event
    public static event Action<bool> OnMountToggled; 
    
    private bool mounted;
    private GameObject broomInstance; // tracks the spawned broom instance so that we can destroy it when dismounting 

    private void Awake()
    {
        inputReader.OnToggleMount += HandleToggleMount;
    }

    public override void Enter()
    {
        inputReader.EnableInput(); // enables the action map for the cleanup tool
    }

    public override void Exit()
    {
        // disables the action map for the cleanup tool and force dismounts the player when exiting the tool if they are mounted
        inputReader.DisableInput();
        if (mounted)
        {
            HandleToggleMount();
        }
    }

    // the cleanup tool does not have any work that needs to be done in update, but we still need to include it in the script because It's marked as abstract in the base class.
    // if we have more tools that don't need an update, then it might be a good idea to move the update function to its own interface and only add it to the tools that need it
    public override void ToolUpdate()
    {
        
    }
    
    // Handles mounting and dismounting the broom. Currently mounting and dismounting works by instantiating and destroying the broom,
    // but once we get to the polish phase of the cleanup tool, it might be a good idea to make it enable/disable instead to improve performance. 
    private void HandleToggleMount()
    {
        mounted = !mounted;
        
        if (mounted)
        {
            // handles mounting the broom
            
            broomInstance = Instantiate(broomPrefab, playerController.transform.position, playerController.transform.rotation);
            
            Vector3 broomPosition = broomInstance.transform.position + broomOffset; // adds an offset to make it spawn off the ground. Set in inspector
            broomInstance.transform.position = broomPosition;
            
            playerController.transform.position = broomInstance.transform.position;
            broomInstance.transform.SetParent(playerController.transform, true); // parents the broom to the player so it moves with the player. True makes it retain its position when parenting
        }
        else if (broomInstance != null)
        {
            //dismounts the broom
            
            broomInstance.transform.SetParent(null);
            Destroy(broomInstance);
        }
        
        OnMountToggled?.Invoke(mounted);
    }
}
