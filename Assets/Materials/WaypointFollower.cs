using UnityEngine;


// step 1, create a waypoint follower script that will move an object along a series of waypoints
public class WaypointFollower : MonoBehaviour
{
    [Tooltip("The point this object will move toward.")]
    public Transform target;

    [Tooltip("Movement speed in Unity units per second.")]
    public float speed = 2f;

    private void Update()
    {
        if (target == null) return;

        // move from cur pos to the target
        transform.position = Vector3.MoveTowards(
            transform.position,
            target.position,
            speed * Time.deltaTime
        );
    }

}
