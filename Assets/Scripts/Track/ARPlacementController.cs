using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARPlacementController : MonoBehaviour
{
    private static readonly List<ARRaycastHit> Hits = new();

    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private GameObject placeholderTrackPrefab;
    [SerializeField] private UnityEngine.UI.Text instructionLabel;

    private GameObject placedTrack;
    private float lastPlacementDiameter = 0.85f;

    public void Configure(
        ARRaycastManager arRaycastManager,
        ARPlaneManager arPlaneManager,
        GameObject trackPrefab,
        UnityEngine.UI.Text scanInstructionLabel)
    {
        raycastManager = arRaycastManager;
        planeManager = arPlaneManager;
        placeholderTrackPrefab = trackPrefab;
        instructionLabel = scanInstructionLabel;
    }

    private void Awake()
    {
        if (raycastManager == null)
        {
            raycastManager = GetComponent<ARRaycastManager>();
        }

        if (planeManager == null)
        {
            planeManager = GetComponent<ARPlaneManager>();
        }
    }

    private void Start()
    {
        SetInstruction("Move your phone slowly to scan a flat surface.");
    }

    private void Update()
    {
        if (placedTrack != null || raycastManager == null)
        {
            return;
        }

        if (!TryGetTapPosition(out Vector2 tapPosition))
        {
            return;
        }

        if (!TryGetPlacementPose(tapPosition, out Pose placementPose))
        {
            SetInstruction("No surface found there. Move around slowly, then tap a flat surface.");
            return;
        }

        PlaceTrack(placementPose);
    }

    private static bool TryGetTapPosition(out Vector2 tapPosition)
    {
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                tapPosition = touch.position.ReadValue();
                return true;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            tapPosition = Mouse.current.position.ReadValue();
            return true;
        }

        tapPosition = default;
        return false;
    }

    private bool TryGetPlacementPose(Vector2 tapPosition, out Pose placementPose)
    {
        if (raycastManager.Raycast(tapPosition, Hits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit hit = Hits[0];
            placementPose = hit.pose;
            lastPlacementDiameter = EstimateTrackDiameter(hit);
            return true;
        }

#if UNITY_EDITOR
        var camera = Camera.main;
        if (camera != null)
        {
            var ray = camera.ScreenPointToRay(tapPosition);
            if (Physics.Raycast(ray, out RaycastHit hit) && hit.normal.y > 0.75f)
            {
                var cameraForward = Vector3.ProjectOnPlane(camera.transform.forward, hit.normal).normalized;
                if (cameraForward.sqrMagnitude < 0.01f)
                {
                    cameraForward = Vector3.forward;
                }

                placementPose = new Pose(
                    hit.point,
                    Quaternion.LookRotation(cameraForward, hit.normal));
                lastPlacementDiameter = 0.85f;
                return true;
            }
        }
#endif

        placementPose = default;
        return false;
    }

    private void PlaceTrack(Pose pose)
    {
        TrackData trackData;
        if (placeholderTrackPrefab != null)
        {
            placedTrack = Instantiate(placeholderTrackPrefab, pose.position, pose.rotation);
            placedTrack.name = "Placed Track Prefab";
            trackData = new TrackData
            {
                waypoints = new List<Vector3>(),
                trackLength = 0f,
                startLine = pose.position,
                trackRoot = placedTrack.transform
            };
        }
        else
        {
            trackData = ARProceduralTrackFactory.Create(pose, lastPlacementDiameter);
            placedTrack = trackData.trackRoot.gameObject;
        }

        EnsureGameState();
        if (GameState.Instance != null)
        {
            GameState.Instance.PlacedTrack = trackData;
        }

        HideDetectedPlanes();
        SetInstruction("Track placed with " + trackData.waypoints.Count + " waypoints.");
    }

    private float EstimateTrackDiameter(ARRaycastHit hit)
    {
        if (planeManager == null)
        {
            return lastPlacementDiameter;
        }

        ARPlane plane = planeManager.GetPlane(hit.trackableId);
        if (plane == null)
        {
            return lastPlacementDiameter;
        }

        float availableDiameter = Mathf.Min(plane.size.x, plane.size.y) * 0.75f;
        return Mathf.Clamp(availableDiameter, 0.55f, 1.2f);
    }

    private static void EnsureGameState()
    {
        if (GameState.Instance != null)
        {
            return;
        }

        var stateObject = new GameObject("GameState");
        stateObject.AddComponent<GameState>();
    }

    private void HideDetectedPlanes()
    {
        if (planeManager == null)
        {
            return;
        }

        planeManager.enabled = false;

        foreach (var plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(false);
        }
    }

    private void SetInstruction(string message)
    {
        if (instructionLabel != null)
        {
            instructionLabel.text = message;
        }
    }
}
