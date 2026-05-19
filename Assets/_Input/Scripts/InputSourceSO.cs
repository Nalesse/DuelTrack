using System;
using UnityEngine;

[CreateAssetMenu(fileName = "InputSourceSO", menuName = "Scriptable Objects/Input/InputSourceSO")]
// The input source is referenced by the input readers.
// By default, the input readers get loaded before the input source, which creates an error because player input will be null.
//To fix this, we manually set the execution order to a lower value so the input source is loaded first.

// This class is what actually communicates with the input system. Because of that it is important that there is only one input source SO in the project that all input readers share
// so that you don't duplicate the input which will create serious issues.
[DefaultExecutionOrder(-1)]
public class InputSourceSO : ScriptableObject
{
    // Auto-generated class created by the input actions asset. Do Not Edit Manually. if you need to make changes to the input actions,
    // then do it through the input actions asset in the project and the class will update automatically.
    // When naming actions, avoid using the word "Action" that seems to create a conflict with how the auto-generated class names things
    public PlayerActions PlayerInput { get; private set; }
    
    private void OnEnable()
    {
        // creates a new instance of the player actions class and enables the input.
        PlayerInput = new PlayerActions();
        PlayerInput.Enable();
    }

    private void OnDisable()
    {
        PlayerInput.Disable();
    }
}
