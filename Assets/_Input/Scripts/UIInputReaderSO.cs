using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Every Unique system that requires input has its own input reader class.
// This one is for the UI.
// Each input reader is a scriptable object that exists as an asset in the project.
// This makes it easy for multiple systems to access the same input reader because you can just drag the asset in
// It is very important that every input reader uses the exact same input source scriptable object so that you don't duplicate the input which can create issues
// like inputs not being disabled or remapping not working if that is ever added.

// The input readers are designed to encapsulate the input, so try to only expose what you need to the other classes.
// Every input reader is almost identical, so if you need to make a new one, just copy and paste one of the input readers and change what you need to.
// To create a SO asset in the project, go to the create menu in the editor, and they should be at the path listed in menuName below.
// When creating new SO classes, make sure you set the beginning of the path to be the same so that it stays organized
[CreateAssetMenu(fileName = "UIInputReaderSO", menuName = "Scriptable Objects/Input/UIInputReaderSO")]
public class UIInputReaderSO : ScriptableObject
{
    [SerializeField] private InputSourceSO inputSource;
    
    public event Action OnToggleToolWheelPerformed;
    public event Action OnToolSelectedPerformed;
    
    public Vector2 PointerPosition => inputSource.PlayerInput.UI.Pointer.ReadValue<Vector2>();


    private void OnEnable()
    {
        if (inputSource == null) { return; }
        
        inputSource.PlayerInput.UI.Enable();
        inputSource.PlayerInput.UI.ToggleToolWheel.performed += OnToggleToolWheel;
        inputSource.PlayerInput.UI.SelectTool.performed += OnToolSelected;
        DisableCursor();
    }
    
    private void OnDisable()
    {
        if (inputSource == null) { return; }
        
        inputSource.PlayerInput.UI.Disable();
    }

    // Disables all action maps except the UI.
    // Mainly used by the tool wheel to disable player movement and all tools while the tool wheel is active without having to reference each input reader.
    public void DisableAllButUI()
    {
        inputSource.PlayerInput.Disable();
        inputSource.PlayerInput.UI.Enable();
    }

    public void ReEnableMovement()
    {
        inputSource.PlayerInput.Movement.Enable();
    }
    
    // The cursor functions are static which lets any class to call them through the class name by doing UIInputReaderSO.EnableCursor(); without having a direct reference.
    // The reason for this is that other systems may need to work with the cursor but don't need access to the entire UI input.
    public static void EnableCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    
    public static void DisableCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public static bool IsCursorOverUI()
    {
        return EventSystem.current.IsPointerOverGameObject();
    }

    private void OnToolSelected(InputAction.CallbackContext obj)
    {
        OnToolSelectedPerformed?.Invoke();
    }

    private void OnToggleToolWheel(InputAction.CallbackContext ctx)
    {
        OnToggleToolWheelPerformed?.Invoke();
    }
}
