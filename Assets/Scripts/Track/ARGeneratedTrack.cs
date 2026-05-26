using UnityEngine;

public class ARGeneratedTrack : MonoBehaviour
{
    public TrackData TrackData;
    public Transform[] Waypoints;
    public float RoadWidth;

    private void OnDrawGizmos()
    {
        if (Waypoints == null || Waypoints.Length == 0)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        for (int i = 0; i < Waypoints.Length; i++)
        {
            Transform current = Waypoints[i];
            Transform next = Waypoints[(i + 1) % Waypoints.Length];
            if (current == null || next == null)
            {
                continue;
            }

            Gizmos.DrawSphere(current.position, 0.01f);
            Gizmos.DrawLine(current.position, next.position);
        }

        Gizmos.color = Color.white;
        Gizmos.DrawSphere(Waypoints[0].position, 0.018f);
    }
}
