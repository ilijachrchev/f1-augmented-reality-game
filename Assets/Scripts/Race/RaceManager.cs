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
    private bool resultsLogged = false;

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
                follower.targetLaps = targetLaps;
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
        if (resultsLogged) return;

        if (AllCarsFinished())
        {
            LogFinalStandings();
            resultsLogged = true;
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

    private bool AllCarsFinished()
    {
        for(int i = 0; i < cars.Count; i++)
        {
            if (!cars[i].isStoped) return false;
        }
        return true;
    }

    public List<WaypointFollower> GetRanking()
    {
        List<WaypointFollower> sorted = new List<WaypointFollower>(cars);

        sorted.Sort((a, b) =>
        {
            if (a.LapsCompleted != b.LapsCompleted)
            {
                return b.LapsCompleted.CompareTo(a.LapsCompleted); // more laps first
            }
            else
            {
                return b.CurrentWaypointIndex.CompareTo(a.CurrentWaypointIndex); // further waypoint first
            }
        });
        return sorted;
    }

    private void LogFinalStandings()
    {
        Debug.Log("====== RACE FINISHED - FINAL STANDINGS ======");
        List<WaypointFollower> ranking = GetRanking();
        for (int i = 0; i < ranking.Count; i++)
        {
            Debug.Log("P" + ( i+1 ) + ": " + ranking[i].gameObject.name + " (" + ranking[i].LapsCompleted + " laps)");
        }

    }
}
