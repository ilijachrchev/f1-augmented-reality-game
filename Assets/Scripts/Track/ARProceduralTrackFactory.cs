using System.Collections.Generic;
using UnityEngine;

public static class ARProceduralTrackFactory
{
    private const int ControlPointCount = 10;
    private const int WaypointCount = 96;
    private const float DefaultTrackDiameter = 0.85f;
    private const float MinTrackDiameter = 0.55f;
    private const float MaxTrackDiameter = 1.2f;
    private const float RoadWidthRatio = 0.12f;

    public static TrackData Create(Pose pose, float requestedDiameter = DefaultTrackDiameter)
    {
        float trackDiameter = Mathf.Clamp(requestedDiameter, MinTrackDiameter, MaxTrackDiameter);
        float minRadius = trackDiameter * 0.23f;
        float maxRadius = trackDiameter * 0.42f;
        float roadWidth = trackDiameter * RoadWidthRatio;

        var root = new GameObject("Generated AR Track");
        root.transform.SetPositionAndRotation(pose.position, pose.rotation);

        var localControlPoints = GenerateControlPoints(minRadius, maxRadius);
        var localWaypoints = SampleClosedLoop(localControlPoints, WaypointCount);

        CreateBase(root.transform, trackDiameter);
        CreateRoadMesh(root.transform, localWaypoints, roadWidth);
        CreateCurbs(root.transform, localWaypoints, roadWidth);
        CreateBarrierRails(root.transform, localWaypoints, roadWidth);
        CreateStartFinishLine(root.transform, localWaypoints, roadWidth);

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
        generatedTrack.RoadWidth = roadWidth;

        Debug.Log("Generated AR track with " + worldWaypoints.Count
            + " waypoints, diameter " + trackDiameter.ToString("0.00")
            + "m, length " + trackData.trackLength.ToString("0.00") + "m.");

        return trackData;
    }

    private static List<Vector3> GenerateControlPoints(float minRadius, float maxRadius)
    {
        var points = new List<Vector3>(ControlPointCount);
        float angleStep = Mathf.PI * 2f / ControlPointCount;

        for (int i = 0; i < ControlPointCount; i++)
        {
            float angle = i * angleStep + Random.Range(-angleStep * 0.25f, angleStep * 0.25f);
            float radius = Random.Range(minRadius, maxRadius);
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

    private static void CreateBase(Transform root, float trackDiameter)
    {
        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePlate.name = "Generated Grass Base";
        basePlate.transform.SetParent(root, false);
        basePlate.transform.localPosition = new Vector3(0f, -0.006f, 0f);
        float baseSize = trackDiameter * 1.1f;
        basePlate.transform.localScale = new Vector3(baseSize, 0.012f, baseSize);
        basePlate.GetComponent<Renderer>().material.color = new Color(0.05f, 0.32f, 0.12f);
    }

    private static void CreateRoadMesh(Transform root, List<Vector3> waypoints, float roadWidth)
    {
        var roadObject = new GameObject("Road Mesh");
        roadObject.transform.SetParent(root, false);

        int count = waypoints.Count;
        var vertices = new Vector3[count * 2];
        var triangles = new int[count * 6];
        var uvs = new Vector2[count * 2];

        for (int i = 0; i < count; i++)
        {
            Vector3 previous = waypoints[(i - 1 + count) % count];
            Vector3 current = waypoints[i];
            Vector3 next = waypoints[(i + 1) % count];
            Vector3 tangent = (next - previous).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

            vertices[i * 2] = current - side * (roadWidth * 0.5f) + Vector3.up * 0.004f;
            vertices[i * 2 + 1] = current + side * (roadWidth * 0.5f) + Vector3.up * 0.004f;
            uvs[i * 2] = new Vector2(0f, i / (float)count);
            uvs[i * 2 + 1] = new Vector2(1f, i / (float)count);

            int nextIndex = (i + 1) % count;
            int triangleIndex = i * 6;
            triangles[triangleIndex] = i * 2;
            triangles[triangleIndex + 1] = nextIndex * 2;
            triangles[triangleIndex + 2] = i * 2 + 1;
            triangles[triangleIndex + 3] = i * 2 + 1;
            triangles[triangleIndex + 4] = nextIndex * 2;
            triangles[triangleIndex + 5] = nextIndex * 2 + 1;
        }

        var mesh = new Mesh
        {
            name = "Generated AR Road Mesh",
            vertices = vertices,
            triangles = triangles,
            uv = uvs
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        roadObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        roadObject.AddComponent<MeshRenderer>().sharedMaterial = CreateRoadMaterial();
    }

    private static Material CreateRoadMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        var material = new Material(shader);
        material.color = new Color(0.035f, 0.035f, 0.04f);
        return material;
    }

    private static void CreateCurbs(Transform root, List<Vector3> waypoints, float roadWidth)
    {
        float curbWidth = roadWidth * 0.14f;
        float innerOffset = roadWidth * 0.5f;
        float outerOffset = innerOffset + curbWidth;

        CreateAlternatingStripMesh(
            root,
            waypoints,
            "Outer Curbs",
            innerOffset,
            outerOffset,
            0.009f,
            CreateColorMaterial(new Color(0.85f, 0.05f, 0.04f)),
            CreateColorMaterial(Color.white));

        CreateAlternatingStripMesh(
            root,
            waypoints,
            "Inner Curbs",
            -outerOffset,
            -innerOffset,
            0.009f,
            CreateColorMaterial(Color.white),
            CreateColorMaterial(new Color(0.85f, 0.05f, 0.04f)));
    }

    private static void CreateBarrierRails(Transform root, List<Vector3> waypoints, float roadWidth)
    {
        float curbWidth = roadWidth * 0.14f;
        float barrierGap = roadWidth * 0.1f;
        float barrierWidth = roadWidth * 0.08f;
        float innerOffset = roadWidth * 0.5f + curbWidth + barrierGap;
        float outerOffset = innerOffset + barrierWidth;

        Material barrierMaterial = CreateColorMaterial(new Color(0.72f, 0.74f, 0.76f));
        CreateStripMesh(root, waypoints, "Outer Barrier Rail", innerOffset, outerOffset, 0.025f, barrierMaterial);
        CreateStripMesh(root, waypoints, "Inner Barrier Rail", -outerOffset, -innerOffset, 0.025f, barrierMaterial);
    }

    private static void CreateStripMesh(
        Transform root,
        List<Vector3> waypoints,
        string objectName,
        float leftOffset,
        float rightOffset,
        float height,
        Material material)
    {
        Mesh mesh = BuildStripMesh(waypoints, leftOffset, rightOffset, height, out _);
        var meshObject = new GameObject(objectName);
        meshObject.transform.SetParent(root, false);
        meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        meshObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void CreateAlternatingStripMesh(
        Transform root,
        List<Vector3> waypoints,
        string objectName,
        float leftOffset,
        float rightOffset,
        float height,
        Material firstMaterial,
        Material secondMaterial)
    {
        Mesh mesh = BuildStripMesh(waypoints, leftOffset, rightOffset, height, out int[] segmentStarts);
        var firstTriangles = new List<int>();
        var secondTriangles = new List<int>();

        for (int i = 0; i < segmentStarts.Length; i++)
        {
            List<int> target = i % 2 == 0 ? firstTriangles : secondTriangles;
            int start = segmentStarts[i];
            for (int t = 0; t < 6; t++)
            {
                target.Add(mesh.triangles[start + t]);
            }
        }

        mesh.subMeshCount = 2;
        mesh.SetTriangles(firstTriangles, 0);
        mesh.SetTriangles(secondTriangles, 1);

        var meshObject = new GameObject(objectName);
        meshObject.transform.SetParent(root, false);
        meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        meshObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { firstMaterial, secondMaterial };
    }

    private static Mesh BuildStripMesh(
        List<Vector3> waypoints,
        float leftOffset,
        float rightOffset,
        float height,
        out int[] segmentStarts)
    {
        int count = waypoints.Count;
        var vertices = new Vector3[count * 2];
        var triangles = new int[count * 6];
        var uvs = new Vector2[count * 2];
        segmentStarts = new int[count];

        for (int i = 0; i < count; i++)
        {
            Vector3 previous = waypoints[(i - 1 + count) % count];
            Vector3 current = waypoints[i];
            Vector3 next = waypoints[(i + 1) % count];
            Vector3 tangent = (next - previous).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

            vertices[i * 2] = current + side * leftOffset + Vector3.up * height;
            vertices[i * 2 + 1] = current + side * rightOffset + Vector3.up * height;
            uvs[i * 2] = new Vector2(0f, i / (float)count);
            uvs[i * 2 + 1] = new Vector2(1f, i / (float)count);

            int nextIndex = (i + 1) % count;
            int triangleIndex = i * 6;
            segmentStarts[i] = triangleIndex;
            triangles[triangleIndex] = i * 2;
            triangles[triangleIndex + 1] = nextIndex * 2;
            triangles[triangleIndex + 2] = i * 2 + 1;
            triangles[triangleIndex + 3] = i * 2 + 1;
            triangles[triangleIndex + 4] = nextIndex * 2;
            triangles[triangleIndex + 5] = nextIndex * 2 + 1;
        }

        var mesh = new Mesh
        {
            name = "Generated " + count + " Point Strip Mesh",
            vertices = vertices,
            triangles = triangles,
            uv = uvs
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material CreateColorMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        var material = new Material(shader);
        material.color = color;
        return material;
    }

    private static void CreateStartFinishLine(Transform root, List<Vector3> waypoints, float roadWidth)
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
        startLine.transform.localScale = new Vector3(0.01f, 0.006f, roadWidth * 1.15f);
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
