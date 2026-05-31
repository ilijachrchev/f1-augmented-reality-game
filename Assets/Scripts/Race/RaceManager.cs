using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RaceManager : MonoBehaviour
{
    public GameObject carPrefab;
    [SerializeField] private GameObject carVisualPrefab;
    [SerializeField] private Vector3 carVisualLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 carVisualLocalEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 carVisualLocalScale = Vector3.one;
    public Transform[] startSlots;
    public Transform[] waypoints;
    public float baseSpeed = 0.55f;
    public float speedVariation = 0.12f;
    public int targetLaps = 5;
    public int carCount = 8;
    public float countdownDuration = 3f;
    public Vector3 primitiveCarScale = new(0.018f, 0.012f, 0.038f);
    public RaceHUD raceHUD;
    [SerializeField] private FinalLeaderboardUI finalLeaderboardUI;

    public RaceState State { get; private set; } = RaceState.PreRace;
    public float CountdownRemaining { get; private set; }

    private readonly List<WaypointFollower> cars = new();
    private readonly List<WaypointFollower> finishOrder = new();
    private bool resultsLogged = false;
    private int lastWholeSecondLogged = -1;
    private bool racePrepared = false;
    private GameObject generatedRoot;
    private bool carVisualAttachLogged = false;

    public float dnfChanceMultiplier = 0.4f;

    private void Start()
    {
        DataLoader.EnsureLoaded();
        EnsureGameState();
        EnsureSceneReferences();
        TryPrepareRace();
    }

    private void Update()
    {
        if (!racePrepared)
        {
            TryPrepareRace();
            UpdatePlacementHud();
            return;
        }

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

        if (finalLeaderboardUI == null)
        {
            finalLeaderboardUI = FindFirstObjectByType<FinalLeaderboardUI>();
        }

        var markerManager = FindFirstObjectByType<RaceCarMarkerManager>();
        if (markerManager == null)
        {
            markerManager = gameObject.AddComponent<RaceCarMarkerManager>();
        }

        if (markerManager.raceManager == null)
        {
            markerManager.raceManager = this;
        }
    }

    private bool TryPrepareRace()
    {
        if (racePrepared)
        {
            return true;
        }

        if (TryUsePlacedTrack())
        {
            PrepareRace();
            return true;
        }

        if (ShouldWaitForPlacedTrack())
        {
            SetState(RaceState.PreRace);
            return false;
        }

        if (waypoints == null || waypoints.Length == 0 || startSlots == null || startSlots.Length < carCount)
        {
            GenerateEditorRaceLayout();
        }

        PrepareRace();
        return true;
    }

    private bool ShouldWaitForPlacedTrack()
    {
        return SceneManager.GetActiveScene().name == "RaceScene";
    }

    private bool TryUsePlacedTrack()
    {
        TrackData placedTrack = GameState.Instance != null ? GameState.Instance.PlacedTrack : null;
        if (placedTrack == null || placedTrack.trackRoot == null)
        {
            return false;
        }

        Vector3[] placedWaypointPositions = GetPlacedTrackWaypointPositions(placedTrack);
        if (placedWaypointPositions == null || placedWaypointPositions.Length < 2)
        {
            return false;
        }

        float roadWidth = GetPlacedTrackRoadWidth(placedTrack.trackRoot);
        float pathHeightOffset = GetRacePathHeightOffset();
        waypoints = CreateElevatedRaceWaypoints(placedTrack.trackRoot, placedWaypointPositions, pathHeightOffset);
        startSlots = CreateStartSlotsFromWaypoints(placedTrack.trackRoot, waypoints, roadWidth, pathHeightOffset);
        Debug.Log("RaceManager using AR placed track with " + waypoints.Length + " waypoints.");
        return true;
    }

    private float GetPlacedTrackRoadWidth(Transform trackRoot)
    {
        var generatedTrack = trackRoot.GetComponent<ARGeneratedTrack>();
        if (generatedTrack != null && generatedTrack.RoadWidth > 0f)
        {
            return generatedTrack.RoadWidth;
        }

        return 0.075f;
    }

    private float GetRacePathHeightOffset()
    {
        return 0.04f;
    }

    private Vector3[] GetPlacedTrackWaypointPositions(TrackData placedTrack)
    {
        var generatedTrack = placedTrack.trackRoot.GetComponent<ARGeneratedTrack>();
        if (generatedTrack != null && generatedTrack.Waypoints != null && generatedTrack.Waypoints.Length > 0)
        {
            var positions = new Vector3[generatedTrack.Waypoints.Length];
            for (int i = 0; i < generatedTrack.Waypoints.Length; i++)
            {
                positions[i] = generatedTrack.Waypoints[i].position;
            }

            return positions;
        }

        if (placedTrack.waypoints == null || placedTrack.waypoints.Count == 0)
        {
            return null;
        }

        return placedTrack.waypoints.ToArray();
    }

    private Transform[] CreateElevatedRaceWaypoints(
        Transform trackRoot,
        Vector3[] waypointPositions,
        float heightOffset)
    {
        Transform existingWaypoints = trackRoot.Find("Race Waypoints");
        if (existingWaypoints != null)
        {
            Destroy(existingWaypoints.gameObject);
        }

        var waypointParent = new GameObject("Race Waypoints");
        waypointParent.transform.SetParent(trackRoot, true);

        var placedWaypoints = new Transform[waypointPositions.Length];
        float flatY = waypointPositions[0].y + heightOffset;
        for (int i = 0; i < waypointPositions.Length; i++)
        {
            var waypoint = new GameObject("Race_WP_" + i.ToString("00")).transform;
            waypoint.SetParent(waypointParent.transform, true);
            waypoint.position = new Vector3(waypointPositions[i].x, flatY, waypointPositions[i].z);
            placedWaypoints[i] = waypoint;
        }

        return placedWaypoints;
    }

    private Transform[] CreateStartSlotsFromWaypoints(
        Transform trackRoot,
        Transform[] trackWaypoints,
        float roadWidth,
        float heightOffset)
    {
        Transform existingGrid = trackRoot.Find("Race Start Grid");
        if (existingGrid != null)
        {
            Destroy(existingGrid.gameObject);
        }

        var gridParent = new GameObject("Race Start Grid");
        gridParent.transform.SetParent(trackRoot, true);

        var slots = new Transform[carCount];
        Vector3 start = trackWaypoints[0].position;
        Vector3 next = trackWaypoints[1].position;
        Vector3 forward = Vector3.ProjectOnPlane(next - start, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = trackRoot.forward;
        }

        Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized;
        float laneOffset = roadWidth * 0.22f;
        float rowSpacing = primitiveCarScale.z * 0.85f;
        float gridBackOffset = primitiveCarScale.z * 0.9f;

        for (int i = 0; i < carCount; i++)
        {
            int row = i / 2;
            int column = i % 2;
            var slot = new GameObject("Slot_" + i).transform;
            slot.SetParent(gridParent.transform, true);
            slot.position = start
                - forward * (gridBackOffset + row * rowSpacing)
                + lateral * (column == 0 ? -laneOffset : laneOffset);
            slot.rotation = Quaternion.LookRotation(forward, Vector3.up);
            slots[i] = slot;
        }

        return slots;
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
        racePrepared = true;
        cars.Clear();
        finishOrder.Clear();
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
        bool usingPrimitiveCar = carPrefab == null;
        GameObject car = carPrefab != null
            ? Instantiate(carPrefab, slot.position, slot.rotation)
            : CreatePrimitiveCar(slot.position, slot.rotation);

        DriverData driver = GetDriverForGridPosition(index);
        TeamData team = GetTeamForDriver(driver);
        car.name = driver != null ? "Car_" + driver.driverId.ToUpperInvariant() : "Car_" + index;
        ApplyCarMaterial(car, team, index);
        AttachCarVisual(car, usingPrimitiveCar);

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
        car.transform.localScale = primitiveCarScale;
        return car;
    }

    private void AttachCarVisual(GameObject car, bool hideRootMesh)
    {
        if (car == null || carVisualPrefab == null)
        {
            return;
        }

        if (hideRootMesh && car.TryGetComponent(out MeshRenderer rootRenderer))
        {
            rootRenderer.enabled = false;
        }

        GameObject visual = Instantiate(carVisualPrefab, car.transform);
        visual.transform.localPosition = carVisualLocalPosition;
        visual.transform.localRotation = Quaternion.Euler(carVisualLocalEulerAngles);
        visual.transform.localScale = carVisualLocalScale;

        if (!carVisualAttachLogged)
        {
            Debug.Log("Attached car visual prefab '" + carVisualPrefab.name + "' to spawned race cars.");
            carVisualAttachLogged = true;
        }
    }

    private static void ApplyCarMaterial(GameObject car, TeamData team, int index)
    {
        if (car == null)
        {
            return;
        }

        Color carColor = GetTeamColor(team, index);
        foreach (Renderer renderer in car.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterial = CreateRuntimeColorMaterial(carColor);
        }
    }

    private static Color GetTeamColor(TeamData team, int index)
    {
        if (team != null
            && !string.IsNullOrWhiteSpace(team.colorHex)
            && ColorUtility.TryParseHtmlString(team.colorHex, out Color teamColor))
        {
            return teamColor;
        }

        Color[] fallbackColors =
        {
            new(0.9f, 0.05f, 0.05f),
            new(0.1f, 0.35f, 1f),
            new(1f, 0.75f, 0.05f),
            new(0.05f, 0.85f, 0.35f)
        };

        return fallbackColors[Mathf.Abs(index) % fallbackColors.Length];
    }

    private static Material CreateRuntimeColorMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        var material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        material.color = color;
        return material;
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

        UpdateFinishOrder();

        if (IsRaceComplete())
        {
            LogFinalStandings();
            ShowFinalLeaderboard();
            resultsLogged = true;
            SetState(RaceState.Finished);
        }
    }

    private void UpdateFinishOrder()
    {
        foreach (WaypointFollower car in cars)
        {
            if (car.IsFinished && car.FinishPosition == 0 && !car.DidNotFinish)
            {
                finishOrder.Add(car);
                car.SetFinishPosition(finishOrder.Count);
                Debug.Log(car.name + " locked P" + car.FinishPosition);
            }
        }
    }

    private bool IsRaceComplete()
    {
        if (cars.Count == 0)
        {
            return false;
        }

        foreach (WaypointFollower car in cars)
        {
            if (!car.IsFinished && !car.DidNotFinish)
            {
                return false;
            }
        }

        return true;
    }

    public List<WaypointFollower> GetRanking()
    {
        List<WaypointFollower> sorted = new(cars);
        sorted.Sort((a, b) =>
        {
            int aGroup = GetRankingGroup(a);
            int bGroup = GetRankingGroup(b);

            if (aGroup != bGroup)
            {
                return aGroup.CompareTo(bGroup);
            }

            if (a.IsFinished && b.IsFinished)
            {
                return a.FinishPosition.CompareTo(b.FinishPosition);
            }

            return b.TrackProgress.CompareTo(a.TrackProgress);
        });
        return sorted;
    }

    private int GetRankingGroup(WaypointFollower car)
    {
        if (car.IsFinished)
        {
            return 0;
        }

        if (!car.DidNotFinish)
        {
            return 1;
        }

        return 2;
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

    private void UpdatePlacementHud()
    {
        if (raceHUD == null)
        {
            return;
        }

        raceHUD.SetPlacementInfo();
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

    private void ShowFinalLeaderboard()
    {
        if (finalLeaderboardUI == null)
        {
            finalLeaderboardUI = FindFirstObjectByType<FinalLeaderboardUI>();
        }

        if (finalLeaderboardUI == null)
        {
            return;
        }

        List<WaypointFollower> ranking = GetRanking();
        var driverNames = new List<string>(ranking.Count);
        foreach (WaypointFollower car in ranking)
        {
            if (car == null)
            {
                continue;
            }

            string driverName = car.Driver != null && !string.IsNullOrWhiteSpace(car.Driver.fullName)
                ? car.Driver.fullName
                : car.DriverCode;

            if (string.IsNullOrWhiteSpace(driverName))
            {
                driverName = car.gameObject.name;
            }

            driverNames.Add(driverName);
        }

        finalLeaderboardUI.Show(driverNames);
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
