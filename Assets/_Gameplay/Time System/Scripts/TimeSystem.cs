using System;
using UnityEngine;

// System for creating an in game time that moves faster than real time. Useful for day/night cycle and syncing systems to a common update tick.
public class TimeSystem : MonoBehaviour
{
    // how many seconds of real time(scaled) to wait until doing a tick 
     [SerializeField, Tooltip("How long one tick is")] private float tickTime = 1;
     
     public static TimeSystem Instance { get; private set; } // singleton pattern useful because multiple classes will need to reference the time system
     
     // Notifies other classes when a tick has been performed. Passes along a data structure that contains the current game time to make it easy to work with
     public event Action<GameTime> OnTick;
     public event Action OnNewDay;
     
     // The below properties are an alternative to accessing the current time without listening to the OnTickEvent. Useful if you need the current time but don't need to do work every tick
     
     // It is important that these properties stay read-only.
     // if they are set directly, then it con break the time calculation. Use the public methods instead. 
     
     // The DayName property ensures the day name and the index are always in sync.
     // This value cannot be set directly,
     // instead change the current-day index, and the day name will update automatically.
     public string DayName => dayNames[currentDayIndex];
     public float TickProgress => elapsedTime / tickTime;
     public int Days { get; private set; } = 1;
     public int Hours { get; private set; } = 6;
     public int Hours24 => GetHours24();
     public int Minutes  { get; private set; }
     public bool IsAm { get; private set; } = true;
    [field: SerializeField] public bool IsPaused { get; private set; }
     
     private float elapsedTime;
     private int currentDayIndex;
     
     // Tracks the current day of the week. This feature can be removed if it is unnecessary, I added it mostly for immersion.
     private readonly string[] dayNames =
     {
         "Monday",
         "Tuesday",
         "Wednesday",
         "Thursday",
         "Friday",
         "Saturday",
         "Sunday",
     };
     
     private void Awake()
     {
         // singleton setup
         if (Instance != null && Instance != this) 
         { 
             Destroy(this); 
         } 
         else 
         { 
             Instance = this; 
         } 
     }
     
    private void Update()
    {
        UpdateTimer();
    }
    
    // timer that tracks how long to wait before doing a tick. The timer is not the tick itself.
    private void UpdateTimer()
    {
        if (IsPaused) { return; }
        
        elapsedTime += Time.deltaTime;
        
        if (elapsedTime >= tickTime)
        {
           Tick();
        }
    }
    
    // called whenever the time system does a tick. Adds time to the current time.
    private void Tick()
    {
        // prevents drift from Time.deltaTime by resetting the timer to the remainer of elapsedTime / tickTime
        elapsedTime %= tickTime;
        AddMinutes(1);

        // struct for sending multiple variables with the event. it is cleaner to send an object instead of passing every variable individually
        // which would make the methode call very long.
        var gameTime = new GameTime
        {
            DayName = this.DayName,
            Days = this.Days,
            Hours = this.Hours,
            Hours24 =  this.Hours24,
            Minutes = this.Minutes,
            IsAm = this.IsAm,
        };
        
        OnTick?.Invoke(gameTime);
    }
    
    // calculates hours, minutes, days based on how much time was added
    private void CalculateTime()
    {
        if (Minutes >= 60)
        {
            Minutes = 0;
            Hours += 1;
        }
        
        if (Hours > 12)
        {
            Hours = 1;
        }
        
        CalculateDayRollover();
    }

    // switches from AM - PM and vice versa and updates the current day
    private void CalculateDayRollover()
    {
        if (Hours == 12 && Minutes == 0)
        {
            IsAm = !IsAm;
            
            // if just switched from PM -> AM, it's a new day
            if (IsAm)
            {
                Days += 1;

                if (Days > 30)
                {
                    Days = 1;
                }

                currentDayIndex = (currentDayIndex + 1) % dayNames.Length; // % operator makes the index wrap around back to the beginning of the array if it exceeds the length. 
                OnNewDay?.Invoke();
            }
        }
    }

    // returns the current time in 24-hour time. Can make the math for different mechanics that use the time system easier 
    private int GetHours24()
    {
        // Returns hours converted to 24-hour time
        
        int hours24;
        
        // ? is shorthand for an if else statement.
        if (IsAm)
        {
            hours24 = (Hours == 12) ? 0 : Hours;
        }
        else
        {
            hours24 = (Hours == 12) ? 12 : Hours + 12;
        }
        
        return hours24;
    }
    
    // some of these functions are not called and were added to future-proof the time system.
    // if they are not needed, then you can remove them. Adds time to the current time
    
    public void AddDays(int days)
    {
        Days += days;
        CalculateTime();
    }

    public void AddHours(int hours)
    {
        Hours += hours;
        CalculateTime();
    }
    
    public void AddMinutes(int minutes)
    {
        Minutes += minutes;
        CalculateTime();
    }

    // pauses the time system. Useful for debugging or when working on other systems and the time system gets in the way. can also be paused in the inspector
    public void Pause()
    {
        IsPaused = true;
    }

    public void UnPause()
    {
        IsPaused = false;
    }
}
