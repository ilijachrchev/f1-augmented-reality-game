using System.Collections.Generic;
using UnityEngine;

public static class ARProceduralTrackFactory
{
    private const int ControlPointCount = 10;
    private const int WaypointCount = 48;
    private const float MinRadius = 0.16f;
    private const float MaxRadius = 0.29f;
    private const float RoadWidth = 0.055f;

    public static TrackData Create(Pose pose)
    {
        var root = new GameObject("Generated AR Track");
        root.transform.SetPositionAndRotation(pose.position, pose.rotation);

        var localControlPoints = GenerateControlPoints();
        var localWaypoints = SampleClosedLoop(localControlPoints, WaypointCount);

        CreateBase(root.transform);
        CreateRoadSegments(root.transform, localWaypoints);
        CreateStartFinishLine(root.transform, localWaypoints);

        Transform[] waypointTransforms = CreateWaypointTransforms(root.transform, localWaypoints);
        var worldWaypoints = new List<Vector3>(waypointTransforms.Length);
        foreach (Transform waypoint in waypointTransforms)
        {
            worldWaypoints.Add(waypoint.position);
        }

        var trackData = new TrackData
        {
            waypoints = worldWaypoints,
            trackLength = CalculateTrackLength(worldWaypoints),
            startLine = worldWaypoints[0],
            trackRoot = root.transform
        };

        var generatedTrack = root.AddComponent<ARGeneratedTrack>();
        generatedTrack.TrackData = trackData;
        generatedTrack.Waypoints = waypointTransforms;

        Debug.Log("Generated AR track with " + worldWaypoints.Count
            + " waypoints, length " + trackData.trackLength.ToString("0.00") + "m.");

        return trackData;
    }

    private static List<Vector3> GenerateControlPoints()
    {
        var points = new List<Vector3>(ControlPointCount);
        float angleStep = Mathf.PI * 2f / ControlPointCount;

        for (int i = 0; i < ControlPointCount; i++)
        {
            float angle = i * angleStep + Random.Range(-angleStep * 0.25f, angleStep * 0.25f);
            float radius = Random.Range(MinRadius, MaxRadius);
            points.Add(new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        points.Sort((a, b) => Mathf.Atan2(a.z, a.x).CompareTo(Mathf.Atan2(b.z, b.x)));
        return points;
    }

    private static List<Vector3> SampleClosedLoop(List<Vector3> controlPoints, int sampleCount)
    {
        var samples = new List<Vector3>(sampleCount);
        int controlCount = controlPoints.Count;

        for (int i = 0; i < sampleCount; i++)
        {
            float scaledIndex = i * controlCount / (float)sampleCount;
            int pointIndex = Mathf.FloorToInt(scaledIndex);
            float t = scaledIndex - pointIndex;

            Vector3 p0 = controlPoints[(pointIndex - 1 + controlCount) % controlCount];
            Vector3 p1 = controlPoints[pointIndex % controlCount];
            Vector3 p2 = controlPoints[(pointIndex + 1) % controlCount];
            Vector3 p3 = controlPoints[(pointIndex + 2) % controlCount];

            samples.Add(CatmullRom(p0, p1, p2, p3, t));
        }

        return samples;
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            2f * p1
            + (-p0 + p2) * t
            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
            + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private static void CreateBase(Transform root)
    {
        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePlate.name = "Generated Grass Base";
        basePlate.transform.SetParent(root, false);
        basePlate.transform.localPosition = new Vector3(0f, -0.006f, 0f);
        basePlate.transform.localScale = new Vector3(0.72f, 0.012f, 0.72f);
        basePlate.GetComponent<Renderer>().material.color = new Color(0.05f, 0.32f, 0.12f);
    }

    private static void CreateRoadSegments(Transform root, List<Vector3> waypoints)
    {
        var roadParent = new GameObject("Road Segments");
        roadParent.transform.SetParent(root, false);

        for (int i = 0; i < waypoints.Count; i++)
        {
            Vector3 a = waypoints[i];
            Vector3 b = waypoints[(i + 1) % waypoints.Count];
            Vector3 delta = b - a;

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road Segment " + i;
            road.transform.SetParent(roadParent.transform, false);
            road.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.004f;
            road.transform.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            road.transform.localScale = new Vector3(RoadWidth, 0.008f, delta.magnitude + 0.01f);
            road.GetComponent<Renderer>().material.color = new Color(0.035f, 0.035f, 0.04f);
        }
    }

    private static void CreateStartFinishLine(Transform root, List<Vector3> waypoints)
    {
        Vector3 start = waypoints[0];
        Vector3 next = waypoints[1];
        Vector3 direction = (next - start).normalized;
        Vector3 acrossTrack = Vector3.Cross(Vector3.up, direction).normalized;

        var startLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startLine.name = "Start Finish Line";
        startLine.transform.SetParent(root, false);
        startLine.transform.localPosition = start + Vector3.up * 0.011f;
        startLine.transform.localRotation = Quaternion.LookRotation(acrossTrack, Vector3.up);
        startLine.transform.localScale = new Vector3(0.01f, 0.006f, RoadWidth * 1.15f);
        startLine.GetComponent<Renderer>().material.color = Color.white;
    }

    private static Transform[] CreateWaypointTransforms(Transform root, List<Vector3> waypoints)
    {
        var waypointParent = new GameObject("Waypoints");
        waypointParent.transform.SetParent(root, false);

        var transforms = new Transform[waypoints.Count];
        for (int i = 0; i < waypoints.Count; i++)
        {
            var waypoint = new GameObject("WP_" + i.ToString("00")).transform;
            waypoint.SetParent(waypointParent.transform, false);
            waypoint.localPosition = waypoints[i];
            transforms[i] = waypoint;
        }

        return transforms;
    }

    private static float CalculateTrackLength(List<Vector3> waypoints)
    {
        float length = 0f;
        for (int i = 0; i < waypoints.Count; i++)
        {
            length += Vector3.Distance(waypoints[i], waypoints[(i + 1) % waypoints.Count]);
        }

        return length;
    }
}
