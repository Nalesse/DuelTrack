using UnityEngine;
using UnityEngine.Serialization;

//TODO: Once we add more detail to guests like thoughts and AI movement flesh out this class more and create subclasses if needed.
public class Guest : MonoBehaviour
{
    // Keeps track of what type of guest each guest is. Other classes can read this to perform checks
    [field: SerializeField] public GuestType GuestType { get; private set; }
}
