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
    [Tooltip("Drag all your letter recordings here, in any order. The FIRST character of the file name is the letter. Names ending in _ii (b_ii) are the 'ii' version, used when the next letter is e or i. Any other name (b, baa) is the normal version.")]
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
    private readonly Dictionary<char, AudioClip> letterLookupIi = new Dictionary<char, AudioClip>();

    private void Awake()
    {
        BuildLetterLookup();
    }

    private void BuildLetterLookup()
    {
        letterLookup.Clear();
        letterLookupIi.Clear();
        if (letterClips == null) return;

        foreach (AudioClip clip in letterClips)
        {
            if (clip == null || string.IsNullOrEmpty(clip.name)) continue;

            string name = clip.name.Trim().ToLowerInvariant();
            char key = name[0];

            if (name.EndsWith("_ii"))
                letterLookupIi[key] = clip;
            else
                letterLookup[key] = clip;
        }
    }

    // Plays the recorded sound for this letter using the NPC's pitch settings
    // nextChar = the character right after this letter in the text ('\0' if none).
    // If it's e or i, the "_ii" version of this letter is used.
    public void PlayLetter(char letter, char nextChar, DialogueData voice)
    {
        if (voiceSource == null || voice == null) return;

        char key = char.ToLowerInvariant(letter);
        char next = char.ToLowerInvariant(nextChar);
        bool useIi = next == 'e' || next == 'i';

        // 1) _ii clip if the next letter is e/i, 2) normal clip, 3) default clip (may be empty = silent)
        AudioClip clip = null;
        if (useIi) letterLookupIi.TryGetValue(key, out clip);
        if (clip == null) letterLookup.TryGetValue(key, out clip);
        if (clip == null) clip = defaultVoiceClip;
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