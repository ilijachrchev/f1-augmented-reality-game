using UnityEngine;


// step 1, create a waypoint follower script that will move an object along a series of waypoints
public class WaypointFollower : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 2f;
    public float arriveDistance = 0.1f;
    public float turnSpeed = 5f;   
    public float overtakeLateralOffset = 0f;
    public float overtakeSpeedBoost = 1.25f;
    public float overtakeMaxDuration = 2.5f;
    public float overtakeBlendSpeed = 3f;
    
    public DriverData Driver { get; private set; }
    public TeamData Team { get; private set; }
    public string DriverCode => Driver != null ? Driver.driverId.ToUpperInvariant() : gameObject.name;

    private int currentIndex = 0;
    private float distanceToCurrentWaypoint = 0f;
    private WaypointFollower overtakeTarget;  
    private float overtakeTimer;              
    private int overtakeSide;                 
    private float currentLateralOffset;
    private float rideHeightOffset;
    private bool hasCrossedStartLine = false;
    private float finishedSpeed;


    public int targetLaps = 5;

    public int dnfLap = -1;
    public bool DidNotFinish {get; private set; } = false;
    public bool IsFinished { get; private set; } = false;
    public int FinishPosition { get; private set; } = 0;
    public int CurrentWaypointIndex => currentIndex;
    public float DistanceToCurrentWaypoint => distanceToCurrentWaypoint;

    public int LapsCompleted { get; private set; } = 0;
    public bool isStopped = false;

    public float TrackProgress
    {
        get
        {
            if (waypoints == null || waypoints.Length == 0) return 0f;
            if (!hasCrossedStartLine && currentIndex == 0) return 0f;

            int waypointCount = waypoints.Length;
            int previousIndex = (currentIndex - 1 + waypointCount) % waypointCount;
            int completedSegments = previousIndex;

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

            return (LapsCompleted * waypointCount) + completedSegments + fraction;
        }
    }

    public void Configure(Transform[] raceWaypoints, DriverData driver, TeamData team, int laps, float carSpeed)
    {
        waypoints = raceWaypoints;
        Driver = driver;
        Team = team;
        targetLaps = laps;
        speed = carSpeed;
        finishedSpeed = carSpeed * 0.2f;
        LapsCompleted = 0;
        currentIndex = 0;
        DidNotFinish = false;
        IsFinished = false;
        FinishPosition = 0;
        dnfLap = -1;
        isStopped = true;
        overtakeTarget = null;
        overtakeTimer = 0f;
        overtakeLateralOffset = 0f;
        currentLateralOffset = 0f;
        rideHeightOffset = waypoints != null && waypoints.Length > 0
            ? transform.position.y - waypoints[0].position.y
            : 0f;
        hasCrossedStartLine = false;

        ApplyTeamColor();
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        LockToPathHeight();
        if (isStopped) return;

        Transform target = waypoints[currentIndex];
        float desiredLateralOffset = 0f;
        float speedMultiplier = 1f;

        if (IsOvertaking)
        {
            overtakeTimer -= Time.deltaTime;
            bool clearlyPast = overtakeTarget != null
                && TrackProgress > overtakeTarget.TrackProgress + 0.5f;

            if (overtakeTimer <= desiredLateralOffset || clearlyPast || overtakeTarget == null)
            {
                overtakeTarget = null;
            }
            else
            {
                desiredLateralOffset = overtakeSide * overtakeLateralOffset;
                speedMultiplier = overtakeSpeedBoost;
            }
        }

        currentLateralOffset = Mathf.Lerp(
            currentLateralOffset,
            desiredLateralOffset,
            overtakeBlendSpeed * Time.deltaTime
        );

        Vector3 directionToTarget = target.position - transform.position;
        directionToTarget.y = 0f;

        Vector3 lateralAxis = Vector3.right;
        if (directionToTarget.sqrMagnitude > 0.001f)
        {
            lateralAxis = Vector3.Cross(Vector3.up, directionToTarget.normalized);
        }
        Vector3 aimPoint = target.position + lateralAxis * currentLateralOffset;
        aimPoint.y = target.position.y + rideHeightOffset;

        Vector3 directionToAim = aimPoint - transform.position;
        directionToAim.y = 0f;
        if (directionToAim.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToAim);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            aimPoint,
            speed * speedMultiplier * Time.deltaTime
        );
        LockToPathHeight(aimPoint.y);

        distanceToCurrentWaypoint = Vector3.Distance(transform.position, aimPoint);


        if (distanceToCurrentWaypoint < arriveDistance)
        {
            int nextIndex = (currentIndex + 1) % waypoints.Length;

            if (currentIndex == 0)
            {
                if (!hasCrossedStartLine)
                {
                    hasCrossedStartLine = true;
                }
                else
                {
                    if (!IsFinished)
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
                            IsFinished = true;
                            speed = finishedSpeed;
                            Debug.Log(gameObject.name + " has finished the race");
                        }
                    }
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

    public void BeginOvertake(WaypointFollower target)
    {
        if (target == null || target == this) return;
        if (IsOvertaking) return;
            

        overtakeTarget = target;
        overtakeTimer = overtakeMaxDuration;
        overtakeSide = Random.value < 0.5f ? -1 : 1;
    }

    public bool IsOvertaking => overtakeTarget != null;

    private void LockToPathHeight()
    {
        Transform target = waypoints[currentIndex];
        LockToPathHeight(target.position.y + rideHeightOffset);
    }

    private void LockToPathHeight(float y)
    {
        transform.position = new Vector3(transform.position.x, y, transform.position.z);
    }

    public void SetFinishPosition(int position)
    {
        if (FinishPosition > 0 || DidNotFinish)
        {
            return;
        }

        FinishPosition = position;
    }
}
