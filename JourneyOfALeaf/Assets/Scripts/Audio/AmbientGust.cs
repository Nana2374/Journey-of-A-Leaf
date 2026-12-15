using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AmbientGust : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [Range(0f, 1f)]
    [SerializeField] private float minVolume = 0.15f;
    [Range(0f, 1f)]
    [SerializeField] private float maxVolume = 0.5f;
    [SerializeField] private float gustSpeed = 0.15f;
    [SerializeField] private float noiseSeed = 0f;
    [SerializeField] private float fadeInDuration = 3f;

    private AudioSource source;
    private float elapsed;

    void Start()
    {
        source = GetComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        source.Play();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float fade = Mathf.Clamp01(elapsed / fadeInDuration);
        float gust = Mathf.PerlinNoise(noiseSeed, Time.time * gustSpeed);
        source.volume = Mathf.Lerp(minVolume, maxVolume, gust) * fade;
    }
}