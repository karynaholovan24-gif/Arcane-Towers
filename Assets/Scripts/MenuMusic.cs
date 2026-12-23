using UnityEngine;

public class MenuMusic : MonoBehaviour
{
    public AudioClip menuMusic;

    [Range(0f, 1f)]
    public float musicVolume = 0.35f;

    void Start()
    {
        if (menuMusic == null)
            return;

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = menuMusic;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = musicVolume;
        source.spatialBlend = 0f;
        source.Play();
    }
}