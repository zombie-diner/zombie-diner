using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Controls the scene-placed Start Menu and Pause Menu panels.
public class MenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject startMenuPanel;
    [SerializeField] private GameObject pauseMenuPanel;

    [Header("Start Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("Pause Menu Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Audio")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;

    private bool inStartMenu;
    private bool isPaused;

    private void Awake()
    {
        playButton.onClick.AddListener(StartGame);
        quitButton.onClick.AddListener(QuitGame);
        resumeButton.onClick.AddListener(ResumeGame);
        restartButton.onClick.AddListener(RestartGame);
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
        startMenuPanel.SetActive(true);
        pauseMenuPanel.SetActive(false);

        Time.timeScale = 0f;
        GameManager.Instance.SetPlayerControlsEnabled(false);

        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    public void StartGame()
    {
        GameManager.Instance.PlaySfx(openSound, soundVolume);
        ShowGameplay();
    }

    public void PauseGame()
    {
        if (inStartMenu) return;
        isPaused = true;
        pauseMenuPanel.SetActive(true);
        GameManager.Instance.PlaySfx(openSound, soundVolume);

        Time.timeScale = 0f;
        GameManager.Instance.SetPlayerControlsEnabled(false);

        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void ResumeGame()
    {
        GameManager.Instance.PlaySfx(closeSound, soundVolume);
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
        GameManager.Instance.PlaySfx(closeSound, soundVolume);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowGameplay()
    {
        inStartMenu = false;
        isPaused = false;
        startMenuPanel.SetActive(false);
        pauseMenuPanel.SetActive(false);

        Time.timeScale = 1f;
        GameManager.Instance.SetPlayerControlsEnabled(true);
    }
}
