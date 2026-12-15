using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class WaterLoop : MonoBehaviour
{
    [SerializeField] private float pitchVariation = 0.04f;

    void Start()
    {
        AudioSource source = GetComponent<AudioSource>();
        source.loop = true;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.Play();
        source.time = Random.Range(0f, source.clip.length);
    }
}
