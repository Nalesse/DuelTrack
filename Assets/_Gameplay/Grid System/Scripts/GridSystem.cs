using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Making a grid system is very complicated and involves some math, so this class might be hard to understand if you don't have experience with building a grid system.
// I will do my best to explain things through comments, but if you are still struggling, then I would recommend watching YouTube videos on grid systems.
// Here is the set of videos I used as the base for the grid system if it is helpful, but keep in mind that I changed some things to work better with the game we are trying to build. 
// https://youtube.com/playlist?list=PLcRSafycjWFepsLiAHxxi8D_5GGvu6arf&si=3fb9pCObZx5xdqJb
public class GridSystem : MonoBehaviour
{
    public static GridSystem Instance { get; private set; } // singleton pattern to make it easier for the tool script and grid system to communicate. Could be replaced with events if it creates issues
    
    // events for notifying other classes of changes to the grid system
    public event Action OnObjectPlaced;
    public event Action OnObjectRemoved;
    public event Action<GameObject> OnCurrentObjectChanged; 
    public event Action OnDisableGrid;
    
    public GameObject CurrentlySelectedObject { get; private set; } // tracks the currently selected grid object from the catalogue
    
    [SerializeField] private Grid grid; // reference to the grid component which lets us split 3D space into cells and is the basis for the entire grid system. Built-in unity component
    [SerializeField] private GameObject gridVisual; // reference to the object with the grid shader on it, lets us turn it off and on.
    [SerializeField] private GameObject previewSystem; // split the code for the previews into a separate class because this one was getting too large. This var is a ref to the game object that script is attached to
    
    private ThemeObjectListSO themeObjectListSO; // Scriptable object that contains a list of all the prefabs for the currently selected theme
    private Vector3Int currentCellPosition; // tracks the players' current position on the grid
    private Direction placementDirection; // derived from the player determines what direction we are placing objects in
    
    // Dictionary that stores all the placed objects on the grid and a list of the cell positions that they take up.
    // This is one of the most important variables, and let's us add/remove objects from the grid and check for overlaps.
    // Currently, the grid system uses a single dictionary setup, which can be a bit annoying to use. The reason being if you have a ref to the prefab, and you need the cell positions, then it's very easy because you can just do cellpostions = placedObjects[prefab];
    // but if you need to go the other way, then it becomes a lot more complicated, and you need a lot of loops.
    // There is a solution to this, but I did not have the time to implement it, if you are confident you understand how the grid system works, then you can try implementing it.
    // if you change the grid system to use two dictionaries instead of one, then that can simplify a lot of the code and get rid of most of the loops.
    // You just need one dictionary where the prefab is the key which we already have and another one where the cell positions are the key and the prefab is the value.
    // This will make it so you can access both the prefab and the cell positions using the array syntax placedObjects[key];
    // just make sure you keep both dictionaries in sync with each-other
    private readonly Dictionary<GameObject, List<Vector3Int>> placedObjects = new(); 
    
    // settings for visualizing the inner workings of the grid system in the editor. Makes it easier to see if things are working correctly.
    [Header("Debug")] 
    [SerializeField]private bool showPlayerCellIndicator;
    [SerializeField] private GameObject cellIndicator;
    [SerializeField] private bool showOccupiedCellsDebug = true;
    [SerializeField] private bool showFrontCellDebug = true;
    
    private void Awake()
    {
        //Singleton pattern to make it easier for construction tool to access the grid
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
        // shows a green cell where the player is on the grid useful for debugging
        if (showPlayerCellIndicator)
        {
            MoveCellIndicator();
        }
    }

    // packs data about the grid system and current object into a struct object. it makes it easier to pass data around between the preview system and the grid system;
    // without this struct we would need to pass each variable individually, which would make methode calls very long.
    public PlacementData GetPlacementData()
    {
        Vector2Int gridSize = GetObjectGridSize();
        Vector3Int frontCell = GetFrontCell();
        Vector3 cellCenter = GetCellCenterWorldPosition(frontCell);
        Quaternion rotation = CalculateObjectRotation();
        bool hasOverlap = CheckForOverlap(frontCell, gridSize);

        return new PlacementData
        {
            GridSize = gridSize,
            FrontCell = frontCell,
            CellCenter = cellCenter,
            Rotation = rotation,
            HasOverlap = hasOverlap,
        };
    }

    // called from the construction tool script and handles turning the grid system on/off
    public void EnableGrid(bool enable)
    {
        if (!enable)
        {
            OnDisableGrid?.Invoke();
            OnCurrentObjectChanged?.Invoke(null);
        }
        else if (showPlayerCellIndicator)
        {
            cellIndicator.SetActive(true);
            OnCurrentObjectChanged?.Invoke(CurrentlySelectedObject);
        }
        
        gridVisual.SetActive(enable);
        previewSystem.SetActive(enable);
        cellIndicator.SetActive(enable);
    }
    
    // gets the player position and facing direction and converts them into a cell position and sets the placement direction
    public void UpdateGrid(Vector3 playerPosition, Direction facingDirection)
    {
        currentCellPosition = grid.WorldToCell(playerPosition);
        currentCellPosition.y = 0;
        placementDirection = facingDirection;
    }

    // called by the catalogue, changes the current grid object
    public void SetSelectedObject(GameObject selectedObject)
    {
        CurrentlySelectedObject = selectedObject;
        OnCurrentObjectChanged?.Invoke(CurrentlySelectedObject);
    }

    // called by the catalogue, changes the current theme
    public void SetSelectedTheme(ThemeObjectListSO themeObjectListSO)
    {
        this.themeObjectListSO = themeObjectListSO;
    }
    
    // debug function moves the cell indicator to the players current position on the grid
    private void MoveCellIndicator()
    {
        Vector3 worldPosition = grid.CellToWorld(currentCellPosition);
        worldPosition.y = 0.015f;
        cellIndicator.transform.position = worldPosition;
    }
    
    #region Object Placement
    public void PlaceObject()
    {
        if (!CurrentlySelectedObject) { return; }
        
        PlacementData data = GetPlacementData(); // gets placement data for current object
        
        if (data.HasOverlap) { return; } // checks if the current object would overlap any existing object on the grid. if it does, then exit and skip placement
        
        List<Vector3Int> cellPositions = GetCellPositions(data.FrontCell, data.GridSize); // calculates the cells that will be taken up if the object is placed
        
        // adds object to the grid and clears the current object
        GameObject placedObject = Instantiate(CurrentlySelectedObject, data.CellCenter, data.Rotation);
        placedObjects.Add(placedObject, cellPositions);

        CurrentlySelectedObject = null;
        
        OnObjectPlaced?.Invoke();
        OnCurrentObjectChanged?.Invoke(null);
    }

    public void RemoveObject()
    {
        Vector3Int frontCell = GetFrontCell();
        GameObject objectToRemove = null;

        // loops through all the elements in the placed objects dictionary and finds the element that contains the cell in front of the player.
        // marks the corresponding game object to be removed
        foreach ((GameObject prefab, List<Vector3Int> cellPositions) in placedObjects )
        {
            if (!cellPositions.Contains(frontCell)) { continue; }

            objectToRemove = prefab;
            break;
        }
        
        if (objectToRemove == null) { return; }
        
        // grabs the object data for the object we are about to remove and sets it as the current object.
        // get component is not the best way to do this, but I was in a rush when I wrote this.
        // a better way would be to wrap it in a class ref. But it is not a big deal since this code only runs when pressing the remove button.
        var data = objectToRemove.GetComponent<GridObjectData>();
        CurrentlySelectedObject = themeObjectListSO.GridObjects.Find(gridObject => gridObject.Name == data.Name).Prefab;
        
        // Remove object from grid
        placedObjects.Remove(objectToRemove);
        Destroy(objectToRemove);
        
        OnObjectRemoved?.Invoke();
        OnCurrentObjectChanged?.Invoke(CurrentlySelectedObject);
    }

    // useful helper function for getting the center of a cell as a world position
    private Vector3 GetCellCenterWorldPosition(Vector3Int cellPosition)
    {
        return grid.CellToWorld(cellPosition) + grid.cellSize / 2;
    }

    // helper function for grabbing the current grid objects grid size
    private Vector2Int GetObjectGridSize()
    {
        // find the prefab in the SO that matches the current grid object and get its grid size.
        return themeObjectListSO.GridObjects.Find(gridObject => 
            gridObject.Prefab == CurrentlySelectedObject).GridSize;
    }
    
    // checks if an object of a specified size was to be placed at the front cell would it overlap with any of the existing objects on the grid
    private bool CheckForOverlap(Vector3Int frontCell, Vector2Int gridSize)
    {
        List<Vector3Int> cellPositions = GetCellPositions(frontCell, gridSize); // gets the cell positions the object would take up
        bool hasOverlap = false;

        // loops through each cell position list in the dictionary 
        foreach (List<Vector3Int> occupiedCells in placedObjects.Values)
        {
            // checks if any cell position the object would take up exists in the current list we are looping through in the dictionary
            // if it does, then we have an overlap
            hasOverlap = cellPositions.Any(cellPosition => occupiedCells.Contains(cellPosition));
            if (hasOverlap) { break; }
        }
        
        return hasOverlap;
    }

    // object rotation is limited to the four cardinal directions.
    // if player facing is at a diagonal then we collapse the axis clockwise so it looks natural.  
    private Quaternion CalculateObjectRotation()
    {
        // Object rotations
        Quaternion north = Quaternion.Euler(0, 0, 0);
        Quaternion south = Quaternion.Euler(0, 180, 0);
        Quaternion east = Quaternion.Euler(0, 90, 0);
        Quaternion west = Quaternion.Euler(0, -90, 0);
        
        // diagonals favor the cardinal direction that is clockwise from the diagonal
        return placementDirection switch
        {
            Direction.North => north,
            Direction.NorthEast => east,
            Direction.East => east,
            Direction.SouthEast => south,
            Direction.South => south,
            Direction.SouthWest => west,
            Direction.West => west,
            Direction.NorthWest => north,
            _ => Quaternion.identity,
        };
    }
    
    // Gets the cell in front of the player.
    // because the player can rotate we need to add the players current direction to get the correct cell
    private Vector3Int GetFrontCell()
    {
        Vector3Int direction = placementDirection.ToVector3Int();
        return currentCellPosition + direction;
    }

    // returns a list of cell positions that would be occupied if an object of a given size were to be placed down at the front cell position.
    // This function assumes that the pivot of the prefab is centered on the x and aligned to the back face on -z.
    private List<Vector3Int> GetCellPositions(Vector3Int frontCell, Vector2Int objectSize)
    {
        var cellPositions = new List<Vector3Int>(); // list of cell to return
        
        int halfWidth = objectSize.x / 2;
        int depth = objectSize.y;

        // walks the cells the object takes up horizontally by splitting the width in half and starting with the left side and looping until we reach the entire width
        for (int x = -halfWidth; x <= halfWidth; x++)
        {
            // calculating depth is simpler than width, and all we need to do is count from 0 to the depth 
            for (int z = 0; z < depth; z++)
            {
                // rotates each cell position based on the placement direction before adding it to the list
                var cellPosition = new Vector3Int(x, 0, z);
                Vector3Int rotatedCellPosition = RotateCellPosition(cellPosition);
                cellPositions.Add(frontCell + rotatedCellPosition);
            }
        }
        
        return cellPositions;
    }

    // rotates the passed cell position based on the placement direction.
    // cell position is a position so it is more complicated to rotate than an object since we cant just set the rotation to 90 deg.
    // Instead, we need to swap each axis depending on the rotation and make it positive or negative.
    
    // this might be hard to visualize, but if you take a game object and rotate it 90 degrees in the editor, then switch to movement mode, you can see how the arrows point in different directions after rotation.
    // each arrow represents an axis, red is x, z is blue, and y is green.
    // if you think of the object in polar coordinates (forward, back, left, right) then you will see that the axis that represents "forward" changes after rotation.
    // we are doing the same thing but with cell positions. We are moving around each axis to create a corrected cell position for each direction.
    private Vector3Int RotateCellPosition(Vector3Int cellPosition)
    {
        var east = new Vector3Int(cellPosition.z, 0, -cellPosition.x);
        var south = new Vector3Int(-cellPosition.x, 0, -cellPosition.z);
        var west = new Vector3Int(-cellPosition.z, 0, -cellPosition.x);
        
        // Northwest is north, but it is not included since we are already returning cell position for unhandled values.
        // diagonals favor the direction that is in the clockwise direction which matches the behavior in CalculateObjectRotation()
        return placementDirection switch
        {
            Direction.North => cellPosition,
            Direction.NorthEast => east,
            Direction.East => east,
            Direction.SouthEast => south,
            Direction.South => south,
            Direction.SouthWest => west,
            Direction.West => west,
            _ => cellPosition,
        };
    }

    // debug function for visualizing things in the scene view. Useful for visually seeing the cell positions when debugging  
    private void OnDrawGizmos()
    {
        // draws the front cell position
        if (Application.isPlaying && showFrontCellDebug)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(GetCellCenterWorldPosition(GetFrontCell()), Vector3.one);
        }
        
        if (placedObjects.Count == 0 || !showOccupiedCellsDebug) { return; }
        
        // draws all the occupied cells in the scene view
        foreach (List<Vector3Int> cellPositions in placedObjects.Values)
        {
            foreach (Vector3Int cellPosition in cellPositions)
            {
                Vector3 worldPos = grid.CellToWorld(new Vector3Int(cellPosition.x, 0, cellPosition.z));
                worldPos += grid.cellSize / 2;
                
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(worldPos, Vector3.one);
            }
        }
    }

    #endregion
}
