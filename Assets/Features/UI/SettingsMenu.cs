using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Drives the scene-placed settings panel.
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Button minaButton;
    [SerializeField] private Button mina2Button;
    [SerializeField] private Button lumineButton;
    [SerializeField] private GameObject minaChosen;
    [SerializeField] private GameObject mina2Chosen;
    [SerializeField] private GameObject lumineChosen;
    [SerializeField] private Slider voiceSlider;
    [SerializeField] private Slider enemySlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Button flashOffButton;
    [SerializeField] private Button flashOnButton;
    [SerializeField] private GameObject flashOffChosen;
    [SerializeField] private GameObject flashOnChosen;
    [SerializeField] private Button tameButton;
    [SerializeField] private Button oppressingButton;
    [SerializeField] private GameObject tameChosen;
    [SerializeField] private GameObject oppressingChosen;
    [SerializeField] private Button backButton;
    [SerializeField] private MenuController menu;

    [Header("Voice Preview")]
    [SerializeField] private PlayerVoiceSfx minaVoice;
    [SerializeField] private PlayerVoiceSfx mina2Voice;
    [SerializeField] private PlayerVoiceSfx lumineVoice;
    [SerializeField, Range(0f, 1f)] private float voicePreviewVolume = 0.8f;

    private void Awake()
    {
        minaButton.onClick.AddListener(() => SelectVoice(PlayerVoiceId.Mina, minaVoice));
        mina2Button.onClick.AddListener(() => SelectVoice(PlayerVoiceId.Mina2, mina2Voice));
        lumineButton.onClick.AddListener(() => SelectVoice(PlayerVoiceId.Lumine, lumineVoice));
        voiceSlider.onValueChanged.AddListener(GameSettings.SetVoiceVolume);
        enemySlider.onValueChanged.AddListener(GameSettings.SetEnemyVolume);
        sfxSlider.onValueChanged.AddListener(GameSettings.SetSfxVolume);
        musicSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        flashOffButton.onClick.AddListener(() => GameSettings.SetFlashingLights(false));
        flashOnButton.onClick.AddListener(() => GameSettings.SetFlashingLights(true));
        tameButton.onClick.AddListener(() => GameSettings.SetDifficulty(WaveDifficulty.Tame));
        oppressingButton.onClick.AddListener(() => GameSettings.SetDifficulty(WaveDifficulty.Oppressing));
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

    private void SelectVoice(PlayerVoiceId voice, PlayerVoiceSfx voiceSfx)
    {
        GameSettings.SetVoice(voice);
        SoundManager.Instance.Play(voiceSfx.Select, SoundChannel.Voice, voicePreviewVolume, interrupt: true);
    }

    private void Refresh()
    {
        minaChosen.SetActive(GameSettings.Voice == PlayerVoiceId.Mina);
        mina2Chosen.SetActive(GameSettings.Voice == PlayerVoiceId.Mina2);
        lumineChosen.SetActive(GameSettings.Voice == PlayerVoiceId.Lumine);
        voiceSlider.SetValueWithoutNotify(GameSettings.VoiceVolume);
        enemySlider.SetValueWithoutNotify(GameSettings.EnemyVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        flashOffChosen.SetActive(!GameSettings.FlashingLights);
        flashOnChosen.SetActive(GameSettings.FlashingLights);
        tameChosen.SetActive(GameSettings.Difficulty == WaveDifficulty.Tame);
        oppressingChosen.SetActive(GameSettings.Difficulty == WaveDifficulty.Oppressing);
    }
}
