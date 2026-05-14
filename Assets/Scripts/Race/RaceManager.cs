using System.Collections.Generic;
using UnityEngine;


// will spawn N copies of formulas  at assigned start grid slots, and configure each one to follow waypoints
public class RaceManager : MonoBehaviour
{
    public enum RaceState
    {
        Countdown,
        Racing,
        Finished
    }

    public GameObject carPrefab;
    public Transform[] startSlots;
    public Transform[] waypoints;
    public float baseSpeed = 2f;
    public float speedVariation = 0.3f;

    public int targetLaps = 5;

    private List<WaypointFollower> cars = new List<WaypointFollower>();
    private bool resultsLogged = false;

    public float countdownDuration = 3f;
    public RaceState State { get; private set; } = RaceState.Countdown;
    public float CountdownRemaining { get; private set; }
    private int lastWholeSecondLogged = -1;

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

                follower.isStopped = true;
                cars.Add(follower);
            }
            else
            {
                Debug.LogError("RaceSpawner: Car prefab does not have a WaypointFollower component");
            }
        }

        State = RaceState.Countdown;
        CountdownRemaining = countdownDuration;
        lastWholeSecondLogged = -1;

    }

    // Update is called once per frame
    void Update()
    {
        switch (State)
        {
            case RaceState.Countdown:
                UpdateCountdown();
                break;

            case RaceState.Racing:
                UpdateRacing();
                break;

            case RaceState.Finished:
                // do nothing, wait for reset or something
                break;
        }
    }

    private void UpdateCountdown()
    {
        CountdownRemaining -= Time.deltaTime;

        int wholeSecond = Mathf.CeilToInt(CountdownRemaining);
        if (wholeSecond != lastWholeSecondLogged && wholeSecond > 0)
        {
            Debug.Log("Countdown: " + wholeSecond);
            lastWholeSecondLogged = wholeSecond;
        }

        if (CountdownRemaining <= 0f)
        {
            CountdownRemaining = 0f;
            StartRace();
        }
    }

    private void StartRace()
    {
        Debug.Log("GO!");
        State = RaceState.Racing;

        for (int i = 0; i < cars.Count; i++)
        {
            cars[i].isStopped = false;
        }
    }

    private void UpdateRacing()
    {
        if (resultsLogged) return;
        if (AllCarsFinished())
        {
            LogFinalStandings();
            resultsLogged = true;
            State = RaceState.Finished;
        }
    }

    // sets isStopped flag on all cars true, called after we have a winner
    private void StopAllCars()
    {
        for (int i = 0; i < cars.Count; i++)
        {
            cars[i].isStopped = true;
        }
    }

    private bool AllCarsFinished()
    {
        for(int i = 0; i < cars.Count; i++)
        {
            if (!cars[i].isStopped) return false;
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
