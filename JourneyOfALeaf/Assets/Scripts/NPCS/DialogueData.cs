using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DialogueEmote
{
    None,
    Happy,
    Think,
    Confused,
    Shock,
    Idea,
    Blush,
    Sad, // added last so existing dialogue assets and the DialogueAudio list keep their values
}

// DATA ASSET. Create one per conversation via:
// Project window -> Create -> Ant Game -> Dialogue Data
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Ant Game/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    [System.Serializable]
    public class Line
    {
        public string speakerName;
        [TextArea(2, 4)] public string text;

        [Tooltip("Played once when this line starts: the sound is looked up in DialogueAudio's emote list, and the NPC plays the matching emote animation (if it has one).")]
        public DialogueEmote emote = DialogueEmote.None;
    }

    [Header("Voice (per NPC)")]
    [Tooltip("Optional fallback, only used for letters that have no recorded clip in the manager.")]
    public AudioClip voiceClip;

    [Tooltip("Base pitch of this NPC's voice. <1 = deeper, >1 = higher.")]
    [Range(0.5f, 2f)] public float voicePitch = 1f;

    [Tooltip("Random +/- pitch added to every blip, gives the 'babbling' feel.")]
    [Range(0f, 0.5f)] public float pitchVariation = 0.1f;

    [Tooltip("Characters revealed per second for this NPC.")]
    public float charactersPerSecond = 30f;

    public Line[] lines;
}