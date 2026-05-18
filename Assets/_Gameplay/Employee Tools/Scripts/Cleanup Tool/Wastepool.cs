using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

// has all the code for waste pools for use with the cleanup tool. Moves the waste pool around and spawns litter in its path 
public class Wastepool : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private GameObject litterPrefab;

    [Header("Wandering")] 
    [SerializeField] private float speed = 0.5f;
    [SerializeField] private float turnSpeed = 2f;
    [SerializeField] private float wanderRadius;
    
    private Vector3 nextPosition;
    private Vector3 currentDirection;
    private const float TOLERANCE = 0.3f;
    
    [Header("Litter Spawning")] 
    [SerializeField] private LayerMask litterLayerMask;
    [SerializeField] private float spawnLitterTimer = 3f;

    private float elapsedTime;
    private Collider[] litterColliderArray;
    private Bounds litterBounds;
    
    [Header("Waste Pool Health")] 
    [SerializeField] private int wastePoolLives = 3;
    [SerializeField] private int litterSpawnAttemptsOnDestroy = 5;
    [SerializeField] private float litterSpawnRadius = 2f;
    
    private int hitCount;

    private void Start()
    {
        // Gets all the colliders on the litter prefab so it can calculate the size of the bounds.
        // Which is used when spacing out the litter spans so we don't get litter inside each other
        litterColliderArray = litterPrefab.GetComponentsInChildren<Collider>();
        CalculateBounds();

        // Gets the first waypoint
        CalculateNextPosition();
        currentDirection = (nextPosition - transform.position).normalized;
    }

    private void Update()
    {
        // every frame we check the distance to the next waypoint. If we are in range, then we get the next position.
        // when working with floats and positions, there is a margin of error and the transform position won't exactly equal the next position.
        // So we use a tolerance value to determine if we are close enough 
        if (Vector3.Distance(transform.position, nextPosition) <= TOLERANCE)
        {
            CalculateNextPosition();
        }

        // moves the whirl pool towards the next waypoint
        MoveTowardsNextPosition();

        // spawns litter as the whirlpool moves
        SpawnLitterOnTimer();
    }

    #region Wandering

    private void MoveTowardsNextPosition()
    {
        // Instead of directly moving the whirlpool to the new waypoint immediately, we lerp the current direction slowly overtime.
        // This creates a smoother transition and avoids snappy movement when the next way point is in a different direction.
        
        Vector3 desiredDirection = (nextPosition - transform.position).normalized;
        currentDirection = Vector3.Lerp(currentDirection, desiredDirection, turnSpeed * Time.deltaTime);
        currentDirection.Normalize();

        transform.position += currentDirection * (speed * Time.deltaTime);
    }

    private void CalculateNextPosition()
    {
        // gets a random position in a sphere centered on the players' current position. The size of the sphere is controlled by wanderRadius 
        
        Vector3 randPoint = transform.position + Random.insideUnitSphere * wanderRadius;
        nextPosition = new Vector3(randPoint.x, 0, randPoint.z);
    }

    #endregion

    #region Spawning

    private void SpawnLitterOnTimer()
    {
        // every frame the timer increases until we reach or exceed spawnLitterTimer then a piece of litter is spawned and the timer is reset.
        // we add by Time.deltaTime so that the timer increases by the same rate on all devices regardless of fps.
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= spawnLitterTimer)
        {
            // Sets elapsed time to the remainder of elapsed time / spawnLitterTimer to avoid drift from time.DeltaTime.
            elapsedTime %= spawnLitterTimer;

            SpawnLitter(transform.position);
        }
    }

    private void SpawnLitterOnDestroy()
    {
        // we spawn multiple pieces of litter around the waste pool before destroying
        
        for (int i = 0; i <= litterSpawnAttemptsOnDestroy; i++)
        {
            // picks a random point in a sphere around the waste pool
            Vector3 randPoint = transform.position + Random.insideUnitSphere * litterSpawnRadius;
            randPoint.y = transform.position.y; // flattens y so we don't get litter floating

            SpawnLitter(randPoint);
            Debug.Log("Spawned Litter: " + i);
        }
        
        Destroy(gameObject);
    }

    private void SpawnLitter(Vector3 position)
    {
        // spawns litter at the passed in position if it passes placement checks
        if (CheckIfValidSpawn(position))
        {
            Instantiate(litterPrefab, position, Quaternion.identity);
        }
    }

    private bool CheckIfValidSpawn(Vector3 position)
    {
        // checks if litter were to be spawned at the passed in position if it overlaps another piece of litter.
        float radius = litterBounds.extents.magnitude;
        return !Physics.CheckSphere(position, radius, litterLayerMask);
    }

    private void CalculateBounds()
    {
        // loops through all the child colliders on the litter prefab to build a bounds so we can measure the size of the prefab when checking for overlaps.
        foreach (Collider col in litterColliderArray)
        {
            litterBounds.Encapsulate(col.bounds);
        }
    }
    
    #endregion

    public void ReduceWastePool()
    {
        // counts how many times the waste pool was hit by the broom, and if it equals or exceeds the waste pools lives, we destroy the waste pool
        hitCount += 1;
        Debug.Log("Waste Pool Hit Count: " + hitCount);
        if (hitCount >= wastePoolLives)
        {
            SpawnLitterOnDestroy();
        }
    }
}