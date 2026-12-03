using UnityEngine;

public class WaveMusicDirector : MonoBehaviour
{
    [SerializeField] private MusicTrack introLoopTrack; // Entry = Crossfade
    [SerializeField] private MusicTrack fullTrack;      // Entry = AtEndOfCurrentLoop

    [Header("Optional")]
    [SerializeField] private MusicTrack gameOverTrack;
    [SerializeField] private MusicTrack victoryTrack;

    private enum MusicState { None, Intro, Full, GameOver, Victory }
    private MusicState state = MusicState.None;

    private void Update()
    {
        if (WaveManager.Instance == null || MusicManager.Instance == null)
            return;

        MusicState wanted = GetWantedState(WaveManager.Instance.Phase);
        if (wanted == state) return;

        state = wanted;
        ApplyState(wanted);
    }

    private MusicState GetWantedState(WavePhase phase)
    {
        switch (phase)
        {
            case WavePhase.WaitingForPlayers:
                return MusicState.Intro;
            case WavePhase.GameOver:
                return MusicState.GameOver;
            case WavePhase.Victory:
                return MusicState.Victory;
            default: // Countdown, Spawning, Fighting, Intermission
                return MusicState.Full;
        }
    }

    private void ApplyState(MusicState s)
    {
        var music = MusicManager.Instance;

        switch (s)
        {
            case MusicState.Intro:
                music.Request(this, introLoopTrack, MusicPriority.Ambient);
                break;
            case MusicState.Full:
                music.Request(this, fullTrack, MusicPriority.Combat);
                break;
            case MusicState.GameOver:
                if (gameOverTrack != null)
                    music.Request(this, gameOverTrack, MusicPriority.GameOver);
                break; // no track assigned = full music just keeps playing
            case MusicState.Victory:
                if (victoryTrack != null)
                    music.Request(this, victoryTrack, MusicPriority.Cutscene);
                break;
        }
    }

    private void OnDestroy()
    {
        if (MusicManager.Instance != null)
            MusicManager.Instance.Release(this);
    }
}