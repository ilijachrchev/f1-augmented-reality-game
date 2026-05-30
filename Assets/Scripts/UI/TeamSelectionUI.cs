using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class TeamSelectionUI : MonoBehaviour
{
    public GameObject teamButtonPrefab;
    public Transform teamListContainer;
    public TMP_Text titleText;

    void Start()
    {
        if (GameState.Instance == null)
        {
            Debug.LogError("No GameState found in TeamSelection scene.");
            return;
        }

        PopulateTeams();
    }

    void PopulateTeams()
    {
        List<TeamData> teams = DataLoader.Teams;

        if (teams == null)
        {
            Debug.LogError("No teams loaded! Make sure DataLoader is in the scene.");
            return;
        }

        foreach (TeamData team in teams)
        {
            GameObject buttonObj = Instantiate(teamButtonPrefab, teamListContainer);
            TMP_Text buttonText = buttonObj.GetComponentInChildren<TMP_Text>();
            buttonText.text = team.displayName;

            // Set button color to team color
            ColorUtility.TryParseHtmlString(team.colorHex, out Color teamColor);
            buttonObj.GetComponent<Image>().color = teamColor;

            // Capture team for the listener
            TeamData capturedTeam = team;
            buttonObj.GetComponent<Button>().onClick.AddListener(() => OnTeamSelected(capturedTeam));
        }
    }

    void OnTeamSelected(TeamData team)
    {
        AudioManager.Instance?.PlayMenuClick();
        Debug.Log($"Selected team: {team.displayName}");
        GameState.Instance.SelectedTeam = team;
        SceneManager.LoadScene("DriverSelection");
    }
}
