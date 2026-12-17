using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Drives the scene-placed settings panel.
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Button minaButton;
    [SerializeField] private Button lumineButton;
    [SerializeField] private GameObject minaChosen;
    [SerializeField] private GameObject lumineChosen;
    [SerializeField] private Slider voiceSlider;
    [SerializeField] private Slider enemySlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Button flashOffButton;
    [SerializeField] private Button flashOnButton;
    [SerializeField] private GameObject flashOffChosen;
    [SerializeField] private GameObject flashOnChosen;
    [SerializeField] private Button backButton;
    [SerializeField] private MenuController menu;

    private void Awake()
    {
        minaButton.onClick.AddListener(() => GameSettings.SetVoice(PlayerVoiceId.Mina));
        lumineButton.onClick.AddListener(() => GameSettings.SetVoice(PlayerVoiceId.Lumine));
        voiceSlider.onValueChanged.AddListener(GameSettings.SetVoiceVolume);
        enemySlider.onValueChanged.AddListener(GameSettings.SetEnemyVolume);
        sfxSlider.onValueChanged.AddListener(GameSettings.SetSfxVolume);
        musicSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        flashOffButton.onClick.AddListener(() => GameSettings.SetFlashingLights(false));
        flashOnButton.onClick.AddListener(() => GameSettings.SetFlashingLights(true));
        backButton.onClick.AddListener(menu.CloseSettings);
    }

    private void OnEnable()
    {
        GameSettings.Changed += Refresh;
        Refresh();
        EventSystem.current.SetSelectedGameObject(minaButton.gameObject);
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Refresh;
        GameSettings.Save();
    }

    private void Refresh()
    {
        minaChosen.SetActive(GameSettings.Voice == PlayerVoiceId.Mina);
        lumineChosen.SetActive(GameSettings.Voice == PlayerVoiceId.Lumine);
        voiceSlider.SetValueWithoutNotify(GameSettings.VoiceVolume);
        enemySlider.SetValueWithoutNotify(GameSettings.EnemyVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        flashOffChosen.SetActive(!GameSettings.FlashingLights);
        flashOnChosen.SetActive(GameSettings.FlashingLights);
    }
}
