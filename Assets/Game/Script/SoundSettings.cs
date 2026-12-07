using UnityEngine;
using UnityEngine.UI;
using FMODUnity;
using FMOD.Studio;

public class SoundSettings : MonoBehaviour
{
    private const string PREF_KEY_MUSIC = "MusicVolume";
    private const string PREF_KEY_SOUND = "SoundVolume";

    [Header("Optional UI Sliders (e.g. Pause Menu in GameScene)")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private Bus musicBus;
    private Bus sfxBus;

    private void Awake()
    {
        EnsureBuses();
    }

    private void Start()
    {
        float savedMusic = PlayerPrefs.GetFloat(PREF_KEY_MUSIC, 1f);
        float savedSFX = PlayerPrefs.GetFloat(PREF_KEY_SOUND, 1f);

        SetMusicVolume(savedMusic);
        SetSFXVolume(savedSFX);

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(savedMusic);
            musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(savedSFX);
            sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }
    }

    private void EnsureBuses()
    {
        if (!musicBus.isValid()) musicBus = RuntimeManager.GetBus("bus:/background");
        if (!sfxBus.isValid()) sfxBus = RuntimeManager.GetBus("bus:/SFX");
    }

    public void SetMusicVolume(float value)
    {
        EnsureBuses();
        if (musicBus.isValid()) musicBus.setVolume(value);
        PlayerPrefs.SetFloat(PREF_KEY_MUSIC, value);
    }

    public void SetSFXVolume(float value)
    {
        EnsureBuses();
        if (sfxBus.isValid()) sfxBus.setVolume(value);
        PlayerPrefs.SetFloat(PREF_KEY_SOUND, value);
    }
}