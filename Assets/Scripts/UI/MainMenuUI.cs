using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    public Button startButton;

    void Start()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartPressed);
        }
    }

    void OnStartPressed()
    {
        AudioManager.Instance?.PlayMenuClick();
        Debug.Log("Start button pressed!");
        SceneManager.LoadScene("TeamSelection");
    }
}
