using System;
using System.Collections.Generic;
using UnityEngine;

// controls rendering of object previews on the grid
public class GridPreview : MonoBehaviour
{
    // reference to the main grid system script so the two scripts can communicate
    [SerializeField] private GridSystem gridSystem;
    [SerializeField] private Material previewMaterial; // reference to the transparent shader that is applied to the preview
    private GameObject previewObject;
    private Renderer[] previewRenderers;
    private Vector3Int lastFrontCellPosition; // stores the last front cell position reported by the grid system. Used to skip creating a new preview if the cell position has not changed
    
    private void Update()
    {
        // if the grid system has an object selected, show the preview for it
        if (gridSystem.CurrentlySelectedObject)
        {
            ShowObjectPreview();
        }
    }

    private void Start()
    {
        // listen to events from the grid system
        gridSystem.OnObjectPlaced += () => Destroy(previewObject);
        gridSystem.OnObjectRemoved += () => ChangePreviewObjectColor(Color.white);
        gridSystem.OnDisableGrid += HandleDiableGrid;
        gridSystem.OnCurrentObjectChanged += HandleCurrentObjectChanged;
    }

    private void ShowObjectPreview()
    {
        PlacementData data = gridSystem.GetPlacementData(); // get data about the current object from the grid system
        
        if (CheckIfSameFrontCell(data.FrontCell)) // check if the cell position has changed. if it has not then dont waste resources rendering it again
        {
            return;
        }
        
        // spawn the current object on the grid as a preview and disable its collider
        previewObject = Instantiate(gridSystem.CurrentlySelectedObject, data.CellCenter, data.Rotation);
        previewObject.name = $"{gridSystem.CurrentlySelectedObject.name} Preview";
        previewObject.GetComponentInChildren<Collider>().enabled = false;
        
        // scale the preview slightly to avoid z fighting with objects already on the grid
        FixPreviewZFighting();
        // apply the transparent shader to the preview object
        ChangePreviewMaterial(data.HasOverlap);
    }
    
    // When the grid system is disabled, destroy the current preview and reset the last cell position to reset everything the next time the grid is enabled.
    private void HandleDiableGrid()
    {
        Destroy(previewObject);
        lastFrontCellPosition = Vector3Int.zero;
    }
    
    // When the grid object changes, destroy the current preview and spawn a new one that matches the new object
    private void HandleCurrentObjectChanged(GameObject currentObject)
    {
        if (previewObject)
        {
            Destroy(previewObject);
        }
        
        if (!currentObject) { return; }
        
        lastFrontCellPosition = Vector3Int.zero;
        ShowObjectPreview();
    }
    
    // scales the preview slightly to avoid z fighting with existing objects on the grid since they occupy the same space
    private void FixPreviewZFighting()
    {
        previewObject.transform.localScale *= 1.01f;
    }
    
    // applies the transparent shader and change the color. This function has a moderate performance impact and might need to be improved later for better performance
    private void ChangePreviewMaterial(bool hasOverlap)
    {
        Material previewMaterialInstance = Instantiate(previewMaterial);
        previewRenderers = previewObject.GetComponentsInChildren<Renderer>();
        
        foreach (Renderer rend in previewRenderers)
        {
            rend.material = previewMaterialInstance;
        }
        
        // changes the shader color depending on if there is an overlap or not
        ChangePreviewObjectColor(hasOverlap ? Color.red : Color.white);
    }
    
    // changes the shader color to the passed in color
    private void ChangePreviewObjectColor(Color color)
    {
        if (!previewObject) { return; }
        
        color.a = previewMaterial.color.a;
        foreach (Renderer rend in previewRenderers)
        {
            rend.material.color = color;
        }
    }
    
    // checks if the cell position changed. Used to know if we should skip creating the preview again
    private bool CheckIfSameFrontCell(Vector3Int frontCell)
    {
        if (lastFrontCellPosition == frontCell) {
            return true;
        }

        lastFrontCellPosition = frontCell;
        
        if (previewObject)
        {
            Destroy(previewObject);
        }

        return false;
    }
}
