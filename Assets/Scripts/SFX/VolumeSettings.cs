using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeSettings : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;

    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private const string MasterKey = "MasterVolume";
    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SFXVolume";

    private void Start()
    {
        // Load saved values (default to full volume) and apply them
        InitSlider(masterSlider, MasterKey);
        InitSlider(musicSlider, MusicKey);
        InitSlider(sfxSlider, SfxKey);

        // Hook up listeners
        masterSlider.onValueChanged.AddListener(v => SetVolume(MasterKey, v));
        musicSlider.onValueChanged.AddListener(v => SetVolume(MusicKey, v));
        sfxSlider.onValueChanged.AddListener(v => SetVolume(SfxKey, v));
    }

    private void InitSlider(Slider slider, string key)
    {
        float saved = PlayerPrefs.GetFloat(key, 1f);
        slider.SetValueWithoutNotify(saved); // updates the handle without firing the event
        ApplyToMixer(key, saved);
    }

    private void SetVolume(string key, float sliderValue)
    {
        ApplyToMixer(key, sliderValue);
        PlayerPrefs.SetFloat(key, sliderValue);
    }

    private void ApplyToMixer(string key, float sliderValue)
    {
        // linear (0.0001-1) -> decibels (-80 to 0)
        mixer.SetFloat(key, Mathf.Log10(sliderValue) * 20f);
    }
}