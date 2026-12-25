using System;
using UnityEngine;

/// <summary>Музика та звуки. Об'єкт один на всю гру й не зникає між сценами.</summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    /// <summary>Повідомляє назву відтвореного звуку.</summary>
    public static event Action<string> SoundPlayed;

    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource soundSource;
    [SerializeField] private AudioClip[] clips;

    private float musicVolume;
    private float soundVolume;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Vector2 volume = SaveSystem.GetVolume();
        SetVolume(volume.x, volume.y);
        musicSource.Play();
    }

    public void PlaySound(string id)
    {
        AudioClip clip = Array.Find(clips, c => c.name == id);
        if (clip == null) { Debug.LogWarning("Немає звуку " + id); return; }
        soundSource.PlayOneShot(clip);
        SoundPlayed?.Invoke(id);
    }

    public void SetVolume(float music, float sound)
    {
        musicVolume = music;
        soundVolume = sound;
        musicSource.volume = musicVolume;
        soundSource.volume = soundVolume;
    }
}
