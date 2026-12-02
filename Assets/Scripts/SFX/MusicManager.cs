using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    // A "deck" = two sources: one for the intro, one for the loop.
    // Set all four sources' Output to your Music mixer group in the inspector.
    [System.Serializable]
    private class Deck
    {
        public AudioSource intro;
        public AudioSource loop;

        private double loopStartDsp;  // audio-clock time the loop section begins
        private double loopLength;    // length of one loop cycle in seconds

        public float Volume
        {
            get => loop.volume;
            set { intro.volume = value; loop.volume = value; }
        }

        public bool IsPlaying => intro.isPlaying || loop.isPlaying;

        public void Setup()
        {
            foreach (var s in new[] { intro, loop })
            {
                s.playOnAwake = false;
                s.spatialBlend = 0f; // 2D
                s.volume = 0f;
            }
            intro.loop = false;
            loop.loop = true;
        }

        public void Play(MusicTrack track) => PlayAt(track, AudioSettings.dspTime + 0.1);

        // Starts the track at an exact audio-clock time (intro first if it has one)
        public void PlayAt(MusicTrack track, double startTime)
        {
            intro.Stop(); // also clears any old scheduled end time
            loop.Stop();

            loop.clip = track.clip;
            loopLength = (double)track.clip.samples / track.clip.frequency;

            if (track.introClip != null)
            {
                intro.clip = track.introClip;
                double introLength = (double)track.introClip.samples / track.introClip.frequency;

                intro.PlayScheduled(startTime);
                loopStartDsp = startTime + introLength;
            }
            else
            {
                loopStartDsp = startTime;
            }

            loop.PlayScheduled(loopStartDsp);
        }

        // The end of the loop cycle we're currently in
        public double NextLoopBoundary()
        {
            double now = AudioSettings.dspTime;
            double cycles = System.Math.Max(1, System.Math.Ceiling((now - loopStartDsp) / loopLength));
            double boundary = loopStartDsp + cycles * loopLength;

            if (boundary - now < 0.1) boundary += loopLength; // too close to schedule safely
            return boundary;
        }

        public void StopAt(double time)
        {
            intro.SetScheduledEndTime(time);
            loop.SetScheduledEndTime(time);
        }

        public void Stop()
        {
            intro.Stop();
            loop.Stop();
        }
    }

    [SerializeField] private Deck deckA;
    [SerializeField] private Deck deckB;
    [SerializeField] private float fadeTime = 1.5f;

    // --- playback state ---
    private Deck active;
    private MusicTrack currentTrack;
    private Coroutine fade;

    // --- request list ---
    private struct MusicRequest
    {
        public object owner;
        public MusicTrack track;
        public int priority;
    }

    private readonly List<MusicRequest> requests = new List<MusicRequest>();

    // =========================================================
    // SETUP
    // =========================================================
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        deckA.Setup();
        deckB.Setup();
        active = deckA;
    }

    // =========================================================
    // PUBLIC API
    // =========================================================
    public void Request(object owner, MusicTrack track, int priority = 0)
    {
        RemoveRequest(owner);
        requests.Add(new MusicRequest { owner = owner, track = track, priority = priority });
        Refresh();
    }

    public void Release(object owner)
    {
        RemoveRequest(owner);
        Refresh();
    }

    // =========================================================
    // DECIDING
    // =========================================================
    private void RemoveRequest(object owner)
    {
        requests.RemoveAll(r => r.owner == owner);
    }

    private void Refresh()
    {
        // safety net: drop requests from destroyed objects
        requests.RemoveAll(r => r.owner is UnityEngine.Object o && o == null);

        if (requests.Count == 0)
        {
            Stop();
            return;
        }

        MusicRequest best = requests[0];
        for (int i = 1; i < requests.Count; i++)
            if (requests[i].priority >= best.priority) best = requests[i];

        Play(best.track);
    }

    // =========================================================
    // PLAYING
    // =========================================================
    private void Play(MusicTrack track)
    {
        if (track == null || track.clip == null) return;
        if (track == currentTrack && active.IsPlaying) return;

        Deck previous = active;
        Deck next = active == deckA ? deckB : deckA;

        bool waitForLoopEnd =
            track.entry == MusicTrack.EntryMode.AtEndOfCurrentLoop &&
            currentTrack != null && previous.IsPlaying;

        if (waitForLoopEnd)
        {
            SwitchAtLoopEnd(previous, next, track);
        }
        else
        {
            next.Volume = 0f;
            next.Play(track);
            StartFade(Crossfade(previous, next, track.volume));
        }

        active = next;
        currentTrack = track;
    }

    private void SwitchAtLoopEnd(Deck from, Deck to, MusicTrack track)
    {
        if (fade != null) { StopCoroutine(fade); fade = null; }

        from.Volume = currentTrack.volume;       // make sure the old loop plays at full volume until the cut
        double boundary = from.NextLoopBoundary();

        to.Volume = track.volume;
        to.PlayAt(track, boundary);              // new music starts exactly on the boundary
        from.StopAt(boundary);                   // old music ends exactly on the boundary

        fade = StartCoroutine(CleanupAfter(from, boundary));
    }

    private IEnumerator CleanupAfter(Deck deck, double time)
    {
        yield return new WaitUntil(() => AudioSettings.dspTime >= time + 0.05);
        deck.Volume = 0f;
        deck.Stop();
    }

    private void Stop()
    {
        currentTrack = null;
        StartFade(FadeOut(active));
    }

    private void StartFade(IEnumerator routine)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(routine);
    }

    private IEnumerator Crossfade(Deck from, Deck to, float targetVolume)
    {
        float fromStart = from.Volume;

        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            from.Volume = Mathf.Lerp(fromStart, 0f, k);
            to.Volume = Mathf.Lerp(0f, targetVolume, k);
            yield return null;
        }

        from.Volume = 0f;
        from.Stop();
        to.Volume = targetVolume;
    }

    private IEnumerator FadeOut(Deck deck)
    {
        float start = deck.Volume;

        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            deck.Volume = Mathf.Lerp(start, 0f, t / fadeTime);
            yield return null;
        }

        deck.Volume = 0f;
        deck.Stop();
    }
}


public static class MusicPriority
{
    public const int Ambient = 0;   // scene default
    public const int Zone = 10;  // area music
    public const int Combat = 20;
    public const int Boss = 30;
    public const int Cutscene = 40;
    public const int GameOver = 100; // beats everything
}