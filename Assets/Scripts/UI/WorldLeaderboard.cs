using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WorldLeaderboard : MonoBehaviour
{
    [Header("References")]
    public RaceManager raceManager;
    public TMP_Text leaderboardText;

    [Header("Settings")]
    public float updateInterval = 0.1f;
    public float heightAboveTrack = 0.3f;

    private Camera mainCamera;
    private bool isPositioned = false;

    void Start()
    {
        mainCamera = Camera.main;

        if (raceManager == null)
            raceManager = FindFirstObjectByType<RaceManager>();

        StartCoroutine(UpdateLeaderboard());
    }

    void Update()
    {
        PositionAboveTrack();
        FaceCamera();
    }

    private void PositionAboveTrack()
    {
        if (isPositioned) return;

        if (GameState.Instance == null) return;
        if (GameState.Instance.PlacedTrack == null) return;
        if (GameState.Instance.PlacedTrack.trackRoot == null) return;

        Vector3 trackPosition = GameState.Instance.PlacedTrack.trackRoot.position;
        transform.position = trackPosition + Vector3.up * heightAboveTrack;
        isPositioned = true;
    }

    private void FaceCamera()
    {
        if (mainCamera == null) return;

        Vector3 direction = transform.position - mainCamera.transform.position;
        if (direction.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.LookRotation(direction);
    }

    private IEnumerator UpdateLeaderboard()
    {
        while (true)
        {
            yield return new WaitForSeconds(updateInterval);

            if (raceManager == null) continue;
            if (leaderboardText == null) continue;

            RaceState state = GameState.Instance != null
                ? GameState.Instance.CurrentRaceState
                : RaceState.PreRace;

            if (state == RaceState.PreRace)
            {
                leaderboardText.text = "Waiting...";
                continue;
            }

            if (state == RaceState.Countdown)
            {
                leaderboardText.text = "Get ready!";
                continue;
            }

            if (state == RaceState.Finished)
            {
                leaderboardText.text = BuildLeaderboardText(true);
                continue;
            }

            leaderboardText.text = BuildLeaderboardText(false);
        }
    }

    private string BuildLeaderboardText(bool finished)
    {
        List<WaypointFollower> ranking = raceManager.GetRanking();

        DriverData selectedDriver = GameState.Instance != null
            ? GameState.Instance.SelectedDriver
            : null;

        var lines = new System.Text.StringBuilder();

        if (finished)
            lines.AppendLine("<b>FINAL RESULTS</b>");
        else
            lines.AppendLine("<b>LEADERBOARD</b>");

        lines.AppendLine("");

        int count = Mathf.Min(10, ranking.Count);
        for (int i = 0; i < count; i++)
        {
            WaypointFollower car = ranking[i];

            bool isSelected = selectedDriver != null &&
                              car.Driver != null &&
                              car.Driver.driverId == selectedDriver.driverId;

            string position = "P" + (i + 1);
            string code = car.DriverCode;
            string lap = "L" + car.LapsCompleted;

            string line = $"{position}  {code}  {lap}";

            if (isSelected)
                line = "<color=#FFD700><b>" + line + "</b></color>";
            else if (car.Team != null && !string.IsNullOrEmpty(car.Team.colorHex))
            {
                string colorHex = car.Team.colorHex.TrimStart('#');
                line = $"<color=#{colorHex}>{line}</color>";
            }

            lines.AppendLine(line);
        }

        return lines.ToString();
    }
}
