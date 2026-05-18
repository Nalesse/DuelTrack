using System;
using UnityEngine;

// Attached to the broom prefab and handles picking up the litter
public class CleanupBroom : MonoBehaviour
{
   private const string LITTER_TAG = "Litter";

   private void OnTriggerEnter(Collider other)
   {
      if (other.CompareTag(LITTER_TAG))
      {
         Destroy(other.gameObject);
      }
      // try get component works the same way as get component except that it has built in null checking
      else if (other.transform.parent.TryGetComponent(out Wastepool wastePool))
      {
         wastePool.ReduceWastePool();
      }
   }
}
