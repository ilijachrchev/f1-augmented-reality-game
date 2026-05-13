using UnityEngine;


// will spawn N copies of formulas  at assigned start grid slots, and configure each one to follow waypoints
public class RaceSpawner : MonoBehaviour
{
    public GameObject carPrefab;
    public Transform[] startSlots;
    public Transform[] waypoints;
    public float baseSpeed = 2f;
    public float speedVariation = 0.3f;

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
        
    }
}
