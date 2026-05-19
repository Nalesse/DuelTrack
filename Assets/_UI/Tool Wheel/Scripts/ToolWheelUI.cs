using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// class for controlling the tool-wheel UI
public class ToolWheelUI : MonoBehaviour
{
    [Header("References")]
    // SO that reads the input for UI events
    [SerializeField] private UIInputReaderSO inputReader;
    // game object parent for turning the wheel off and on
    [SerializeField] private GameObject wheelContainer;
    // list of all the wheel segments and their associated data
    [SerializeField] private SegmentData[] segmentArray;
    
    [Header("Settings")]
    // set in inspector. Segment colors for when a segment is selected and not selected
    [SerializeField] private Color normalColor;
    [SerializeField] private Color selectedColor;
    
    [Header("Events")]
    // event channels were an experiment I tried out but did not like. Replace with static events 
    [SerializeField] private BoolEventChannel toggleToolWheelEventChannel;
    [SerializeField] private ToolTypeEventChannel switchToolEventChannel;
    
    private bool toolWheelEnabled;
    private int selectedSegmentIndex;
    private float segmentAngle;

    private void Awake()
    {
        inputReader.OnToggleToolWheelPerformed += ToggleToolWheel;
        inputReader.OnToolSelectedPerformed += SwitchTool;
        // gets the angle of each segment by dividing 360 by the number of segments
        // Example if we had 8 segments, then 360 / 8 = 45. Which means each segment is 45 deg.
        // The number of segments won't change, so we could just hard code it to 45,
        // but this makes it so if we do change the number of segments for some reason, the code won't break.
        segmentAngle = 360f / segmentArray.Length;
    }

    private void Start()
    {
        // sets each segment color to the starting color
        foreach (SegmentData segment in segmentArray)
        {
            segment.SetColor(normalColor);
        }
    }

    private void Update()
    {
        if (!toolWheelEnabled) { return; }
        CalculateSelectedSegment();
    }
    
    private void ToggleToolWheel()
    {
        // each time the function is called flips the tool wheel between off and on
        
        toolWheelEnabled = !toolWheelEnabled;
        wheelContainer.SetActive(toolWheelEnabled);
        // camera input starts enabled so we need to flip the enable/disable logic
        toggleToolWheelEventChannel.Raise(!toolWheelEnabled);

        if (toolWheelEnabled)
        {
            // when the tool wheel is enabled, we disable all input except for the UI
            // to avoid any leftover controls from the tools from interfering.
            // it also disables the player movement
            // we also enable the mouse cursor so the player can click the segments
            inputReader.DisableAllButUI();
            UIInputReaderSO.EnableCursor();
        }
        else
        {
            // when the tool wheel is disabled, we turn the movement back on and disable the mouse
            // because it is distracting when in third-person movement 
            inputReader.ReEnableMovement();
            UIInputReaderSO.DisableCursor();
        }
    }
    
    // when selecting a tool, toggling the wheel created issues instead
    // we need to just close it regardless of what state it is in.
    private void CloseToolWheel()
    {
        toolWheelEnabled = false;
        wheelContainer.SetActive(false);
        toggleToolWheelEventChannel.Raise(true);
        inputReader.ReEnableMovement();
    }
    
    // runs every frame and calculates the current segment by getting the angle of the mouse relative to the wheel.
    // the math might be hard to understand at first,
    // but it is just subtracting the mouse position from the center of the wheel and getting that angle
    // then converting that into an index
    private void CalculateSelectedSegment()
    {
        Vector2 centerPosition = wheelContainer.transform.position;
        // get distance of mouse from center of the wheel
        Vector2 distance = inputReader.PointerPosition - centerPosition;
        // calculate the angle of the mouse relative to the wheel in deg
        float angle = Mathf.Atan2(distance.x, distance.y) * Mathf.Rad2Deg;
        
        // make sure the angle is out of 360 deg
        angle = (angle + 360f) % 360f;
        
        // get the current segment index by dividing the current angle by the angle of each segment
        // example: if the mouse is at 90 deg relative to the wheel and each segment is 45 deg,
        // then 90 / 45 = 2 which means the mouse is over the third segment(arrays start at 0)
        // floor rounds the number down to the nearest whole number
        int currentSegmentIndex = Mathf.FloorToInt(angle / segmentAngle);

        // checks when the current segment changes so it can set the previous segment back to the normal color
        // and the current segment to the selected color
        if (selectedSegmentIndex != currentSegmentIndex)
        {
            segmentArray[selectedSegmentIndex].SetColor(normalColor);
            segmentArray[currentSegmentIndex].SetColor(selectedColor);
            
            selectedSegmentIndex = currentSegmentIndex;
        }
    }
    
    // called when selecting a tool. Raises an event to notify other classes that the current tool has changed
    // passes along the tool type so they know what the new tool is
    private void SwitchTool()
    {
        if (!toolWheelEnabled) { return; }
        
        UIInputReaderSO.DisableCursor();
        // this should be replaced with a static event instead of an event channel
        switchToolEventChannel.Raise(segmentArray[selectedSegmentIndex].ToolType);
        CloseToolWheel();
    }
    
}