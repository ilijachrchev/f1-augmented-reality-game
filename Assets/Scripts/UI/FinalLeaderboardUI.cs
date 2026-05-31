using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FinalLeaderboardUI : MonoBehaviour
{
    [Header("Main UI")]
    [SerializeField] private GameObject finishOverlay;
    [SerializeField] private GameObject finalLeaderboardPanel;

    [Header("Driver Name Rows")]
    [SerializeField] private TMP_Text[] driverNameTexts;

    [Header("Winner Image")]
    [SerializeField] private Image winnerImage;

    [SerializeField] private Sprite norrisSprite;
    [SerializeField] private Sprite piastriSprite;
    [SerializeField] private Sprite leclercSprite;
    [SerializeField] private Sprite hamiltonSprite;
    [SerializeField] private Sprite sainzSprite;
    [SerializeField] private Sprite russellSprite;
    [SerializeField] private Sprite verstappenSprite;
    [SerializeField] private Sprite perezSprite;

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

        if (winnerImage != null)
        {
            winnerImage.sprite = null;
            winnerImage.gameObject.SetActive(false);
        }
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

        if (driverNames != null && driverNames.Count > 0)
            ShowWinnerImage(driverNames[0]);
    }

    private void ShowWinnerImage(string winnerName)
    {
        if (winnerImage == null)
            return;

        Sprite winnerSprite = GetWinnerSprite(winnerName);

        if (winnerSprite == null)
        {
            winnerImage.sprite = null;
            winnerImage.gameObject.SetActive(false);
            return;
        }

        winnerImage.sprite = winnerSprite;
        winnerImage.preserveAspect = true;
        winnerImage.gameObject.SetActive(true);
    }

    private Sprite GetWinnerSprite(string driverName)
    {
        if (string.IsNullOrWhiteSpace(driverName))
            return null;

        string name = driverName.ToLowerInvariant();

        if (name.Contains("norris"))
            return norrisSprite;

        if (name.Contains("piastri"))
            return piastriSprite;

        if (name.Contains("leclerc"))
            return leclercSprite;

        if (name.Contains("hamilton"))
            return hamiltonSprite;

        if (name.Contains("sainz"))
            return sainzSprite;

        if (name.Contains("russell"))
            return russellSprite;

        if (name.Contains("verstappen"))
            return verstappenSprite;

        if (name.Contains("perez") || name.Contains("pérez"))
            return perezSprite;

        return null;
    }
}