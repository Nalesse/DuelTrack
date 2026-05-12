using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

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
        ResetSpawnPoints();
        
        while (spawnedGuestList.Count < guestsToSpawn)
        {
            int spawnPointIndex = Random.Range(0, spawnPoints.Length);

            // Keeps skipping to the next loop iteration until we find an unoccupied spawn point that has a matching type in the guest prefab array
            if (spawnPoints[spawnPointIndex].Occupied || guestPrefabs.All(guest => guest.GuestType != spawnPoints[spawnPointIndex].GuestType))
            {
                continue;
            }
            
            SpawnGuest(spawnPoints[spawnPointIndex]);
        }
        
    }

    private void SpawnGuest(GuestSpawnPoint spawnPoint)
    {
        int guestIndex = Random.Range(0, guestPrefabs.Length);

        while (guestPrefabs[guestIndex].GuestType != spawnPoint.GuestType)
        {
            guestIndex = Random.Range(0, guestPrefabs.Length);
        }
        
        Guest guestInstance = Instantiate(guestPrefabs[guestIndex], spawnPoint.transform.position, spawnPoint.transform.rotation);
        spawnedGuestList.Add(guestInstance);
        spawnPoint.Occupied = true;

    }

    private void ClearGuests()
    {
        foreach (Guest guest in spawnedGuestList)
        {
            Destroy(guest.gameObject);
        }
        
        spawnedGuestList.Clear();
    }

    private void ResetSpawnPoints()
    {
        foreach (GuestSpawnPoint spawnPoint in spawnPoints)
        {
            spawnPoint.Occupied = false;
        }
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
