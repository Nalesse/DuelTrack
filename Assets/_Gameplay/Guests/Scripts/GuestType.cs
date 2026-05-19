// lists the possible guest types. Other Classes use this enum for tracking the guest type of guests and spawn points.
// When adding new values to an enum, it is a good idea to only add to the end of the list so that the indexes don't get shifted,
// and you can avoid having to reassign everything in the inspector
public enum GuestType
{
    SingleStanding,
    SingleSeated,
    GroupStanding,
}
