using UnityEngine;

public class PlayerSfx : MonoBehaviour
{
    [System.Serializable]
    public class SurfaceSfx
    {
        public string tag;             // "Grass", "Sand"
        public AudioClip[] footsteps;
        public AudioClip[] landings;
    }

    [Header("Audio Sources")]
    [SerializeField] AudioSource sfxSource;   // one-shots
    [SerializeField] AudioSource loopSource;  // glide loop (Loop ticked)

    [Header("Surfaces (element 0 is the fallback)")]
    [SerializeField] SurfaceSfx[] surfaces;

    [Header("Jump / Glide")]
    [SerializeField] AudioClip jumpTakeoff;
    [SerializeField] AudioClip glideStart;
    [SerializeField] AudioClip glideLoop;
    [SerializeField] AudioClip glideEnd;

    SurfaceSfx CurrentSurface()
    {
        if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 1.5f))
        {
            // Terrain: find the dominant painted layer at this point
            var terrain = hit.collider.GetComponent<Terrain>();
            if (terrain != null)
            {
                string layer = DominantLayerName(terrain, hit.point);
                foreach (var s in surfaces)
                    if (layer.IndexOf(s.tag, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return s;
            }
            else
            {
                // Non-terrain ground (bridges, docks): fall back to tags
                foreach (var s in surfaces)
                    if (hit.collider.CompareTag(s.tag)) return s;
            }
        }
        return surfaces[0];
    }

    string DominantLayerName(Terrain terrain, Vector3 worldPos)
    {
        TerrainData data = terrain.terrainData;
        Vector3 local = worldPos - terrain.transform.position;

        int x = Mathf.Clamp((int)(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
        int z = Mathf.Clamp((int)(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);

        float[,,] weights = data.GetAlphamaps(x, z, 1, 1);

        int best = 0;
        for (int i = 1; i < weights.GetLength(2); i++)
            if (weights[0, 0, i] > weights[0, 0, best]) best = i;

        return data.terrainLayers[best].name;
    }

    static AudioClip Pick(AudioClip[] clips) =>
        clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null;

    // Animation Event: walk clip, on each foot-contact frame
    public void Footstep(AnimationEvent evt)
    {
        if (evt.animatorClipInfo.weight < 0.5f) return;
        var clip = Pick(CurrentSurface().footsteps);
        if (clip == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(clip);
    }

    // Animation Event: jump clip, takeoff frame
    public void Jump()
    {
        if (jumpTakeoff == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(jumpTakeoff);
    }

    // Animation Event: jump clip, landing frame
    public void Land()
    {
        var clip = Pick(CurrentSurface().landings);
        if (clip == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(clip);
    }

    // Called by GlideStateSfx
    public void GlideStart()
    {
        loopSource.Stop();
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(glideStart);
    }

    public void GlideLoop()
    {
        loopSource.clip = glideLoop;
        loopSource.loop = true;
        loopSource.Play();
    }

    public void GlideEnd()
    {
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(glideEnd);
    }

    public void StopLoop() => loopSource.Stop();
}