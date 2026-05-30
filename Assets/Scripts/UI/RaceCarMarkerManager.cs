using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RaceCarMarkerManager : MonoBehaviour
{
    public RaceManager raceManager;
    public float updateInterval = 0.1f;
    public Vector3 markerOffset = new(0f, 0.075f, 0f);

    private readonly Dictionary<WaypointFollower, MarkerView> markers = new();
    private readonly Dictionary<WaypointFollower, string> labels = new();
    private Camera mainCamera;

    private void Start()
    {
        if (raceManager == null)
        {
            raceManager = FindFirstObjectByType<RaceManager>();
        }

        mainCamera = Camera.main;
        StartCoroutine(UpdateMarkers());
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        foreach (var entry in markers)
        {
            WaypointFollower car = entry.Key;
            MarkerView marker = entry.Value;
            if (car == null || marker.Root == null)
            {
                continue;
            }

            marker.Root.transform.position = car.transform.position + markerOffset;

            if (mainCamera != null)
            {
                Vector3 direction = marker.Root.transform.position - mainCamera.transform.position;
                if (direction.sqrMagnitude > 0.001f)
                {
                    marker.Root.transform.rotation = Quaternion.LookRotation(direction);
                }
            }
        }
    }

    private IEnumerator UpdateMarkers()
    {
        while (true)
        {
            yield return new WaitForSeconds(updateInterval);
            RefreshAssignments();
        }
    }

    private void RefreshAssignments()
    {
        if (raceManager == null)
        {
            raceManager = FindFirstObjectByType<RaceManager>();
            if (raceManager == null)
            {
                return;
            }
        }

        labels.Clear();
        List<WaypointFollower> ranking = raceManager.GetRanking();
        DriverData selectedDriver = GameState.Instance != null ? GameState.Instance.SelectedDriver : null;
        WaypointFollower selectedCar = null;
        var lockedPositions = new HashSet<int>();

        foreach (WaypointFollower car in ranking)
        {
            if (car == null)
            {
                continue;
            }

            if (selectedDriver != null && car.Driver != null && car.Driver.driverId == selectedDriver.driverId)
            {
                selectedCar = car;
            }

            if (car.DidNotFinish)
            {
                labels[car] = "DNF";
                continue;
            }

            if (car.IsFinished)
            {
                if (car.FinishPosition > 0)
                {
                    labels[car] = "FINISHED " + GetPositionLabel(car.FinishPosition);
                    if (car.FinishPosition <= 3)
                    {
                        lockedPositions.Add(car.FinishPosition);
                    }
                }
            }
        }

        int nextActivePosition = 1;
        foreach (WaypointFollower car in ranking)
        {
            if (car == null || car.IsFinished || car.DidNotFinish)
            {
                continue;
            }

            while (nextActivePosition <= 3 && lockedPositions.Contains(nextActivePosition))
            {
                nextActivePosition++;
            }

            if (nextActivePosition > 3)
            {
                break;
            }

            labels[car] = GetPositionLabel(nextActivePosition);
            nextActivePosition++;
        }

        if (selectedCar != null && !selectedCar.DidNotFinish)
        {
            if (labels.TryGetValue(selectedCar, out string positionLabel))
            {
                labels[selectedCar] = positionLabel + " • YOU";
            }
            else
            {
                labels[selectedCar] = selectedCar.IsFinished && selectedCar.FinishPosition > 0
                    ? "FINISHED " + GetPositionLabel(selectedCar.FinishPosition) + " • YOU"
                    : "YOU";
            }
        }

        RemoveUnusedMarkers();

        foreach (var entry in labels)
        {
            SetMarker(entry.Key, entry.Value);
        }
    }

    private void SetMarker(WaypointFollower car, string text)
    {
        if (!markers.TryGetValue(car, out MarkerView marker) || marker.Root == null)
        {
            marker = CreateMarker(car);
            markers[car] = marker;
        }

        marker.Label.text = text;
        marker.Background.color = text == "DNF"
            ? new Color(0.55f, 0.05f, 0.05f, 0.85f)
            : new Color(0.02f, 0.02f, 0.02f, 0.82f);
    }

    private MarkerView CreateMarker(WaypointFollower car)
    {
        var root = new GameObject("Race Marker " + car.DriverCode);

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        var canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(190f, 42f);
        canvasRect.localScale = Vector3.one * 0.0005f;

        var backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(root.transform, false);
        var background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0.02f, 0.02f, 0.02f, 0.82f);
        Stretch(background.rectTransform);

        var textObject = new GameObject("Label");
        textObject.transform.SetParent(root.transform, false);
        var label = textObject.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.fontSize = 24f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12f;
        label.fontSizeMax = 24f;
        label.raycastTarget = false;
        Stretch(label.rectTransform);

        root.transform.position = car.transform.position + markerOffset;
        return new MarkerView(root, background, label);
    }

    private void RemoveUnusedMarkers()
    {
        var unused = new List<WaypointFollower>();
        foreach (var entry in markers)
        {
            if (entry.Key == null || !labels.ContainsKey(entry.Key))
            {
                if (entry.Value.Root != null)
                {
                    Destroy(entry.Value.Root);
                }

                unused.Add(entry.Key);
            }
        }

        foreach (WaypointFollower car in unused)
        {
            markers.Remove(car);
        }
    }

    private static string GetPositionLabel(int position)
    {
        if ((position % 100) is >= 11 and <= 13)
        {
            return position + "th";
        }

        return (position % 10) switch
        {
            1 => position + "st",
            2 => position + "nd",
            3 => position + "rd",
            _ => position + "th"
        };
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private readonly struct MarkerView
    {
        public readonly GameObject Root;
        public readonly Image Background;
        public readonly TextMeshProUGUI Label;

        public MarkerView(GameObject root, Image background, TextMeshProUGUI label)
        {
            Root = root;
            Background = background;
            Label = label;
        }
    }
}
