// Enum for working with different cardinal directions. Used by the grid system for placing objects,
// can also be used to tell what direction the player is facing, which could be useful for future mechanics.
// The reason this is in the input folder is because it is used by both the player and the grid system and doesn't only belong in either category
public enum Direction
{
    North,
    NorthEast,
    East,
    SouthEast,
    South,
    SouthWest,
    West,
    NorthWest,
}
