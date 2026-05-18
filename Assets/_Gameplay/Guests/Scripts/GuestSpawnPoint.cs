using System;
using UnityEngine;

// Simple class to add more info and utility to spawn points
// the gizmo function is useful for visualizing the position and rotation of each spawn point without having them selected in the editor
public class GuestSpawnPoint : MonoBehaviour
{
    // sets which type of guests can spawn at this spawn point and is assigned in the inspector
    // look at the GuestType script to see the possible options or add new ones
    [field: SerializeField] public GuestType GuestType { get; private set; }
    public bool Occupied { get; set; }

    private void OnDrawGizmos()
    {
        // draws a blue 0.5f sphere at the spawn points position in the scene view to help visualize where each spawn point is  
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        
        
        // draws a line from the spawn points position to 1 unit forward in space
        // this helps visualize how the spawn point is rotated in the scene by looking at which way the line is pointing
        Gizmos.color = Color.red;
        Vector3 from = transform.position;
        from.y += 0.3f;
        
        Vector3 to = transform.position + transform.forward * 1f;
        to.y += 0.3f;
        
        Gizmos.DrawLine(from, to);
    }
}
