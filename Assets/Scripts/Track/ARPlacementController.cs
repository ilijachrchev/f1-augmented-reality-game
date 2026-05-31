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
    [SerializeField] private bool autoPlaceForPrototype = false;
    [SerializeField] private float autoPlaceDelay = 0.75f;

    private GameObject placedTrack;
    private float lastPlacementDiameter = 0.85f;
    private float sceneStartTime;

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
        sceneStartTime = Time.time;
        SetInstruction("Tap the screen or Place Track Here to create the test track.");
    }

    private void Update()
    {
        if (placedTrack != null)
        {
            return;
        }

        if (!TryGetTapPosition(out Vector2 tapPosition))
        {
            TryAutoPlace();
            return;
        }

        if (!TryGetPlacementPose(tapPosition, out Pose placementPose))
        {
            PlaceManuallyInFrontOfCamera();
            return;
        }

        PlaceTrack(placementPose);
    }

    public void PlaceManuallyInFrontOfCamera()
    {
        if (placedTrack != null)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            SetInstruction("Camera is not ready yet.");
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.ProjectOnPlane(camera.transform.up * -1f, Vector3.up).normalized;
        }

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }

        Vector3 position = camera.transform.position + forward * 0.9f + Vector3.down * 0.45f;
        Pose manualPose = new(position, Quaternion.LookRotation(forward, Vector3.up));
        lastPlacementDiameter = 0.75f;
        PlaceTrack(manualPose);
    }

    public void PlaceAtScreenCenter()
    {
        if (placedTrack != null)
        {
            return;
        }

        Vector2 center = new(Screen.width * 0.5f, Screen.height * 0.5f);
        if (TryGetPlacementPose(center, out Pose placementPose))
        {
            PlaceTrack(placementPose);
            return;
        }

        PlaceManuallyInFrontOfCamera();
    }

    private void TryAutoPlace()
    {
        if (!autoPlaceForPrototype || Time.time - sceneStartTime < autoPlaceDelay)
        {
            return;
        }

        PlaceManuallyInFrontOfCamera();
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

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                tapPosition = touch.position;
                return true;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            tapPosition = Mouse.current.position.ReadValue();
            return true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            tapPosition = Input.mousePosition;
            return true;
        }
#endif

        tapPosition = default;
        return false;
    }

    private bool TryGetPlacementPose(Vector2 tapPosition, out Pose placementPose)
    {
        if (raycastManager == null)
        {
            placementPose = default;
            return false;
        }

        const TrackableType placementTrackables =
            TrackableType.PlaneWithinPolygon |
            TrackableType.PlaneWithinBounds |
            TrackableType.PlaneEstimated;

        if (raycastManager.Raycast(tapPosition, Hits, placementTrackables))
        {
            ARRaycastHit hit = Hits[0];
            placementPose = AlignPoseWithCamera(hit.pose);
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

    private static Pose AlignPoseWithCamera(Pose hitPose)
    {
        var camera = Camera.main;
        Vector3 forward = camera != null
            ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized
            : Vector3.forward;

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }

        return new Pose(hitPose.position, Quaternion.LookRotation(forward, Vector3.up));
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

        GameObject crowdRoot = GameObject.Find("CrowdTestRoot");
        if (crowdRoot != null && trackData != null && trackData.trackRoot != null)
        {
            Vector3 crowdScale = new Vector3(0.2f, 0.2f, 0.2f);
            float crowdDistance = 0.6f;

            SetupCrowdSide(
                crowdRoot,
                trackData.trackRoot,
                new Vector3(0f, 0f, crowdDistance),
                Quaternion.Euler(0f, 180f, 0f),
                crowdScale
            );

            GameObject leftCrowd = Instantiate(crowdRoot, trackData.trackRoot);
            leftCrowd.name = "Crowd Left";
            SetupCrowdSide(
                leftCrowd,
                trackData.trackRoot,
                new Vector3(-crowdDistance, 0f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                crowdScale
            );

            GameObject rightCrowd = Instantiate(crowdRoot, trackData.trackRoot);
            rightCrowd.name = "Crowd Right";
            SetupCrowdSide(
                rightCrowd,
                trackData.trackRoot,
                new Vector3(crowdDistance, 0f, 0f),
                Quaternion.Euler(0f, -90f, 0f),
                crowdScale
            );

        }

        HideDetectedPlanes();
        SetInstruction("Track placed with " + trackData.waypoints.Count + " waypoints.");
    }

    private void SetupCrowdSide(
        GameObject crowdRoot,
        Transform trackRoot,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale)
    {
        crowdRoot.transform.SetParent(trackRoot, false);
        crowdRoot.transform.localPosition = localPosition;
        crowdRoot.transform.localRotation = localRotation;
        crowdRoot.transform.localScale = localScale;

        CrowdMaterialFixer fixer = crowdRoot.GetComponent<CrowdMaterialFixer>();
        if (fixer != null)
        {
            fixer.ApplyCrowdMaterialToChildren();
        }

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

    private bool HasDetectedPlanes()
    {
        if (planeManager == null)
        {
            return false;
        }

        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane != null && plane.trackingState == TrackingState.Tracking)
            {
                return true;
            }
        }

        return false;
    }

    private void SetInstruction(string message)
    {
        if (instructionLabel != null)
        {
            instructionLabel.text = message;
        }
    }

}
