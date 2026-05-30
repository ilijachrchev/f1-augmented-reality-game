using UnityEngine;
using TMPro;

public class RaceHUD : MonoBehaviour
{
    public TMP_Text lapText;
    public TMP_Text raceTimeText;
    public TMP_Text leaderText;
    public TMP_Text statusText;

    private float raceTime = 0f;

    void Start()
    {
        UpdateHUD();
    }

    void Update()
    {
        if (GameState.Instance == null) return;

        RaceState state = GameState.Instance.CurrentRaceState;

        if (state == RaceState.Racing)
        {
            raceTime += Time.deltaTime;
            UpdateRaceTime();
        }
        else if (state == RaceState.Countdown)
        {
            raceTime = 0f;
            UpdateRaceTime();
        }

        // RaceManager owns lap, leader, countdown, and results text.
    }

    void UpdateHUD()
    {
        SetPlacementInfo();
    }

    void UpdateRaceTime()
    {
        int minutes = Mathf.FloorToInt(raceTime / 60f);
        int seconds = Mathf.FloorToInt(raceTime % 60f);
        if (raceTimeText != null)
        {
            raceTimeText.text = $"Time: {minutes}:{seconds:00}";
        }
    }

    public void SetLapInfo(int currentLap, int totalLaps)
    {
        if (lapText != null)
        {
            lapText.text = $"Lap: {currentLap}/{totalLaps}";
        }
    }

    public void SetLeader(string driverCode)
    {
        if (leaderText != null)
        {
            leaderText.text = $"Leader: {driverCode}";
        }
    }

    public void SetPlacementInfo()
    {
        if (lapText != null)
        {
            lapText.text = "Place track";
        }

        if (raceTimeText != null)
        {
            raceTimeText.text = "Time: 0:00";
        }

        if (leaderText != null)
        {
            leaderText.text = "Leader: ---";
        }

        TMP_Text targetText = GetStatusText();
        if (targetText != null)
        {
            targetText.text = "Tap to place track";
        }
    }

    public void SetCountdown(float secondsRemaining)
    {
        TMP_Text targetText = GetStatusText();
        if (targetText == null)
        {
            return;
        }

        if (secondsRemaining > 0f)
        {
            targetText.text = "Start: " + Mathf.CeilToInt(secondsRemaining);
        }
        else if (statusText != null && GameState.Instance != null && GameState.Instance.CurrentRaceState == RaceState.Racing)
        {
            targetText.text = "Racing";
        }
    }

    public void SetResults(string resultsText)
    {
        TMP_Text targetText = GetStatusText();
        if (targetText == null || string.IsNullOrEmpty(resultsText))
        {
            return;
        }

        targetText.text = resultsText;
    }

    private TMP_Text GetStatusText()
    {
        return statusText != null ? statusText : leaderText;
    }
}
