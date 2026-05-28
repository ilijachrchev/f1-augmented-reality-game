using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultsUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject resultsPanel;

    [Header("Content")]
    public Transform scrollContent;
    public TMP_Text titleText;

    [Header("Row Template")]
    public GameObject rowPrefab;

    [Header("Button")]
    public Button backButton;

    [Header("References")]
    public RaceManager raceManager;

    private bool resultsShown = false;

    void Start()
    {
        if (backButton != null)
            backButton.onClick.AddListener(OnBackToMenu);

        if (resultsPanel != null)
            resultsPanel.SetActive(false);
    }

    void Update()
    {
        if (resultsShown) return;

        if (GameState.Instance == null) return;

        if (GameState.Instance.CurrentRaceState == RaceState.Finished)
        {
            ShowResults();
            resultsShown = true;
        }
    }

    void ShowResults()
    {
        if (resultsPanel != null)
            resultsPanel.SetActive(true);

        if (raceManager == null)
            raceManager = FindFirstObjectByType<RaceManager>();

        if (raceManager == null) return;

        List<WaypointFollower> ranking = raceManager.GetRanking();

        // Clear any existing rows
        foreach (Transform child in scrollContent)
            Destroy(child.gameObject);

        DriverData selectedDriver = GameState.Instance != null
            ? GameState.Instance.SelectedDriver
            : null;

        for (int i = 0; i < ranking.Count; i++)
        {
            WaypointFollower car = ranking[i];
            GameObject row = CreateRow(scrollContent);

            string teamName = car.Team != null ? car.Team.displayName : "Unknown";
            string driverCode = car.DriverCode;
            string position = "P" + (i + 1);

            TMP_Text rowText = row.GetComponentInChildren<TMP_Text>();
            if (rowText != null)
                rowText.text = $"{position}   {driverCode}   {teamName}";

            // Highlight the player's selected driver
            bool isSelected = selectedDriver != null &&
                              car.Driver != null &&
                              car.Driver.driverId == selectedDriver.driverId;

            Image bg = row.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = isSelected
                    ? new Color(1f, 0.85f, 0f, 0.4f)   // gold highlight
                    : new Color(1f, 1f, 1f, 0.08f);     // subtle default
            }

            // Apply team color to text
            if (car.Team != null && !string.IsNullOrEmpty(car.Team.colorHex))
            {
                if (ColorUtility.TryParseHtmlString(car.Team.colorHex, out Color teamColor))
                {
                    if (rowText != null)
                        rowText.color = isSelected ? Color.black : teamColor;
                }
            }
        }
    }

    private GameObject CreateRow(Transform parent)
    {
        if (rowPrefab != null)
            return Instantiate(rowPrefab, parent);

        // Fallback: build a simple row if no prefab is assigned
        var row = new GameObject("ResultRow");
        row.transform.SetParent(parent, false);

        var image = row.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.08f);

        var layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = 50f;
        layout.flexibleWidth = 1f;

        var textObj = new GameObject("RowText");
        textObj.transform.SetParent(row.transform, false);

        var text = textObj.AddComponent<TextMeshProUGUI>();
        text.fontSize = 28;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.margin = new Vector4(20f, 0f, 0f, 0f);

        var rectTransform = textObj.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        return row;
    }

    void OnBackToMenu()
    {
        if (GameState.Instance != null)
            GameState.Instance.CurrentRaceState = RaceState.PreRace;

        SceneManager.LoadScene("MainMenu");
    }
}