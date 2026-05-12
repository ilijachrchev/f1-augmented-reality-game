using UnityEngine;


// step 1, create a waypoint follower script that will move an object along a series of waypoints
public class WaypointFollower : MonoBehaviour
{
    [Tooltip("The point this object will move toward.")]
    public Transform[] waypoints;

    [Tooltip("Movement speed in Unity units per second.")]
    public float speed = 2f;

    [Tooltip("How close we need to be to a waypoint before advancing to the next one.")]
    public float arriveDistance = 0.1f;

    [Tooltip("How fast the car turns toward its target direction. Higher = sharper turns, try 3-8")]
    public float turnSpeed = 5f;

    private int currentIndex = 0;

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform target = waypoints[currentIndex];

        Vector3 direction = target.position - transform.position;

        direction.y = 0;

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
            currentIndex = (currentIndex + 1) % waypoints.Length;
        }
    }

}
