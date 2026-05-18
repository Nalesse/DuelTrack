using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// to clean up the script, be moved to its own file
public enum ToolType
{
    None,
    Construction,
    Cleanup,
}

// Manages all the employee tools and switching between them
public class ToolManager : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerVisual playerVisual;
    [SerializeField] private ToolTypeEventChannel switchToolEventChannel;
    // inspector-only array used to assign the tools and later gets converted into a dictionary.
    // unity does not support dictionaries in the inspector, so we need to assign it as a normal array and then convert it
    [SerializeField] private Tool[] toolArray; 
    
    // events for notifying other classes when a specific tool has been entered or exited.
    // Useful if another class needs to do setup or clean up when a specific tool is enabled/disabled.
    public static event Action<ToolType> OnToolEntered;
    public static event Action<ToolType> OnToolExited;
    
    private Dictionary<ToolType, Tool> toolLookup; // Dictionary for mapping the tool enum to the actual class ref
    private Tool currentTool; // keeps track of the currently active tool
    
    private void Awake()
    {
        // Syntax might be confusing, but all that is happening here is we are converting the tool array set in the inspector into a dictionary.
        // We are doing that by using a lambda expression to loop through each element and assigning it to the inline tool variable.
        // We then set the current elements tool type as the key and the class ref as the value for the current element in the dictionary.
        // the same thing can be achieved using for loops, but ths is just a cleaner way to write it.
        toolLookup = toolArray.ToDictionary(tool => tool.toolType, tool => tool);
        
        // all event channels should be removed from the project and replaced with static events.
        // This was just an experiment I tried out but ended up not liking it and decided static events were the better option.
        // I started moving all the event channels to static events, but there are still some left over in the project. 
        switchToolEventChannel.AddListener(SwitchTool);

        // passes references to the player controller and the player visual to each tool so that each tool can access properties on the player without defining their own refs 
        foreach (Tool tool in toolArray)
        {
            tool.Initialize(playerController, playerVisual);
        }
    }

    private void OnDestroy()
    {
        switchToolEventChannel.RemoveListener(SwitchTool);
    }

    // runs update on the currently active tool. I created my own update for the tools so that I would have control over when the function gets called 
    private void Update()
    {
        if (currentTool)
        {
            currentTool.ToolUpdate();
        }
    }
    
    // listens to the switch tool event from the tool wheel and switches the current tool to the passed in tool type. Also exits the current tool
    private void SwitchTool(ToolType toolType)
    {
        if (currentTool != null)
        {
            // exits current tool if it is not null
            OnToolExited?.Invoke(currentTool.toolType);
            currentTool.Exit();
            currentTool.gameObject.SetActive(false);
            currentTool = null;
        }

        if (toolType == ToolType.None) { return; }
        
        // enters and assigns the new tool
        
        currentTool = toolLookup[toolType]; // uses the tool type enum to grab the class reference from the dictionary
        currentTool.gameObject.SetActive(true);
        OnToolEntered?.Invoke(currentTool.toolType);
        currentTool.Enter();
    }
}