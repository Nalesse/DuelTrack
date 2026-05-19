using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Class for working with a single theme UI element on the catalogue
public class CatalogueTheme : MonoBehaviour
{
    [Header("References")]
    // reference to the theme button
    [SerializeField] private Button button;
    // reference to the theme list used by the grid system. This is the list of objects that will belong to this theme
    [SerializeField] private ThemeObjectListSO themeObjectListSO;
    [SerializeField] private ObjectCatalogue objectCatalogue;
    
    private TextMeshProUGUI buttonText;
    // list of all the Spawned UI catalogue objects. Tracking them lets us remove them once spawned.
    private readonly List<CatalogueObjectData> spawnedThemeObjects = new();
    
    public void Initialize()
    {
        // runs setup for the theme called by the main object catalogue script
        
        // sets the button text to the theme name set in the SO
        buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
        buttonText.text = themeObjectListSO.ThemeName;
        
        // for each grid object in the SO spawn a corresponding UI catalogue item.
        foreach (GridObjectData gridObject in themeObjectListSO.GridObjects)
        {
            CatalogueObjectData objectUI = Instantiate(objectCatalogue.ObjectTemplate, transform);
            spawnedThemeObjects.Add(objectUI);
            
            // grabs the name and sprite of the object from the SO and sets it on the UI
            objectUI.NameText.text = gridObject.Name;
            objectUI.Image.sprite = gridObject.Sprite;
            
            
            // dynamically binds each catalogue objects button event to the grid systems SetSelectedObject() function
            // passing in the current grid object prefab we are looping through.
            objectUI.Button.onClick.RemoveAllListeners();
            objectUI.Button.onClick?.AddListener(() => GridSystem.Instance.SetSelectedObject(gridObject.Prefab));
        }
        
        // defaults the current theme in the grid system to the last initialised theme
        SetGridTheme();
    }

    // called by the main object catalogue script to bind the theme button.
    // Note that this is the theme button and not the buttons for the individual catalogue objects
    public void SetButtonOnClick(Action buttonAction)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(buttonAction.Invoke);
    }

    // Called from the main catalogue script when a user enters text into the search bar
    // filters the list of catalogue objects by disabling the ones that don't match the search string
    public void FilterThemeList(string searchString)
    {
        // if the search text is empty then turn everything back on
        if (string.IsNullOrEmpty(searchString))
        {
            foreach (CatalogueObjectData themeObject in spawnedThemeObjects)
            {
                themeObject.gameObject.SetActive(true);
            }
            
            return;
        }
        
        // create a filtered list by removing elements that don't contain the search sting somewhere in their name
        // Contains is great for this because it doesn't look for an exact match and counts if the search sting is in the middle of an item name
        List<CatalogueObjectData> filteredList = spawnedThemeObjects.Where(
                themeObject =>
                themeObject.NameText.text.ToLower()
                    .Contains(searchString.ToLower())).ToList();

        // loop through the entire spawned catalogue objects even the ones that don't match the search sting
        // if the item is in the filtered list, then it does SetActive(true) if it is not in the filtered list it does SetActive(false)
        foreach (CatalogueObjectData themeObject in spawnedThemeObjects)
        {
            themeObject.gameObject.SetActive(filteredList.Contains(themeObject));
        }
    }

    // sets the active theme in the grid system to this theme's theme list SO.
    // called from the main object catalogue script when pressing the theme button
    public void SetGridTheme()
    {
        GridSystem.Instance.SetSelectedTheme(themeObjectListSO);
    }

    private void OnDestroy()
    {
        button.onClick.RemoveAllListeners();
    }
}
