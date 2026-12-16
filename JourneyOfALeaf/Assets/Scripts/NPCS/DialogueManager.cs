using System.Collections;
using System.Collections.Generic;
using System;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Audio")]
    [SerializeField] private DialogueAudio dialogueAudio;

    [Header("Typewriter")]
    [Tooltip("Fallback speed if the DialogueData doesn't set one")]
    [SerializeField] private float defaultCharactersPerSecond = 30f;
    [Tooltip("Extra pause (seconds) after these characters")]
    [SerializeField] private float commaPause = 0.12f;
    [SerializeField] private float sentencePause = 0.3f;
    [Tooltip("Play a letter sound every N characters (1 = every letter, 2 = every other)")]
    [SerializeField, Min(1)] private int blipEveryNCharacters = 2;

    [Header("Quest Item Highlighting")]
    [Tooltip("Words that will automatically be shown in bold red")]
    [SerializeField] private string[] questKeywords = { "berry", "flower", "fish" };
    [SerializeField] private string highlightColor = "#FF0000";

    [Header("Hide while dialogue is active")]
    [Tooltip("e.g. movement buttons, interact prompt - anything that shouldn't be usable mid-conversation")]
    [SerializeField] private GameObject[] hudToHideDuringDialogue;

    private DialogueData currentDialogue;
    private int currentLineIndex;
    private Action onComplete;
    private Regex highlightRegex;

    private Coroutine typingRoutine;
    private bool isTyping;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        dialoguePanel.SetActive(false);
        BuildHighlightRegex();
    }

    // Builds one regex that matches any keyword as a whole word, case-insensitive
    private void BuildHighlightRegex()
    {
        if (questKeywords == null || questKeywords.Length == 0)
        {
            highlightRegex = null;
            return;
        }

        List<string> escaped = new List<string>();
        foreach (string word in questKeywords)
        {
            if (!string.IsNullOrWhiteSpace(word))
                escaped.Add(Regex.Escape(word.Trim()));
        }

        if (escaped.Count == 0)
        {
            highlightRegex = null;
            return;
        }

        // \b = word boundary, so "fish" won't match inside "selfish"
        string pattern = @"\b(" + string.Join("|", escaped) + @")\b";
        highlightRegex = new Regex(pattern, RegexOptions.IgnoreCase);
    }

    private string HighlightKeywords(string text)
    {
        if (highlightRegex == null || string.IsNullOrEmpty(text)) return text;

        return highlightRegex.Replace(text,
            $"<b><color={highlightColor}>$1</color></b>");
    }

    // Called by NPCInteraction when the player taps "Click to interact"
    public void StartDialogue(DialogueData dialogue, Action onComplete)
    {
        if (dialogue == null || dialogue.lines.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        currentDialogue = dialogue;
        currentLineIndex = 0;
        this.onComplete = onComplete;

        dialoguePanel.SetActive(true);
        SetHudVisible(false);
        ShowCurrentLine();
    }

    // Hook this to a full-panel "tap to continue" button.
    // First tap while text is still typing = reveal the whole line.
    // Next tap = go to the next line.
    public void AdvanceDialogue()
    {
        if (currentDialogue == null) return;

        if (isTyping)
        {
            FinishTyping();
            return;
        }

        currentLineIndex++;

        if (currentLineIndex >= currentDialogue.lines.Length)
        {
            EndDialogue();
        }
        else
        {
            ShowCurrentLine();
        }
    }

    private void ShowCurrentLine()
    {
        DialogueData.Line line = currentDialogue.lines[currentLineIndex];
        speakerNameText.text = line.speakerName;
        dialogueText.text = HighlightKeywords(line.text);

        if (dialogueAudio != null)
            dialogueAudio.PlayEmote(line.emote);

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine());
    }

    private IEnumerator TypeLine()
    {
        isTyping = true;

        // Hide everything, then reveal one character at a time.
        // maxVisibleCharacters ignores rich-text tags, so <b><color> highlights still work.
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        int total = dialogueText.textInfo.characterCount;
        float cps = currentDialogue.charactersPerSecond > 0f
            ? currentDialogue.charactersPerSecond
            : defaultCharactersPerSecond;
        float delay = 1f / cps;

        for (int i = 0; i < total; i++)
        {
            dialogueText.maxVisibleCharacters = i + 1;

            char c = dialogueText.textInfo.characterInfo[i].character;

            if (char.IsLetter(c) && i % blipEveryNCharacters == 0 && dialogueAudio != null)
                dialogueAudio.PlayLetter(c, currentDialogue);

            float wait = delay;
            if (c == ',' || c == ';' || c == ':') wait += commaPause;
            else if (c == '.' || c == '!' || c == '?') wait += sentencePause;

            yield return new WaitForSeconds(wait);
        }

        isTyping = false;
        typingRoutine = null;
    }

    private void FinishTyping()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        dialogueText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
    }

    private void EndDialogue()
    {
        FinishTyping();
        dialoguePanel.SetActive(false);
        SetHudVisible(true);

        Action callback = onComplete;
        currentDialogue = null;
        onComplete = null;

        callback?.Invoke();
    }

    private void SetHudVisible(bool visible)
    {
        if (hudToHideDuringDialogue == null) return;

        foreach (GameObject hud in hudToHideDuringDialogue)
        {
            if (hud != null)
                hud.SetActive(visible);
        }
    }
}