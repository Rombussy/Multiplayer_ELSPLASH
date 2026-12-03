using UnityEngine;

public class MainMenuTrack : MonoBehaviour
{
    [SerializeField] private MusicTrack MenuTrack;

    void Start()
    {
        MusicManager.Instance.Request(this,MenuTrack,MusicPriority.Ambient);
    }

    void OnDestroy()
    {
        if(MusicManager.Instance == null) return;
        MusicManager.Instance.Release(this);
    }
}