using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

public class DriverSelectionUI : MonoBehaviour
{
    public Button driver1Button;
    public Button driver2Button;
    public TMP_Text titleText;

    private DriverData driver1;
    private DriverData driver2;

    void Start()
    {
        Debug.Log($"GameState instance: {GameState.Instance}");
        Debug.Log($"Selected team: {GameState.Instance?.SelectedTeam?.displayName}");

        if (GameState.Instance == null)
        {
            Debug.LogError("No GameState found in DriverSelection scene.");
            return;
        }

        TeamData selectedTeam = GameState.Instance.SelectedTeam;

        if (selectedTeam == null)
        {
            Debug.LogError("No team selected! Make sure GameState carries over.");
            return;
        }

        titleText.text = "Select Your Driver";

        // Get drivers for the selected team
        List<DriverData> teamDrivers = new List<DriverData>();
        foreach (DriverData driver in DataLoader.Drivers)
        {
            if (driver.teamId == selectedTeam.teamId)
            {
                teamDrivers.Add(driver);
            }
        }

        if (teamDrivers.Count >= 2)
        {
            driver1 = teamDrivers[0];
            driver2 = teamDrivers[1];

            driver1Button.GetComponentInChildren<TMP_Text>().text =
                $"{driver1.fullName}\n#{driver1.carNumber}";
            driver2Button.GetComponentInChildren<TMP_Text>().text =
                $"{driver2.fullName}\n#{driver2.carNumber}";

            // Set button colors to team color
            ColorUtility.TryParseHtmlString(selectedTeam.colorHex, out Color teamColor);
            driver1Button.GetComponent<Image>().color = teamColor;
            driver2Button.GetComponent<Image>().color = teamColor;
        }

        driver1Button.onClick.AddListener(() => OnDriverSelected(driver1));
        driver2Button.onClick.AddListener(() => OnDriverSelected(driver2));
    }

    void OnDriverSelected(DriverData driver)
    {
        if (driver == null)
        {
            Debug.LogError("Cannot start race because no driver was selected.");
            return;
        }
        AudioManager.Instance?.PlayMenuClick();
        Debug.Log($"Selected driver: {driver.fullName}");
        GameState.Instance.SelectedDriver = driver;
        GameState.Instance.PlacedTrack = null;
        GameState.Instance.CurrentRaceState = RaceState.PreRace;
        SceneManager.LoadScene("RaceScene");
    }
}
