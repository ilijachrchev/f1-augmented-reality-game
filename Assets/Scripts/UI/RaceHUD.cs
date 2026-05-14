using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class RaceHUD : MonoBehaviour
{
    public TMP_Text lapText;
    public TMP_Text raceTimeText;
    public TMP_Text leaderText;

    private float raceTime = 0f;
    private bool isRacing = false;

    void Start()
    {
        UpdateHUD();
    }

    void Update()
    {
        if (GameState.Instance == null) return;

        if (GameState.Instance.CurrentRaceState == RaceState.Racing)
        {
            isRacing = true;
            raceTime += Time.deltaTime;
            UpdateRaceTime();
        }

        if (isRacing)
        {
            UpdateHUD();
        }
    }

    void UpdateHUD()
    {
        // Lap text - will be updated by Cim's race engine in Week 3
        lapText.text = "Lap: 1/5";

        // Leader text - will be updated by Cim's race engine in Week 3
        leaderText.text = "Leader: ---";
    }

    void UpdateRaceTime()
    {
        int minutes = Mathf.FloorToInt(raceTime / 60f);
        int seconds = Mathf.FloorToInt(raceTime % 60f);
        raceTimeText.text = $"Time: {minutes}:{seconds:00}";
    }

    // This will be called by Cim's race engine to update lap info
    public void SetLapInfo(int currentLap, int totalLaps)
    {
        lapText.text = $"Lap: {currentLap}/{totalLaps}";
    }

    // This will be called by Cim's race engine to update leader info
    public void SetLeader(string driverCode)
    {
        leaderText.text = $"Leader: {driverCode}";
    }
}