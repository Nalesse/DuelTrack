using System;
using UnityEngine;
using UnityEngine.Serialization;

// base class for all tools. Has code that all tools share.
public abstract class Tool : MonoBehaviour
{
    public ToolType toolType;
    protected PlayerController playerController;
    protected PlayerVisual playerVisual;

    // passes necessary references to each tool without having to assign them individually. Called by the tool manager class 
    public void Initialize(PlayerController playerController, PlayerVisual playerVisual)
    {
        this.playerController = playerController;
        this.playerVisual = playerVisual;
    }

    // making a function abstract makes it work like an interface where each subclass needs to define this methode.
    // this lets us call the function on the base class, and then depending on what subclass is assigned, it will run different code.
    // why this is useful is we don't need to call a separate methode for each tool we can just do tool.enter and each tool will run its own enter function. 
    public abstract void Enter();
    public abstract void Exit();
    
    // we create our own update so that we can control the flow of it and stop it if a tool is not in use 
    public abstract void ToolUpdate();
}
