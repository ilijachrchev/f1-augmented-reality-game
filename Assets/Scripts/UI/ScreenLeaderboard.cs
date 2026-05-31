using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScreenLeaderboard : MonoBehaviour
{
    [Header("References")]
    public RaceManager raceManager;
    public Transform rowContainer;
    public TMP_Text lapHeader;

    [Header("Settings")]
    public float updateInterval = 0.1f;

    // Row colors
    private readonly Color rowDark = new Color(0f, 0f, 0f, 0.85f);
    private readonly Color rowLight = new Color(0.08f, 0.08f, 0.08f, 0.85f);
    private readonly Color posBoxColor = new Color(0.9f, 0.9f, 0.9f, 1f);
    private readonly Color posBoxColorPlayer = new Color(1f, 0.8f, 0f, 1f);

    private List<GameObject> rows = new();
    private bool initialized = false;

    void Start()
    {
        if (raceManager == null)
            raceManager = FindFirstObjectByType<RaceManager>();

        StartCoroutine(UpdateLeaderboard());
    }

    private IEnumerator UpdateLeaderboard()
    {
        while (true)
        {
            yield return new WaitForSeconds(updateInterval);

            if (raceManager == null) continue;

            RaceState state = GameState.Instance != null
                ? GameState.Instance.CurrentRaceState
                : RaceState.PreRace;

            if (state == RaceState.PreRace || state == RaceState.Countdown)
            {
                UpdateLapHeader(1);
                continue;
            }

            List<WaypointFollower> ranking = raceManager.GetRanking();

            if (!initialized || rows.Count != ranking.Count)
                BuildRows(ranking.Count);

            UpdateRows(ranking);
            UpdateLapHeader(ranking.Count > 0
                ? Mathf.Clamp(ranking[0].LapsCompleted + 1, 1, raceManager.targetLaps)
                : 1);
        }
    }

    private void UpdateLapHeader(int currentLap)
    {
        if (lapHeader != null)
            lapHeader.text = $"LAP {currentLap}/{raceManager.targetLaps}";
    }

    private void BuildRows(int count)
    {
        // Clear existing rows
        foreach (GameObject row in rows)
            Destroy(row);
        rows.Clear();

        for (int i = 0; i < count; i++)
            rows.Add(CreateRow(i));

        initialized = true;
    }

    private GameObject CreateRow(int index)
    {
        // Root row
        var row = new GameObject("Row_" + index);
        row.transform.SetParent(rowContainer, false);

        var rowImage = row.AddComponent<Image>();
        rowImage.color = index % 2 == 0 ? rowDark : rowLight;

        var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.spacing = 0;
        rowLayout.padding = new RectOffset(0, 0, 0, 0);
        rowLayout.childForceExpandHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childControlHeight = true;
        rowLayout.childControlWidth = false;

        var rowLE = row.AddComponent<LayoutElement>();
        rowLE.preferredHeight = 36f;
        rowLE.flexibleWidth = 1f;

        // Position box (e.g. "1")
        var posBox = new GameObject("PosBox");
        posBox.transform.SetParent(row.transform, false);
        var posImage = posBox.AddComponent<Image>();
        posImage.color = posBoxColor;
        var posLE = posBox.AddComponent<LayoutElement>();
        posLE.preferredWidth = 36f;
        posLE.flexibleWidth = 0f;

        var posText = new GameObject("PosText");
        posText.transform.SetParent(posBox.transform, false);
        var posTMP = posText.AddComponent<TextMeshProUGUI>();
        posTMP.fontSize = 20;
        posTMP.fontStyle = FontStyles.Bold;
        posTMP.alignment = TextAlignmentOptions.Center;
        posTMP.color = Color.black;
        StretchToFill(posText.GetComponent<RectTransform>());

        // Team color stripe
        var stripe = new GameObject("TeamStripe");
        stripe.transform.SetParent(row.transform, false);
        stripe.AddComponent<Image>().color = Color.white;
        var stripeLE = stripe.AddComponent<LayoutElement>();
        stripeLE.preferredWidth = 6f;
        stripeLE.flexibleWidth = 0f;

        // Driver code text
        var driverObj = new GameObject("DriverText");
        driverObj.transform.SetParent(row.transform, false);
        var driverTMP = driverObj.AddComponent<TextMeshProUGUI>();
        driverTMP.fontSize = 20;
        driverTMP.fontStyle = FontStyles.Bold;
        driverTMP.alignment = TextAlignmentOptions.MidlineLeft;
        driverTMP.color = Color.white;
        driverTMP.margin = new Vector4(8f, 0f, 0f, 0f);
        var driverLE = driverObj.AddComponent<LayoutElement>();
        driverLE.flexibleWidth = 1f;
        driverLE.preferredWidth = 120f;

        return row;
    }

    private void UpdateRows(List<WaypointFollower> ranking)
    {
        DriverData selectedDriver = GameState.Instance?.SelectedDriver;

        for (int i = 0; i < rows.Count && i < ranking.Count; i++)
        {
            WaypointFollower car = ranking[i];
            GameObject row = rows[i];

            bool isPlayer = selectedDriver != null &&
                            car.Driver != null &&
                            car.Driver.driverId == selectedDriver.driverId;

            // Position box
            var posBox = row.transform.Find("PosBox");
            if (posBox != null)
            {
                posBox.GetComponent<Image>().color = isPlayer ? posBoxColorPlayer : posBoxColor;
                var posTMP = posBox.GetComponentInChildren<TextMeshProUGUI>();
                if (posTMP != null)
                    posTMP.text = (i + 1).ToString();
            }

            // Team color stripe
            var stripe = row.transform.Find("TeamStripe");
            if (stripe != null && car.Team != null &&
                !string.IsNullOrEmpty(car.Team.colorHex) &&
                ColorUtility.TryParseHtmlString(car.Team.colorHex, out Color teamColor))
            {
                stripe.GetComponent<Image>().color = teamColor;
            }

            // Driver code
            var driverObj = row.transform.Find("DriverText");
            if (driverObj != null)
            {
                var driverTMP = driverObj.GetComponent<TextMeshProUGUI>();
                if (driverTMP != null)
                    driverTMP.text = car.DriverCode;
            }
        }
    }

    private void StretchToFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}