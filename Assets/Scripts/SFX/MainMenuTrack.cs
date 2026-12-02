using UnityEngine;

public class MainMenuTrack : MonoBehaviour
{
    [SerializeField] private MusicTrack MenuTrack;

    void Start()
    {
        MusicManager.Instance.Request(this,MenuTrack,MusicPriority.Ambient);
    }

    public void ReleaseTrack()
    {
        MusicManager.Instance.Release(this);
    }
}