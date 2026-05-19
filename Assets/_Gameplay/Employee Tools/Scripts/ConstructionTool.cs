using System;
using UnityEngine;

// Most of the code for the construction tool is in the grid system. This class just acts as an interface between the tool system and the grid system and handles the inputs/ player interaction.
public class ConstructionTool : Tool
{
    [Header("References")]
    [SerializeField] private ConstructionToolInputReaderSO inputReader; // reads the inputs for the construction tool
    [SerializeField] private Transform heldItemParent; // where to spawn preview object above head 
    
    private GameObject heldItem; // tracks the current preview object above player head
    private bool isCursorOverUI; // tracks if the mouse is currently over UI so that we don't accidentally place objects on the grid when interacting with the catalogue
    
    // there is a small issue where if you click outside the game window and then back in, it bypasses the check for if the mouse is over the UI.
    // This fixes it by ignoring the next click when the window loses focus.
    private bool ignoreNextClick;  

    private void Awake()
    {
        // subscribe to construction tool events form input reader
        inputReader.OnPlaceObjectPerformed += PlaceObject;
        inputReader.OnRemoveObjectPerformed += RemoveObject;

        // subscribe to when the current grid object changes
        GridSystem.Instance.OnCurrentObjectChanged += HandleCurrentObjectChanged;
    }

    private void OnDestroy()
    {
        // it's best practice to always unsubscribe from an event when you are done with it to avoid memory leaks
        inputReader.OnPlaceObjectPerformed -= PlaceObject;
        inputReader.OnRemoveObjectPerformed -= RemoveObject;
        
        GridSystem.Instance.OnCurrentObjectChanged -= HandleCurrentObjectChanged;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // fixes issue where if you click outside the window and then back in
        // you will place an object even if you clicked the UI
        ignoreNextClick = hasFocus;
    }
    

    public override void Enter()
    {
        // Handles setup for turning on the construction tool
        inputReader.EnableInput(); // enables the action map for the construction tool
        CameraManager.Instance.SwitchCamera(CameraType.BuildCamera);
        GridSystem.Instance.EnableGrid(true);
        UIInputReaderSO.EnableCursor();
    }
    
    public override void Exit()
    {
        // shuts down the construction tool
        inputReader.DisableInput(); // disables the construction tools action map
        CameraManager.Instance.SwitchCamera(CameraType.PlayerCamera);
        GridSystem.Instance.EnableGrid(false);
    }

    public override void ToolUpdate()
    {
        // tells the grid system every frame where the player is and what direction they are facing, so it knows where the player is on the grid
        GridSystem.Instance.UpdateGrid(transform.position, 
            playerController.CurrentFacingDirection);
        // Unity does not like it when you call this from input action callbacks so we are doing it in
        // update instead and cashing the value.
        isCursorOverUI = UIInputReaderSO.IsCursorOverUI();
    }
    
    // tells the grid system to place the current object on the grid. called from input event
    private void PlaceObject()
    {
        if (ignoreNextClick)
        {
            ignoreNextClick = false;
            return;
        }
        
        if (isCursorOverUI) { return; }
        
        GridSystem.Instance.PlaceObject();
    }
    
    // tells the grid system to remove the object from the grid that is in front of the player
    private void RemoveObject()
    {
        if (ignoreNextClick)
        {
            ignoreNextClick = false;
            return;
        }
        
        if (isCursorOverUI) { return; }
        
        ignoreNextClick = false;
        GridSystem.Instance.RemoveObject();
    }
    
    // listens for when the grid systems currently selected object changes and changes the preview object above the players head 
    private void HandleCurrentObjectChanged(GameObject gameObject)
    {
        // Destroy the previous preview object if there is one
        if (heldItem != null)
        {
            Destroy(heldItem);
        }
        
        // if the grid system changed to nothing, then skip execution of the rest of the function
        if (gameObject == null) { return; }
        
        // spawn a copy of the current grid object above the player head and parent it to the held item transform. Also scales the object down so that it is a smaller version of the prefab 
        
        heldItem = Instantiate(
            gameObject,
            heldItemParent.transform.position, 
            playerController.transform.rotation, 
            heldItemParent);
        
        heldItem.transform.localScale *= 0.3f;
    }
}
