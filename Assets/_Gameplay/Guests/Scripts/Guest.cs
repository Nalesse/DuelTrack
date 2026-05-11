using UnityEngine;
using UnityEngine.Serialization;

public class Guest : MonoBehaviour
{ 
    [field: SerializeField] public GuestType GuestType { get; private set; }
}
