using System.Collections.Generic;
using UnityEngine;

public class RaceManager : MonoBehaviour
{
    public GameObject carPrefab;
    public Transform[] startSlots;
    public Transform[] waypoints;
    public float baseSpeed = 0.55f;
    public float speedVariation = 0.12f;
    public int targetLaps = 5;
    public int carCount = 8;
    public float countdownDuration = 3f;
    public RaceHUD raceHUD;

    public RaceState State { get; private set; } = RaceState.PreRace;
    public float CountdownRemaining { get; private set; }

    private readonly List<WaypointFollower> cars = new();
    private bool resultsLogged = false;
    private int lastWholeSecondLogged = -1;
    private GameObject generatedRoot;

    public float dnfChanceMultiplier = 0.4f;

    private void Start()
    {
        DataLoader.EnsureLoaded();
        EnsureGameState();
        EnsureSceneReferences();
        PrepareRace();
    }

    private void Update()
    {
        switch (State)
        {
            case RaceState.Countdown:
                UpdateCountdown();
                break;
            case RaceState.Racing:
                UpdateRacing();
                break;
        }

        UpdateHud();
    }

    private void EnsureGameState()
    {
        if (GameState.Instance != null)
        {
            return;
        }

        var stateObject = new GameObject("GameState");
        stateObject.AddComponent<GameState>();
    }

    private void EnsureSceneReferences()
    {
        if (raceHUD == null)
        {
            raceHUD = FindFirstObjectByType<RaceHUD>();
        }

        if (waypoints == null || waypoints.Length == 0 || startSlots == null || startSlots.Length < carCount)
        {
            GenerateEditorRaceLayout();
        }
    }

    private void GenerateEditorRaceLayout()
    {
        if (generatedRoot != null)
        {
            Destroy(generatedRoot);
        }

        generatedRoot = new GameObject("Generated Editor Race Layout");

        var waypointParent = new GameObject("Generated Waypoints");
        waypointParent.transform.SetParent(generatedRoot.transform, false);

        int waypointCount = 12;
        waypoints = new Transform[waypointCount];
        float radiusX = 2.1f;
        float radiusZ = 1.15f;

        for (int i = 0; i < waypointCount; i++)
        {
            float angle = i * Mathf.PI * 2f / waypointCount;
            var waypoint = new GameObject("WP_" + i).transform;
            waypoint.SetParent(waypointParent.transform, false);
            waypoint.localPosition = new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ);
            waypoints[i] = waypoint;
        }

        var gridParent = new GameObject("Generated Start Grid");
        gridParent.transform.SetParent(generatedRoot.transform, false);
        startSlots = new Transform[carCount];

        float gridX = radiusX - 0.05f;
        float laneOffset = 0.09f;
        float rowSpacing = 0.22f;

        for (int i = 0; i < carCount; i++)
        {
            int row = i / 2;
            int column = i % 2;
            var slot = new GameObject("Slot_" + i).transform;
            slot.SetParent(gridParent.transform, false);
            slot.localPosition = new Vector3(
                gridX + (column == 0 ? -laneOffset : laneOffset),
                0.03f,
                -0.3f - row * rowSpacing
            );
            slot.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            startSlots[i] = slot;

        }

        CreateVisibleEditorTrack();
    }

    private void CreateVisibleEditorTrack()
    {
        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePlate.name = "Generated Grass Base";
        basePlate.transform.SetParent(generatedRoot.transform, false);
        basePlate.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        basePlate.transform.localScale = new Vector3(5.2f, 0.03f, 3.2f);
        basePlate.GetComponent<Renderer>().material.color = new Color(0.06f, 0.36f, 0.13f);

        for (int i = 0; i < waypoints.Length; i++)
        {
            Transform a = waypoints[i];
            Transform b = waypoints[(i + 1) % waypoints.Length];
            Vector3 midpoint = (a.position + b.position) * 0.5f;
            Vector3 delta = b.position - a.position;

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Generated Road Segment";
            road.transform.SetParent(generatedRoot.transform, true);
            road.transform.position = midpoint + Vector3.up * 0.005f;
            road.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            road.transform.localScale = new Vector3(0.32f, 0.02f, delta.magnitude);
            road.GetComponent<Renderer>().material.color = new Color(0.045f, 0.045f, 0.05f);
        }

        var startLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startLine.name = "Generated Start Finish Line";
        startLine.transform.SetParent(generatedRoot.transform, false);
        startLine.transform.localPosition = waypoints[0].localPosition + Vector3.up * 0.025f;
        startLine.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        startLine.transform.localScale = new Vector3(0.04f, 0.02f, 0.45f);
        startLine.GetComponent<Renderer>().material.color = Color.white;
    }

    private void PrepareRace()
    {
        cars.Clear();
        resultsLogged = false;

        int spawnCount = Mathf.Min(carCount, startSlots.Length);
        for (int i = 0; i < spawnCount; i++)
        {
            WaypointFollower follower = SpawnCar(i);
            if (follower != null)
            {
                cars.Add(follower);
            }
        }

        SetState(RaceState.Countdown);
        CountdownRemaining = countdownDuration;
        lastWholeSecondLogged = -1;
        Debug.Log("Race ready with " + cars.Count + " cars.");
    }

    private WaypointFollower SpawnCar(int index)
    {
        Transform slot = startSlots[index];
        GameObject car = carPrefab != null
            ? Instantiate(carPrefab, slot.position, slot.rotation)
            : CreatePrimitiveCar(slot.position, slot.rotation);

        DriverData driver = GetDriverForGridPosition(index);
        TeamData team = GetTeamForDriver(driver);
        car.name = driver != null ? "Car_" + driver.driverId.ToUpperInvariant() : "Car_" + index;

        var follower = car.GetComponent<WaypointFollower>();
        if (follower == null)
        {
            follower = car.AddComponent<WaypointFollower>();
        }

        float driverBoost = driver != null ? Mathf.InverseLerp(70f, 100f, driver.speed) * 0.2f : 0f;
        float speed = baseSpeed + driverBoost + Random.Range(-speedVariation, speedVariation);
        follower.Configure(waypoints, driver, team, targetLaps, speed);
        if (driver != null && targetLaps >= 3)
        {
            float dnfChance = (100f - driver.reliability) / 100f * dnfChanceMultiplier;
            if (Random.value < dnfChance)
            {
                // Pick a failure lap somewhere between lap 2 and the second-to-last lap.
                follower.dnfLap = Random.Range(2, targetLaps);
                Debug.Log(car.name + " will DNF on lap " + follower.dnfLap + " (reliability " + driver.reliability + ")");
            }
        }

        return follower;
    }

    private GameObject CreatePrimitiveCar(Vector3 position, Quaternion rotation)
    {
        var car = GameObject.CreatePrimitive(PrimitiveType.Cube);
        car.transform.SetPositionAndRotation(position, rotation);
        car.transform.localScale = new Vector3(0.09f, 0.05f, 0.18f);
        return car;
    }

    private DriverData GetDriverForGridPosition(int index)
    {
        if (DataLoader.Drivers == null || DataLoader.Drivers.Count == 0)
        {
            return null;
        }

        DriverData selected = GameState.Instance != null ? GameState.Instance.SelectedDriver : null;
        if (index == 0 && selected != null)
        {
            return selected;
        }

        int driverIndex = selected == null ? index : index - 1;
        foreach (DriverData driver in DataLoader.Drivers)
        {
            if (selected != null && driver.driverId == selected.driverId)
            {
                continue;
            }

            if (driverIndex == 0)
            {
                return driver;
            }

            driverIndex--;
        }

        return DataLoader.Drivers[index % DataLoader.Drivers.Count];
    }

    private TeamData GetTeamForDriver(DriverData driver)
    {
        if (driver == null || DataLoader.Teams == null)
        {
            return null;
        }

        return DataLoader.Teams.Find(team => team.teamId == driver.teamId);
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
        SetState(RaceState.Racing);

        foreach (WaypointFollower car in cars)
        {
            car.isStopped = false;
        }
    }

    private void UpdateRacing()
    {
        if (resultsLogged)
        {
            return;
        }

        WaypointFollower leader = GetLeader();
        if (leader != null && leader.LapsCompleted >= targetLaps)
        {
            StopAllCars();
            LogFinalStandings();
            resultsLogged = true;
            SetState(RaceState.Finished);
        }
    }

    private void StopAllCars()
    {
        foreach (WaypointFollower car in cars)
        {
            car.isStopped = true;
        }
    }

    public List<WaypointFollower> GetRanking()
    {
        List<WaypointFollower> sorted = new(cars);
        sorted.Sort((a, b) =>
        {
            if (a.LapsCompleted != b.LapsCompleted)
            {
                return b.LapsCompleted.CompareTo(a.LapsCompleted);
            }

            if (a.CurrentWaypointIndex != b.CurrentWaypointIndex)
            {
                return b.CurrentWaypointIndex.CompareTo(a.CurrentWaypointIndex);
            }

            return a.DistanceToCurrentWaypoint.CompareTo(b.DistanceToCurrentWaypoint);
        });
        return sorted;
    }

    private WaypointFollower GetLeader()
    {
        List<WaypointFollower> ranking = GetRanking();
        return ranking.Count > 0 ? ranking[0] : null;
    }

    private void UpdateHud()
    {
        if (raceHUD == null)
        {
            return;
        }

        WaypointFollower leader = GetLeader();
        int lap = leader != null ? Mathf.Clamp(leader.LapsCompleted + 1, 1, targetLaps) : 1;
        raceHUD.SetLapInfo(lap, targetLaps);
        raceHUD.SetLeader(leader != null ? leader.DriverCode : "---");
        raceHUD.SetCountdown(State == RaceState.Countdown ? CountdownRemaining : -1f);
        raceHUD.SetResults(State == RaceState.Finished ? BuildResultsText() : string.Empty);
    }

    private string BuildResultsText()
    {
        List<WaypointFollower> ranking = GetRanking();
        int count = Mathf.Min(5, ranking.Count);
        var lines = new List<string> { "Finished" };

        for (int i = 0; i < count; i++)
        {
            lines.Add("P" + (i + 1) + " " + ranking[i].DriverCode);
        }

        return string.Join("\n", lines);
    }

    private void LogFinalStandings()
    {
        Debug.Log("====== RACE FINISHED - FINAL STANDINGS ======");
        List<WaypointFollower> ranking = GetRanking();
        for (int i = 0; i < ranking.Count; i++)
        {
            Debug.Log("P" + (i + 1) + ": " + ranking[i].DriverCode + " (" + ranking[i].LapsCompleted + " laps)");
        }
    }

    private void SetState(RaceState state)
    {
        State = state;
        if (GameState.Instance != null)
        {
            GameState.Instance.CurrentRaceState = state;
        }
    }
}
