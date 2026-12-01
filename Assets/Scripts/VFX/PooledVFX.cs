using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class PooledVFX : MonoBehaviour
{
    private ParticleSystem ps;
    private AudioSource audioSource;
    private Action onFinished;

    public void Init(Action returnToPool)
    {
        ps = GetComponent<ParticleSystem>();
        audioSource = GetComponent<AudioSource>();
        onFinished = returnToPool;

        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Callback;
    }

    public void Play(AudioClip clip, float volume, float pitch)
    {
        ps.Play();

        if (audioSource != null && clip != null)
        {
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip, volume);
        }
    }

    private void OnParticleSystemStopped()
    {
        // Sound might outlast the particles. Don't cut it off.
        if (audioSource != null && audioSource.isPlaying)
            StartCoroutine(WaitForAudio());
        else
            onFinished?.Invoke();
    }

    private IEnumerator WaitForAudio()
    {
        while (audioSource.isPlaying)
            yield return null;

        onFinished?.Invoke();
    }
}