using System;
using UnityEngine;

// controls the day night cycle
public class DayNightCycle : MonoBehaviour
{
    [Header("Lighting")]
    // the main scene directional light
    [SerializeField] private Light sunLight;
    // graphs the intensity throughout the day, set in the inspector.
    // x-axis = current time out of 24 hours
    // y-axis = intensity value. Max intensity should be 1
    [SerializeField] private AnimationCurve intensityCurve;
    [SerializeField] private float minDarknessLevel = 0.2f;
    [Header("Color")]
    [SerializeField] private Color dayColor;
    [SerializeField] private Color nightColor;
    // graphs the color of the directional light throughout the day, set in the inspector.
    // x-axis = current time out of 24 hours.
    // y-axis = what percentage we are at from the day color to the night color.
    // 1 would be full night color and 0 would be full-day color
    [SerializeField] private AnimationCurve colorCurve;
    
    private bool hasInitialized;
    private float previousDayPercentage; // the previous percentage of the day we were trying to reach. Ideally should be the current percentage 
    private float currentDayPercentage; // what percentage of the day we are currently trying to reach

    private void Start()
    {
        TimeSystem.Instance.OnTick += HandleOnTick;
    }

    private void OnDestroy()
    {
        TimeSystem.Instance.OnTick -= HandleOnTick;
    }

    private void Update()
    {
        // The day/night cycle looks really choppy if we completely tie it to the tick rate, and we have a low tick rate.
        // to fix this, we calculate an interpolated percentage every frame up until the current percentage that is tied to the tick rate.
        // When the percentage changes from the tick rate, we then lerp from the old percentage to the new one based on tick progress. 
        if (!hasInitialized) { return; }
        
        float tickProgress = TimeSystem.Instance.TickProgress;
        
        float previousPercentage = previousDayPercentage;
        float currentPercentage = currentDayPercentage;

        // small fix for when we wrap from PM -> AM
        if (currentPercentage < previousPercentage)
        {
            currentPercentage += 1f;
        }
        
        // % 1 wraps the value around back to 0 if it is greater than 1
        float interpolatedPercentage = Mathf.Lerp(previousPercentage, 
            currentPercentage, tickProgress) % 1f;
        
        CalculateSunRotation(interpolatedPercentage);
        CalculateLightIntensity(interpolatedPercentage);
        
        // moves the sun color from the day color to the night color based on how much of the day has progressed.
        // The interpolation of the colors is derived from the color curve set in the inspector. if you need to change how quickly the colors change, then adjust the curve in the editor.
        // see the comment at the top of the script for information on what each axis of the curve represents.
        sunLight.color = Color.Lerp(
            dayColor,
            nightColor,
            colorCurve.Evaluate(interpolatedPercentage * 24f)
        );
    }

    // called by the Time systems OnTick Event
    // Updates the current-day percentage whenever a tick occurs or initializes the percentages if it is the first run 
    private void HandleOnTick(GameTime gameTime)
    {
        float newPercentage = CalculateDayPercentage(gameTime);
        
        if (!hasInitialized)
        {
           previousDayPercentage = newPercentage;
           currentDayPercentage = newPercentage;
           hasInitialized = true;
           return;
        }
        
        previousDayPercentage = currentDayPercentage;
        currentDayPercentage = newPercentage;
    }

    // calculates what percentage of the day has passed
    private float CalculateDayPercentage(GameTime gameTime)
    {
        float timeOfDay = gameTime.Hours24 + (gameTime.Minutes / 60f);
        return timeOfDay / 24f;
    }
    
    // calculates the current rotation needed for the sun based on the day percentage
    private void CalculateSunRotation(float dayPercentage)
    {
        // Need to subtract 90 degrees to get a more realistic sun angle
        const float offset = 90f;
        float angle = (dayPercentage * 360f) - offset;
        
        // divide the angle by half on the y to create an arc. This is not strictly needed, but it makes the sun rotate on a curve which looks more realistic. 
        sunLight.transform.rotation = Quaternion.Euler(angle, angle / 2, 0f);
    }
    
    // calculates the current light intensity based on the day percentage.
    // if you just change the light color and not the intensity, then some objects like the player will have bright highlights at night which doesn't look right. 
    private void CalculateLightIntensity(float dayPercentage)
    {
        // The Intensity is graphed out at different points in the day using the intensity curve in the inspector.
        // if you feel like the light transition throughout the day doesn't look right, then you can adjust the curve in the inspector.
        float intensity = intensityCurve.Evaluate(dayPercentage * 24);
        
        sunLight.intensity = intensity;
        sunLight.bounceIntensity = intensity;

        // Everything below this comment is for changing the URP settings to make it darker at nighttime.
        // if you think it is too dark, then you can remove the code below or play around with the min darkness level variable 
        
        float ambientIntensity = Mathf.Clamp(intensity, minDarknessLevel, 1);
        
        // because of URP we need to set the ambient and reflection intensity to make the scene darker at night
        RenderSettings.ambientIntensity = ambientIntensity;
        RenderSettings.reflectionIntensity = ambientIntensity;
    }
}
