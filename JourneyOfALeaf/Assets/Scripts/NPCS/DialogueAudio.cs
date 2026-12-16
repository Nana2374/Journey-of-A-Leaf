using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Handles all dialogue sounds: per-letter voice blips and emote SFX.
// DialogueManager just tells this script what to play.
public class DialogueAudio : MonoBehaviour
{
    [Serializable]
    public class EmoteSfx
    {
        public DialogueEmote emote;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Voice")]
    [Tooltip("Drag all your letter recordings here, in any order. Each clip is matched by the FIRST character of its file name (a.wav -> A, b_sfx.wav -> B).")]
    [SerializeField] private AudioClip[] letterClips;
    [Tooltip("Fallback blip for letters with no clip, or if letterClips is empty")]
    [SerializeField] private AudioClip defaultVoiceClip;
    [SerializeField] private AudioSource voiceSource;

    [Header("Emotes")]
    [SerializeField] private AudioSource emoteSource;
    [SerializeField] private EmoteSfx[] emoteSfx;

    [Header("Mixer Snapshots")]
    [Tooltip("Normal mix, restored when dialogue ends")]
    [SerializeField] private AudioMixerSnapshot normalSnapshot;
    [Tooltip("Quieter music/ambient/SFX mix used during dialogue")]
    [SerializeField] private AudioMixerSnapshot dialogueSnapshot;
    [SerializeField] private float fadeTime = 0.5f;

    private readonly Dictionary<char, AudioClip> letterLookup = new Dictionary<char, AudioClip>();

    private void Awake()
    {
        BuildLetterLookup();
    }

    private void BuildLetterLookup()
    {
        letterLookup.Clear();
        if (letterClips == null) return;

        foreach (AudioClip clip in letterClips)
        {
            if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
            char key = char.ToLowerInvariant(clip.name.Trim()[0]);
            letterLookup[key] = clip;
        }
    }

    // Plays the recorded sound for this letter using the NPC's pitch settings
    public void PlayLetter(char letter, DialogueData voice)
    {
        if (voiceSource == null || voice == null) return;

        // Recorded sound for this letter, otherwise the default clip (may be empty = silent)
        AudioClip clip;
        if (!letterLookup.TryGetValue(char.ToLowerInvariant(letter), out clip))
            clip = defaultVoiceClip;
        if (clip == null) return;

        float variation = UnityEngine.Random.Range(-voice.pitchVariation, voice.pitchVariation);
        voiceSource.pitch = Mathf.Max(0.1f, voice.voicePitch + variation);

        // Play() instead of PlayOneShot(): each new letter cuts off the previous one,
        // so letters don't pile up and blend together (e.g. "s" + "h" sounding like "sh")
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    public void EnterDialogueMix()
    {
        if (dialogueSnapshot != null) dialogueSnapshot.TransitionTo(fadeTime);
    }

    public void ExitDialogueMix()
    {
        if (normalSnapshot != null) normalSnapshot.TransitionTo(fadeTime);
    }

    public void PlayEmote(DialogueEmote emote)
    {
        if (emote == DialogueEmote.None || emoteSource == null || emoteSfx == null) return;

        foreach (EmoteSfx sfx in emoteSfx)
        {
            if (sfx.emote == emote && sfx.clip != null)
            {
                emoteSource.PlayOneShot(sfx.clip, sfx.volume);
                return;
            }
        }
    }
}