using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

//TODO: Shuffle spawn points so the same ones dont get picked
//TODO: Shuffle Guest Prefabs to add randomness once we have unique models
//TODO: Move hours to minutes conversion and vice versa to time system

public class GuestZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GuestSpawnPoint[] spawnPoints;
    [SerializeField] private Guest[] guestPrefabs;

    [Header("Settings")]
    [SerializeField] private int minGuestsToSpawn;
    [SerializeField] private int maxGuestsToSpawn;
    
    private readonly List<Guest> spawnedGuestList = new();
    private int timePlayerLeftZone;


    private void Start()
    {
        ShuffleGuests();
    }

    private void Update()
    {
        if (ShouldShuffleGuests())
        {
            Debug.Log("Shuffled Guests");
            ShuffleGuests();
        }
    }

    private void ShuffleGuests()
    {
        int guestsToSpawn = Random.Range(minGuestsToSpawn, maxGuestsToSpawn);
        if (guestsToSpawn <= 0) { return; }
        
        ClearGuests();
        
        foreach (GuestSpawnPoint spawnPoint in spawnPoints)
        {
            SpawnGuest(spawnPoint);
            if (spawnedGuestList.Count == guestsToSpawn)  { break; }
        }
    }
    
    private void SpawnGuest(GuestSpawnPoint spawnPoint)
    {
        foreach (Guest guest in guestPrefabs)
        {
            if (guest.GuestType != spawnPoint.GuestType) { continue; }
                
            Guest guestInstance = Instantiate(guest, spawnPoint.transform.position, spawnPoint.transform.rotation);
            spawnedGuestList.Add(guestInstance);
            break;
        }
    }

    private void ClearGuests()
    {
        foreach (Guest guest in spawnedGuestList)
        {
            Destroy(guest.gameObject);
        }
        
        spawnedGuestList.Clear();
    }

    private bool ShouldShuffleGuests()
    {
        if (timePlayerLeftZone <= 0) { return false; }
        
        int currentTime = TimeSystem.Instance.Hours24 * 60 + TimeSystem.Instance.Minutes;
        int timeDifference = currentTime - timePlayerLeftZone;
        float hoursPassed = timeDifference / 60f;

        if (hoursPassed >= 1)
        {
            timePlayerLeftZone = 0;
            return true;
        }

        return false;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            timePlayerLeftZone = TimeSystem.Instance.Hours24 * 60 + TimeSystem.Instance.Minutes;
        }
    }


    // Draws a gizmo in the editor for visualizing the box collider on the guest zone even when not selected.
    // This makes it easier to see the size and position of all guest zones in a map at a glance.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        if (TryGetComponent(out Collider col))
        {
            Gizmos.DrawWireCube(transform.position, col.bounds.size);
        }
    }
}
