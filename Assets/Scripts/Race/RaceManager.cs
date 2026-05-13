using System.Collections.Generic;
using UnityEngine;


// will spawn N copies of formulas  at assigned start grid slots, and configure each one to follow waypoints
public class RaceManager : MonoBehaviour
{
    public GameObject carPrefab;
    public Transform[] startSlots;
    public Transform[] waypoints;
    public float baseSpeed = 2f;
    public float speedVariation = 0.3f;

    public int targetLaps = 5;

    private List<WaypointFollower> cars = new List<WaypointFollower>();
    private bool raceFinished = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (carPrefab == null || startSlots == null || startSlots.Length == 0 || waypoints == null || waypoints.Length == 0 )
        {
            Debug.LogError("RaceSpawner: Either no prefab, no start slots or no waypoints assigned");
            return;
        }

        for (int i = 0; i < startSlots.Length; i++)
        {
            Transform slot = startSlots[i];
            GameObject car = Instantiate(carPrefab, slot.position, slot.rotation);
            car.name = "Car_" + (i);
            WaypointFollower follower = car.GetComponent<WaypointFollower>();
            if (follower != null)
            {
                follower.waypoints = waypoints;
                follower.speed = baseSpeed + Random.Range(-speedVariation, speedVariation);
                cars.Add(follower);
            }
            else
            {
                Debug.LogError("RaceSpawner: Car prefab does not have a WaypointFollower component");
            }
        }

    }

    // Update is called once per frame
    void Update()
    {
        if (raceFinished) return;

        for (int i = 0; i < cars.Count; i++)
        {
            if (cars[i].LapsCompleted >= targetLaps)
            {
                raceFinished = true;
                Debug.Log("RACE IS FINISHED!!!! Winner is " + cars[i].gameObject.name);
                StopAllCars();
                return;
            }
        }
    }

    // sets isStopped flag on all cars true, called after we have a winner
    private void StopAllCars()
    {
        for (int i = 0; i < cars.Count; i++)
        {
            cars[i].isStoped = true;
        }
    }
}
