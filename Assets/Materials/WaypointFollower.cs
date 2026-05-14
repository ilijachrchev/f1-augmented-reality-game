using UnityEngine;


// step 1, create a waypoint follower script that will move an object along a series of waypoints
public class WaypointFollower : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 2f;
    public float arriveDistance = 0.1f;
    public float turnSpeed = 5f;
    private int currentIndex = 0;


    public int targetLaps = 5;
    public int CurrentWaypointIndex => currentIndex;

    public int LapsCompleted { get; private set; } = 0;
    public bool isStopped = false;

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

        float distance = Vector3.Distance(transform.position, target.position);
        if (distance < arriveDistance)
        {
            int nextIndex = (currentIndex + 1) % waypoints.Length;

            if (nextIndex == 0)
            {
                LapsCompleted++;
                Debug.Log(gameObject.name + " completed lap " + LapsCompleted);

                if (LapsCompleted >= targetLaps)
                {
                    isStopped = true;
                    Debug.Log(gameObject.name + " has finished the race");
                }
            }
            currentIndex = nextIndex;
        }
    }

}
