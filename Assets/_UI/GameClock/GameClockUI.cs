using System;
using TMPro;
using UnityEngine;

// Script that displays the current time on the UI.
// was made mostly to test that the Time system works.
// it can be removed if you don't want it as a permanent mechanic
public class GameClockUI : MonoBehaviour
{
    [SerializeField] private TMP_Text dateText;
    [SerializeField] private TMP_Text timeText;

    private void Start()
    {
        TimeSystem.Instance.OnTick += HandleOnTick;
    }
    
    private void OnDestroy()
    {
        TimeSystem.Instance.OnTick -= HandleOnTick;
    }

    private void HandleOnTick(GameTime gameTime)
    {
        // $ is used for string formating.
        // it is just a cleaner way of combining strings and does the same thing as string1 + string2
        // the only unique parts are :00 after minutes which just pads the value to always be two digits,
        // and the ? syntax is just an if else statement that changes the text to say "AM" or "PM" depending on the value of the bool
        dateText.text = $"{gameTime.DayName} {gameTime.Days}";
        timeText.text = $"{gameTime.Hours}:{gameTime.Minutes:00} {(gameTime.IsAm ? "AM" : "PM")}";
    }
}
