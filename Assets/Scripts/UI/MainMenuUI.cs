using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    public Button startButton;

    void Start()
    {
        startButton.onClick.AddListener(OnStartPressed);
    }

    void OnStartPressed()
    {
        Debug.Log("Start button pressed!");
        // SceneManager.LoadScene("ARSetup"); -- uncomment this later when ARSetup scene exists
    }
}