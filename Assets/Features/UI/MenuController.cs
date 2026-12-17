using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Controls the scene-placed Start, Pause, and Settings panels.
public class MenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject startMenuPanel;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button settingsFirstButton;

    [Header("Start Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Pause Menu Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button pauseSettingsButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Audio")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;

    public bool InStartMenu => inStartMenu;
    public bool GameplayInputActive => !inStartMenu && !isPaused;
    internal GameObject StartMenuPanel => startMenuPanel;
    private bool inStartMenu;
    private bool isPaused;
    private bool settingsOpen;
    private bool settingsFromStart;

    private void Awake()
    {
        playButton.onClick.AddListener(StartGame);
        settingsButton.onClick.AddListener(OpenSettingsFromStart);
        quitButton.onClick.AddListener(QuitGame);
        resumeButton.onClick.AddListener(ResumeGame);
        restartButton.onClick.AddListener(RestartGame);
        pauseSettingsButton.onClick.AddListener(OpenSettingsFromPause);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Start()
    {
        if (GameManager.ShowStartMenuOnLoad)
        {
            ShowStartMenu();
        }
        else
        {
            GameManager.ShowStartMenuOnLoad = true;
            ShowGameplay();
        }
    }

    private void Update()
    {
        if (settingsOpen)
        {
            if (EventSystem.current.currentSelectedGameObject == null &&
                Gamepad.current != null &&
                (Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.25f ||
                 Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.25f))
            {
                DivisionButton.UseSelectionHighlight = true;
                EventSystem.current.SetSelectedGameObject(settingsFirstButton.gameObject);
            }

            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                        (Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame ||
                                                     Gamepad.current.startButton.wasPressedThisFrame));
            if (back) CloseSettings();
            return;
        }

        if ((inStartMenu || isPaused) && EventSystem.current.currentSelectedGameObject == null &&
            Gamepad.current != null &&
            (Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.25f ||
             Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.25f))
        {
            DivisionButton.UseSelectionHighlight = true;
            EventSystem.current.SetSelectedGameObject(inStartMenu ? playButton.gameObject : resumeButton.gameObject);
        }

        if (inStartMenu || GameManager.Instance.State == GameState.GameOver) return;

        bool escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool gamepadStart = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        bool gamepadCancel = isPaused && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

        if (escapePressed || gamepadStart)
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                DivisionButton.UseSelectionHighlight = gamepadStart;
                PauseGame();
            }
        }
        else if (gamepadCancel)
        {
            ResumeGame();
        }
    }

    public void ShowStartMenu()
    {
        inStartMenu = true;
        isPaused = false;
        settingsOpen = false;
        startMenuPanel.SetActive(true);
        pauseMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);

        Time.timeScale = 0f;
        GameManager.Instance.SetPlayerControlsEnabled(false);

        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void OpenSettings(bool fromStart)
    {
        settingsFromStart = fromStart;
        settingsOpen = true;
        inStartMenu = false;
        startMenuPanel.SetActive(false);
        pauseMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        SoundManager.Instance.Play(openSound, SoundChannel.Sfx, soundVolume);
    }

    public void StartGame()
    {
        if (CoopSession.IsConnecting || CoopSession.IsClient) return;
        SoundManager.Instance.Play(openSound, SoundChannel.Sfx, soundVolume);
        ShowGameplay();
    }

    public void PauseGame()
    {
        if (inStartMenu) return;
        isPaused = true;
        pauseMenuPanel.SetActive(true);
        SoundManager.Instance.Play(openSound, SoundChannel.Sfx, soundVolume);

        if (!CoopSession.IsOnline) Time.timeScale = 0f;
        GameManager.Instance.SetPlayerControlsEnabled(false);

        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void OpenSettingsFromStart() => OpenSettings(fromStart: true);

    public void OpenSettingsFromPause() => OpenSettings(fromStart: false);

    public void CloseSettings()
    {
        SoundManager.Instance.Play(closeSound, SoundChannel.Sfx, soundVolume);
        settingsOpen = false;
        settingsPanel.SetActive(false);

        if (settingsFromStart)
        {
            inStartMenu = true;
            isPaused = false;
            startMenuPanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }
        else
        {
            isPaused = true;
            pauseMenuPanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }

    public void ResumeGame()
    {
        SoundManager.Instance.Play(closeSound, SoundChannel.Sfx, soundVolume);
        ShowGameplay();
    }

    public void RestartGame()
    {
        GameManager.Instance.Restart(showStartMenu: false);
    }

    public void ReturnToMainMenu()
    {
        GameManager.Instance.Restart(showStartMenu: true);
    }

    public void QuitGame()
    {
        SoundManager.Instance.Play(closeSound, SoundChannel.Sfx, soundVolume);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    internal void ShowGameplay()
    {
        inStartMenu = false;
        isPaused = false;
        settingsOpen = false;
        startMenuPanel.SetActive(false);
        pauseMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);

        Time.timeScale = 1f;
        GameManager.Instance.SetPlayerControlsEnabled(!CoopSession.IsClient);
    }
}
