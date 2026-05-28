using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Clips")]
    public AudioClip engineLoop;
    public AudioClip countdownBeep;
    public AudioClip menuClick;
    public AudioClip lapComplete;

    [Header("Audio Sources")]
    public AudioSource engineSource;
    public AudioSource sfxSource;

    private int lastCountdownBeep = -1;
    private int lastLapLogged = -1;
    private RaceManager raceManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        raceManager = FindFirstObjectByType<RaceManager>();

        if (engineSource != null && engineLoop != null)
        {
            engineSource.clip = engineLoop;
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.Stop();
        }
    }

    private void Update()
    {
        if (GameState.Instance == null) return;

        RaceState state = GameState.Instance.CurrentRaceState;

        HandleEngineSound(state);
        HandleCountdownBeeps(state);
        HandleLapSound(state);
    }

    private void HandleEngineSound(RaceState state)
    {
        if (engineSource == null) return;

        if (state == RaceState.Racing && !engineSource.isPlaying)
            engineSource.Play();
        else if (state != RaceState.Racing && engineSource.isPlaying)
            engineSource.Stop();
    }

    private void HandleCountdownBeeps(RaceState state)
    {
        if (state != RaceState.Countdown) return;
        if (raceManager == null) return;

        int wholeSecond = Mathf.CeilToInt(raceManager.CountdownRemaining);

        if (wholeSecond != lastCountdownBeep && wholeSecond > 0)
        {
            lastCountdownBeep = wholeSecond;
            PlaySFX(countdownBeep);
        }
    }

    private void HandleLapSound(RaceState state)
    {
        if (state != RaceState.Racing) return;
        if (raceManager == null) return;

        WaypointFollower playerCar = GetPlayerCar();
        if (playerCar == null) return;

        if (playerCar.LapsCompleted != lastLapLogged && playerCar.LapsCompleted > 0)
        {
            lastLapLogged = playerCar.LapsCompleted;
            PlaySFX(lapComplete);
        }
    }

    private WaypointFollower GetPlayerCar()
    {
        if (GameState.Instance == null) return null;
        DriverData selected = GameState.Instance.SelectedDriver;
        if (selected == null) return null;

        foreach (WaypointFollower car in FindObjectsByType<WaypointFollower>(FindObjectsSortMode.None))
        {
            if (car.Driver != null && car.Driver.driverId == selected.driverId)
                return car;
        }

        return null;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip);
    }

    public void PlayMenuClick()
    {
        PlaySFX(menuClick);
    }
}