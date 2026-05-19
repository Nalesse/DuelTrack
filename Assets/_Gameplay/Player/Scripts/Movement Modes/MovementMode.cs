using UnityEngine;

// Base class for all movement modes.
// Requires all the movement modes to implement the move function so it can be called from a single methode call in the player
// and each movement mode can run its own code
public abstract class MovementMode
{
    public abstract MovementData Move(MovementData data);
}
