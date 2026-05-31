using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class ARSceneBootstrap
{
    private const float ARCameraNearClipPlane = 0.03f;
    private static int s_LastResetSceneHandle = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureStepTwoARScene()
    {
        if (SceneManager.GetActiveScene().name != "RaceScene")
        {
            return;
        }

        ResetRacePlacementState(SceneManager.GetActiveScene());

        var session = Object.FindFirstObjectByType<ARSession>();
        if (session == null)
        {
            var sessionObject = new GameObject("AR Session");
            session = sessionObject.AddComponent<ARSession>();
        }

        if (session.GetComponent<ARInputManager>() == null)
        {
            session.gameObject.AddComponent<ARInputManager>();
        }

        var origin = Object.FindFirstObjectByType<XROrigin>();
        if (origin == null)
        {
            origin = CreateXROrigin();
        }

        ConfigureARCamera();

        var planeManager = origin.GetComponent<ARPlaneManager>();
        if (planeManager == null)
        {
            planeManager = origin.gameObject.AddComponent<ARPlaneManager>();
        }
        planeManager.requestedDetectionMode = PlaneDetectionMode.None;
        planeManager.planePrefab = null;
        planeManager.enabled = false;

        var raycastManager = origin.GetComponent<ARRaycastManager>();
        if (raycastManager == null)
        {
            raycastManager = origin.gameObject.AddComponent<ARRaycastManager>();
        }

        var instructionLabel = CreateInstructionLabel();

#if UNITY_EDITOR
        CreateEditorTestSurface();
#endif

        var placementController = origin.GetComponent<ARPlacementController>();
        if (placementController == null)
        {
            placementController = origin.gameObject.AddComponent<ARPlacementController>();
        }

        placementController.Configure(
            raycastManager,
            planeManager,
            null,
            instructionLabel);
        CreateManualPlacementButton(placementController, instructionLabel);

        EnsureRaceManager();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "RaceScene")
        {
            EnsureStepTwoARScene();
        }
    }

    private static void EnsureRaceManager()
    {
        if (Object.FindFirstObjectByType<RaceManager>() != null)
        {
            return;
        }

        var raceObject = new GameObject("RaceManager");
        raceObject.AddComponent<RaceManager>();
    }

    private static void ResetRacePlacementState(Scene scene)
    {
        if (s_LastResetSceneHandle == scene.handle)
        {
            return;
        }

        s_LastResetSceneHandle = scene.handle;

        if (GameState.Instance == null)
        {
            return;
        }

        if (GameState.Instance.CurrentRaceState != RaceState.PreRace)
        {
            GameState.Instance.CurrentRaceState = RaceState.PreRace;
        }

        GameState.Instance.PlacedTrack = null;
    }

    private static XROrigin CreateXROrigin()
    {
        var originObject = new GameObject("XR Origin (AR)");
        originObject.SetActive(false);

        var cameraOffset = new GameObject("Camera Offset");
        cameraOffset.transform.SetParent(originObject.transform, false);

        var camera = Camera.main;
        if (camera == null)
        {
            var cameraObject = new GameObject("AR Camera");
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        camera.transform.SetParent(cameraOffset.transform, false);
        camera.transform.localPosition = Vector3.zero;
        camera.transform.localRotation = Quaternion.identity;

        if (camera.GetComponent<AudioListener>() == null)
        {
            camera.gameObject.AddComponent<AudioListener>();
        }

        if (camera.GetComponent<ARCameraManager>() == null)
        {
            camera.gameObject.AddComponent<ARCameraManager>();
        }

        var cameraData = camera.GetUniversalAdditionalCameraData();
        cameraData.renderType = CameraRenderType.Base;
        cameraData.SetRenderer(0);

        var cameraBackground = camera.GetComponent<ARCameraBackground>();
        if (cameraBackground == null)
        {
            cameraBackground = camera.gameObject.AddComponent<ARCameraBackground>();
        }

#if UNITY_EDITOR
        cameraBackground.enabled = false;
#else
        cameraBackground.enabled = true;
#endif

        ConfigureTrackedPoseDriver(camera.gameObject);

        var origin = originObject.AddComponent<XROrigin>();
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraFloorOffsetObject = cameraOffset;
        origin.Camera = camera;
        originObject.SetActive(true);
        return origin;
    }

    private static void ConfigureARCamera()
    {
        var camera = Camera.main;
        if (camera != null)
        {
            camera.nearClipPlane = ARCameraNearClipPlane;
        }
    }

    private static void ConfigureTrackedPoseDriver(GameObject cameraObject)
    {
        var trackedPoseDriver = cameraObject.GetComponent<TrackedPoseDriver>();
        if (trackedPoseDriver == null)
        {
            trackedPoseDriver = cameraObject.AddComponent<TrackedPoseDriver>();
        }

        var positionAction = new InputAction(
            "Position",
            binding: "<XRHMD>/centerEyePosition",
            expectedControlType: "Vector3");
        positionAction.AddBinding("<HandheldARInputDevice>/devicePosition");

        var rotationAction = new InputAction(
            "Rotation",
            binding: "<XRHMD>/centerEyeRotation",
            expectedControlType: "Quaternion");
        rotationAction.AddBinding("<HandheldARInputDevice>/deviceRotation");

        trackedPoseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        trackedPoseDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        trackedPoseDriver.positionInput = new InputActionProperty(positionAction);
        trackedPoseDriver.rotationInput = new InputActionProperty(rotationAction);
    }

    private static GameObject CreatePlaneVisualizationPrefab()
    {
        var planeObject = new GameObject("Detected Plane Visual");
        planeObject.SetActive(false);

        planeObject.AddComponent<ARPlane>();
        planeObject.AddComponent<MeshFilter>();

        var meshRenderer = planeObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = CreatePlaneMaterial();

        var lineRenderer = planeObject.AddComponent<LineRenderer>();
        lineRenderer.sharedMaterial = CreateLineMaterial();
        lineRenderer.loop = true;
        lineRenderer.useWorldSpace = false;
        lineRenderer.widthMultiplier = 0.01f;
        lineRenderer.startColor = Color.white;
        lineRenderer.endColor = Color.white;

        planeObject.AddComponent<ARPlaneMeshVisualizer>();

        return planeObject;
    }

    private static Material CreatePlaneMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        var material = new Material(shader);
        material.color = new Color(0.1f, 0.6f, 1f, 0.18f);
        return material;
    }

    private static Material CreateLineMaterial()
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        return new Material(shader);
    }

    private static UnityEngine.UI.Text CreateInstructionLabel()
    {
        var existingTextObject = GameObject.Find("Instruction Text");
        if (existingTextObject != null
            && existingTextObject.TryGetComponent(out UnityEngine.UI.Text existingLabel))
        {
            return existingLabel;
        }

        var canvasObject = new GameObject("AR Instruction Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        var textObject = new GameObject("Instruction Text");
        textObject.transform.SetParent(canvasObject.transform, false);

        var label = textObject.AddComponent<UnityEngine.UI.Text>();
        label.text = "Move your phone slowly to scan a flat surface.";
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.fontSize = 28;
        label.font = Font.CreateDynamicFontFromOSFont(
            new[] { "Arial", "Helvetica", "Verdana" },
            label.fontSize);
        if (label.font == null)
        {
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        var rectTransform = label.rectTransform;
        rectTransform.anchorMin = new Vector2(0.08f, 0.84f);
        rectTransform.anchorMax = new Vector2(0.92f, 0.96f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        return label;
    }

    private static void CreateManualPlacementButton(
        ARPlacementController placementController,
        UnityEngine.UI.Text instructionLabel)
    {
        if (placementController == null || GameObject.Find("Manual Track Placement Button") != null)
        {
            return;
        }

        Canvas canvas = instructionLabel != null
            ? instructionLabel.GetComponentInParent<Canvas>()
            : Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        var buttonObject = new GameObject("Manual Track Placement Button");
        buttonObject.transform.SetParent(canvas.transform, false);

        var image = buttonObject.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.02f, 0.02f, 0.025f, 0.82f);

        var button = buttonObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(placementController.PlaceAtScreenCenter);

        var rectTransform = buttonObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.2f, 0.06f);
        rectTransform.anchorMax = new Vector2(0.8f, 0.14f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        var textObject = new GameObject("Button Text");
        textObject.transform.SetParent(buttonObject.transform, false);

        var text = textObject.AddComponent<UnityEngine.UI.Text>();
        text.text = "Place Track Here";
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.fontSize = 24;
        text.font = instructionLabel != null && instructionLabel.font != null
            ? instructionLabel.font
            : Resources.GetBuiltinResource<Font>("Arial.ttf");

        var textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

#if UNITY_EDITOR
    private static void CreateEditorTestSurface()
    {
        if (GameObject.Find("Editor AR Test Surface") != null)
        {
            return;
        }

        var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surface.name = "Editor AR Test Surface";
        surface.transform.position = new Vector3(0f, -0.35f, 1.4f);
        surface.transform.localScale = new Vector3(1.4f, 0.05f, 0.9f);

        var renderer = surface.GetComponent<Renderer>();
        renderer.material.color = new Color(0.45f, 0.45f, 0.42f);

        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Editor Test Surface Center";
        marker.transform.SetParent(surface.transform, false);
        marker.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        marker.transform.localScale = new Vector3(0.06f, 0.08f, 0.06f);
        marker.GetComponent<Renderer>().material.color = new Color(0.1f, 0.6f, 1f);
    }
#endif
}
