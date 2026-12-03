using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Music Track")]
public class MusicTrack : ScriptableObject
{
    public enum EntryMode
    {
        Crossfade,            // fade in over fadeTime
        AtEndOfCurrentLoop    // wait for the current loop to finish, then start on the beat
    }

    public AudioClip introClip;   // optional, plays once
    public AudioClip clip;        // the loop
    [Range(0f, 1f)] public float volume = 1f;
    public EntryMode entry = EntryMode.Crossfade;
}