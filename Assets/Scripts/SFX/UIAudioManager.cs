using UnityEngine;

public class UIAudioManager : MonoBehaviour
{
    public static UIAudioManager Instance { get; private set; }

    [Header("Audio")]
    public AudioSource source;            // 2D: Spatial Blend = 0, Play On Awake off

    [Header("Clips")]
    public AudioClip[] clickClips;
    public AudioClip[] hoverClips;
    public AudioClip[] backClips;         // optional: back/cancel buttons

    [Header("Settings")]
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    private int lastClick = -1;
    private int lastHover = -1;
    private int lastBack = -1;

    private void Awake()
    {
        // Guard against duplicates if you return to the menu scene later
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);    // lets the Play click finish during scene load
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayClick() => Play(clickClips, ref lastClick);
    public void PlayHover() => Play(hoverClips, ref lastHover);
    public void PlayBack() => Play(backClips, ref lastBack);

    private void Play(AudioClip[] clips, ref int lastIndex)
    {
        if (source == null || clips == null || clips.Length == 0) return;

        int index = Random.Range(0, clips.Length);

        // don't repeat the same clip twice in a row
        if (clips.Length > 1 && index == lastIndex)
            index = (index + 1) % clips.Length;

        lastIndex = index;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(clips[index], volume);
    }
}
