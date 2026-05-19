using System.Collections.Generic;
using UnityEngine;

// Main script for the construction tool catalogue UI.
// Acts as a high-level controller and talks to the theme and catalogue object scripts.
// Mostly handles setup and switching between themes
public class ObjectCatalogue : MonoBehaviour
{
    [Header("References")]
    // prefab for a single catalogue item. it is not used in this class but other classes use it to spawn the catalogue items.
    [field: SerializeField] public CatalogueObjectData ObjectTemplate { get; private set; }
    // empty parent that holds all the UI elements for the catalogue. Lets us turn the entire catalogue off or on.
    [SerializeField] private GameObject catalogueContainer;
    // list to keep track of all the themes
    [SerializeField] private List<CatalogueTheme> themeList;
    
    private CatalogueTheme selectedTheme;
    private string searchString;
    
    [Header("Events")]
    // Should be replaced with a static event.
    [SerializeField] private BoolEventChannel toggleToolWheelEventChannel;
    
    private bool constructionToolIsActive;
    
    private void Start()
    {
       ToolManager.OnToolEntered += OnToolEntered;
       ToolManager.OnToolExited += OnToolExited;
       
       // Should be replaced with a static event.
       // Event channels are left over from an experiment I tried, but I ended up not liking them.
       // I started the process of replacing them with static events, but there are still some left over
       // the purpose of subscribing to this event is to disable the catalogue when the tool wheel is activated
       // because it looks bad when they are both on screen.
        toggleToolWheelEventChannel.AddListener(ToggleCatalogue);
        
        if (themeList.Count == 0) { return; }
        
        // runs setup for each theme and dynamically binds the button event for each theme to
        // the SwitchTheme() function passing in the theme.
        foreach (CatalogueTheme theme in themeList)
        {
            theme.Initialize();
            theme.SetButtonOnClick(() => SwitchTheme(theme));
        }
        
        // defaults the selected theme to the first one in the list
        selectedTheme = themeList[0];
    }

    private void OnDestroy()
    {
        ToolManager.OnToolEntered -= OnToolEntered;
        ToolManager.OnToolExited -= OnToolExited;
        
        toggleToolWheelEventChannel.RemoveListener(ToggleCatalogue);
    }

    // filters the list of objects in a theme based on the text in the search bar.
    // event is bound in the inspector on the search bar's input field
    public void Search(string searchString)
    {
        this.searchString = searchString;
        selectedTheme.FilterThemeList(searchString);
    }

    // switches the active theme
    private void SwitchTheme(CatalogueTheme newTheme)
    {
       selectedTheme.gameObject.SetActive(false);
       newTheme.gameObject.SetActive(true);
       
       selectedTheme = newTheme;
       selectedTheme.SetGridTheme();
       Search(searchString);
    }

    // called by the ToolManagers OnToolEntered event.
    // checks for when the construction tool gets activated and then enables the catalogue
    private void OnToolEntered(ToolType toolType)
    {
        if (toolType != ToolType.Construction) { return; }
        constructionToolIsActive = true;
        ToggleCatalogue(true);
    }

    // called by the ToolManagers OnToolExited event.
    // checks for when the construction tool gets deactivated and then disables the catalogue
    private void OnToolExited(ToolType toolType)
    {
        if (toolType != ToolType.Construction) { return; }
        constructionToolIsActive = false;
        ToggleCatalogue(false);
    }
    
    // toggles the catalogue on and off
    private void ToggleCatalogue(bool enable)
    {
        if (constructionToolIsActive)
        {
            catalogueContainer.SetActive(enable);
        }
    }
}
