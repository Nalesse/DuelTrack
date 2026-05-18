using System;
using UnityEngine;

// attached to each grid object prefab directly and used to grab data about the object. When you instantiate an object and compare it to the prefab original using == it will return false.
// This created issues with trying to access data on spawned objects through the themeDataSO. To fix this, I put the same data on the objects directly so we can still access it for spawned objects. 
[Serializable]
public class GridObjectData : MonoBehaviour
{
    public string Name;
    public Vector2Int GridSize;
    public GameObject Prefab;
    public Sprite Sprite;
}
