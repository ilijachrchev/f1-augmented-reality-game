using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FinalLeaderboardUI : MonoBehaviour
{
    [Header("Main UI")]
    [SerializeField] private GameObject finishOverlay;
    [SerializeField] private GameObject finalLeaderboardPanel;

    [Header("Driver Name Rows")]
    [SerializeField] private TMP_Text[] driverNameTexts;

    private void Awake()
    {
        Hide();
    }

    public void Hide()
    {
        if (finishOverlay != null)
            finishOverlay.SetActive(false);

        if (finalLeaderboardPanel != null)
            finalLeaderboardPanel.SetActive(false);
    }

    public void Show(List<string> driverNames)
    {
        if (finishOverlay != null)
            finishOverlay.SetActive(true);

        if (finalLeaderboardPanel != null)
            finalLeaderboardPanel.SetActive(true);

        for (int i = 0; i < driverNameTexts.Length; i++)
        {
            if (i < driverNames.Count)
                driverNameTexts[i].text = driverNames[i];
            else
                driverNameTexts[i].text = "";
        }
    }

}