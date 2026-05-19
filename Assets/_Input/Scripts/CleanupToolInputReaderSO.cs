using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Every Unique system that requires input has its own input reader class.
// This one is for the cleanup tool.
// Each input reader is a scriptable object that exists as an asset in the project.
// This makes it easy for multiple systems to access the same input reader because you can just drag the asset in
// It is very important that every input reader uses the exact same input source scriptable object so that you don't duplicate the input which can create issues
// like inputs not being disabled or remapping not working if that is ever added.

// The input readers are designed to encapsulate the input, so try to only expose what you need to the other classes.
// Every input reader is almost identical, so if you need to make a new one, just copy and paste one of the input readers and change what you need to.
// To create a SO asset in the project, go to the create menu in the editor, and they should be at the path listed in menuName below.
// When creating new SO classes, make sure you set the beginning of the path to be the same so that it stays organized
[CreateAssetMenu(fileName =  "CleanupToolInputReaderSO", menuName = "Scriptable Objects/Input/CleanupToolInputReaderSO")]
public class CleanupToolInputReaderSO : ScriptableObject
{
    [SerializeField] private InputSourceSO inputSource;

    public event Action OnToggleMount;

    private void OnEnable()
    {
        if (inputSource == null) { return; }
        inputSource.PlayerInput.CleanupTool.ToggleMount.performed += HandleToggleMount;
    }

    private void HandleToggleMount(InputAction.CallbackContext obj)
    {
        OnToggleMount?.Invoke();
    }

    private void OnDisable()
    {
        if (inputSource == null) { return; }
        inputSource.PlayerInput.CleanupTool.ToggleMount.performed -= HandleToggleMount;
    }
    
    // Enables and disables the action maps
    public void EnableInput()
    {
        inputSource.PlayerInput.CleanupTool.Enable();
    }

    public void DisableInput()
    {
        inputSource.PlayerInput.CleanupTool.Disable();
    }
}
