using UnityEngine;


// step 1, create a waypoint follower script that will move an object along a series of waypoints
public class WaypointFollower : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 2f;
    public float arriveDistance = 0.1f;
    public float turnSpeed = 5f;
    public DriverData Driver { get; private set; }
    public TeamData Team { get; private set; }
    public string DriverCode => Driver != null ? Driver.driverId.ToUpperInvariant() : gameObject.name;

    private int currentIndex = 0;
    private float distanceToCurrentWaypoint = 0f;


    public int targetLaps = 5;

    public int dnfLap = -1;
    public bool DidNotFinish {get; private set; } = false;
    public int CurrentWaypointIndex => currentIndex;
    public float DistanceToCurrentWaypoint => distanceToCurrentWaypoint;

    public int LapsCompleted { get; private set; } = 0;
    public bool isStopped = false;

    public float TrackProgress
    {
        get
        {
            if (waypoints == null || waypoints.Length == 0) return 0f;

            int waypointCount = waypoints.Length;
            int previousIndex = (currentIndex - 1 + waypointCount) % waypointCount;

            float segmentLength = Vector3.Distance(
                waypoints[previousIndex].position,
                waypoints[currentIndex].position
            );

            float fraction = 0f;
            if (segmentLength > 0.001f)
            { 
                fraction = 1f - (distanceToCurrentWaypoint / segmentLength);
                fraction = Mathf.Clamp01(fraction);
            }
            return (LapsCompleted * waypointCount) + currentIndex + fraction;
        }
    }

    public void Configure(Transform[] raceWaypoints, DriverData driver, TeamData team, int laps, float carSpeed)
    {
        waypoints = raceWaypoints;
        Driver = driver;
        Team = team;
        targetLaps = laps;
        speed = carSpeed;
        LapsCompleted = 0;
        currentIndex = 0;
        DidNotFinish = false;
        dnfLap = -1;
        isStopped = true;

        ApplyTeamColor();
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (isStopped) return;

        Transform target = waypoints[currentIndex];

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }

        // move from cur pos to the target
        transform.position = Vector3.MoveTowards(
            transform.position,
            target.position,
            speed * Time.deltaTime
        );

        distanceToCurrentWaypoint = Vector3.Distance(transform.position, target.position);
        if (distanceToCurrentWaypoint < arriveDistance)
        {
            int nextIndex = (currentIndex + 1) % waypoints.Length;

            if (nextIndex == 0)
            {
                LapsCompleted++;
                Debug.Log(gameObject.name + " completed lap " + LapsCompleted);

                if (dnfLap >= 0 && LapsCompleted == dnfLap) {
                    isStopped = true;
                    DidNotFinish = true;
                    Debug.Log(gameObject.name + " DNF on lap " + LapsCompleted + " (mechanical failure)");
                }
                else if (LapsCompleted >= targetLaps)
                {
                    isStopped = true;
                    Debug.Log(gameObject.name + " has finished the race");
                }
            }
            currentIndex = nextIndex;
        }
    }

    private void ApplyTeamColor()
    {
        if (Team == null || string.IsNullOrEmpty(Team.colorHex))
        {
            return;
        }

        if (!ColorUtility.TryParseHtmlString(Team.colorHex, out Color teamColor))
        {
            return;
        }

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            renderer.material.color = teamColor;
        }
    }
}
