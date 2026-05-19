// list of possible camera types. Used by the camera manager to allow other classes to change to a specific camera by just passing in its type
// when adding values to an enum always add to the bottom to avoid the indexes being shifted and causing values in the inspector being assigned to the wrong option.
public enum CameraType
{
    PlayerCamera,
    BuildCamera,
}
