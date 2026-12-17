using UnityEngine;

[CreateAssetMenu(fileName = "NewPlayerVoiceSfx", menuName = "Audio/Player Voice SFX")]
public class PlayerVoiceSfx : ScriptableObject
{
    [SerializeField] private SfxPool dash;
    [SerializeField] private SfxPool lightHurt;
    [SerializeField] private SfxPool heavyHurt;
    [SerializeField] private SfxPool death;
    [SerializeField] private SfxPool select;

    public SfxPool Dash => dash;
    public SfxPool LightHurt => lightHurt;
    public SfxPool HeavyHurt => heavyHurt;
    public SfxPool Death => death;
    public SfxPool Select => select;
}
