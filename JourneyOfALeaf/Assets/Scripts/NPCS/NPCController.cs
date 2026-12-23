using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NPCController : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private NPCRequestData request;
    [SerializeField] private string npcDisplayName; // leave blank to use the GameObject name
    [SerializeField] private DialogueData introDialogue; // played the first time the player interacts

    [Header("Item Drop Settings")]
    [SerializeField] private float dropRadius = 1.5f;
    [SerializeField] private float disappearDelay = 0.75f;

    [Header("Animation")]
    [SerializeField] private NPCAnimationController npcAnimation;

    private int currentStepIndex = 0;
    private int itemsDeliveredThisStep = 0;
    private bool hasMetNPC = false;        // has the player EVER talked to this NPC
    private bool currentStepOffered = false; // has the CURRENT step been formally offered/activated

    private int dialogueToken;
    private NPCEmote currentEmote = NPCEmote.None;

    public string DisplayName => string.IsNullOrEmpty(npcDisplayName) ? name : npcDisplayName;
    public string QuestTitle => request != null ? request.questTitle : "";

    // Whether the CURRENT step has been formally offered (quest accepted by the player)
    public bool CurrentStepOffered => currentStepOffered;

    public bool IsFullyComplete =>
        request == null || currentStepIndex >= request.steps.Count;

    private ItemRequestStep CurrentStep =>
        (request != null && currentStepIndex < request.steps.Count)
            ? request.steps[currentStepIndex]
            : null;

    // What item the NPC currently needs, or null if nothing is currently requested
    public ItemData GetCurrentRequiredItem()
    {
        return CurrentStep?.requiredItem;
    }

    // ==========================================
    // Called by AntPickupController (tap on NPC) OR NPCInteraction (proximity button)
    // ==========================================
    public void Interact()
    {
        // First-ever meeting: play a one-time greeting, then offer the first request
        if (!hasMetNPC)
        {
            hasMetNPC = true;

            PlayDialogue(introDialogue, OfferCurrentStep);
            return;
        }

        // Already met, but the current step hasn't been offered yet
        // (e.g. player just finished the previous request and came back)
        if (!currentStepOffered)
        {
            OfferCurrentStep();
            return;
        }

        // Current step already active - just remind the player what's needed
        if (!IsFullyComplete)
            Debug.Log(DisplayName + ": " + GetObjectiveText());
    }

    // Plays this step's request dialogue (if any), then activates it as a tracked quest
    private void OfferCurrentStep()
    {
        ItemRequestStep step = CurrentStep;
        if (step == null) return; // no more requests from this NPC

        PlayDialogue(step.requestDialogue, ActivateCurrentStep);
    }

    private void ActivateCurrentStep()
    {
        currentStepOffered = true;
        QuestManager.Instance?.RegisterQuest(this);
        QuestManager.Instance?.NotifyProgressUpdated(); // force tracker/board to refresh their text now
    }

    // Human-readable line for the HUD tracker / quest board.
    // Shows a "go talk to them" hint between steps, or the live objective once offered.
    public string GetObjectiveText()
    {
        ItemRequestStep step = CurrentStep;
        if (step == null) return "All requests fulfilled!";

        if (!currentStepOffered)
        {
            string template = (request != null && !string.IsNullOrEmpty(request.talkAgainPrompt))
                ? request.talkAgainPrompt
                : "Talk to {0} for a new request!";
            return string.Format(template, DisplayName);
        }

        string itemName = step.requiredItem != null ? step.requiredItem.itemName : "???";
        return $"Bring {itemsDeliveredThisStep}/{step.quantityNeeded} {itemName} to {DisplayName}";
    }

    // ==========================================
    // Called by AntPickupController before giving
    // ==========================================
    public bool CanAccept(LeafItem item)
    {
        ItemRequestStep step = CurrentStep;
        if (step == null || !currentStepOffered) return false; // not offered yet, or all steps done
        return item.Data == step.requiredItem;
    }

    // ==========================================
    // Called by AntPickupController when handing over
    // ==========================================
    public void ReceiveItem(LeafItem item)
    {
        ItemRequestStep step = CurrentStep;
        if (step == null) return;

        item.RemoveFromLeaf();

        Vector2 randomCircle = Random.insideUnitCircle * dropRadius;
        Vector3 dropPosition = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);
        item.transform.position = dropPosition;

        Destroy(item.gameObject, disappearDelay);

        itemsDeliveredThisStep++;

        if (itemsDeliveredThisStep >= step.quantityNeeded)
        {
            Debug.Log(step.acceptDialogue);

            if (!string.IsNullOrEmpty(step.unlocksMapId))
            {
                MapManager.Instance.Unlock(step.unlocksMapId);
            }

            AdvanceToNextStep();
        }
        else
        {
            Debug.Log($"{itemsDeliveredThisStep}/{step.quantityNeeded} delivered to {name}.");
            QuestManager.Instance?.NotifyProgressUpdated();
        }
    }

    private void AdvanceToNextStep()
    {
        currentStepIndex++;
        itemsDeliveredThisStep = 0;
        currentStepOffered = false; // next request needs a fresh Interact() to activate

        if (IsFullyComplete)
        {
            Debug.Log(name + " has no more requests. Quest chain complete!");
            // QuestManager.Instance.CompleteQuestChain(this);
            QuestManager.Instance?.UnregisterQuest(this);
        }
        else
        {
            Debug.Log(name + " has another request ready - talk to them again!");
            // Stay registered - GetObjectiveText() will show the "talk to them" hint
            // on the board/tracker until the player interacts and offers the next step.
            QuestManager.Instance?.NotifyProgressUpdated();
        }
    }

    //FOR ANIMATIONS//
    private void Awake()
    {
        if (npcAnimation == null) npcAnimation = GetComponent<NPCAnimationController>();
    }

    // Plays a dialogue with chat animations; only waves goodbye when the whole chain is finished
    private void PlayDialogue(DialogueData dialogue, System.Action onDone)
    {
        if (dialogue == null || dialogue.lines.Length == 0 || DialogueManager.Instance == null)
        {
            onDone?.Invoke();
            return;
        }

        int token = ++dialogueToken;
        npcAnimation?.StartChat();

        // Subscribe BEFORE StartDialogue: the first line is shown immediately
        DialogueManager.Instance.OnLineShown -= HandleLineShown;
        DialogueManager.Instance.OnLineShown += HandleLineShown;

        DialogueManager.Instance.StartDialogue(dialogue, () =>
        {
            DialogueManager.Instance.OnLineShown -= HandleLineShown;
            onDone?.Invoke();                                   // may start another dialogue
            if (token == dialogueToken)                         // nothing newer started, so chat is over
            {
                npcAnimation?.EndChat();
                currentEmote = NPCEmote.None;
            }
        });
    }

    // Plays the NPC's emote animation for each dialogue line
    private void HandleLineShown(DialogueData.Line line)
    {
        if (npcAnimation == null) return;

        NPCEmote emote = ToNPCEmote(line.emote);
        if (emote == currentEmote) return; // same emote: let it keep holding

        currentEmote = emote;
        if (emote == NPCEmote.None) npcAnimation.StopEmote();
        else npcAnimation.PlayEmote(emote);
    }

    // DialogueEmote (what you pick on a dialogue line) -> NPCEmote (what the Animator has).
    // Emotes with no NPC animation return None. Never send an id the Animator has no Entry
    // transition for: it would fall into the sub-state machine's default state.
    private static NPCEmote ToNPCEmote(DialogueEmote emote)
    {
        switch (emote)
        {
            case DialogueEmote.Happy: return NPCEmote.Happy;
            case DialogueEmote.Blush: return NPCEmote.Blush;
            case DialogueEmote.Confused: return NPCEmote.Confused;
            case DialogueEmote.Shock: return NPCEmote.Shock;
            case DialogueEmote.Think: return NPCEmote.Think;
            case DialogueEmote.Idea: return NPCEmote.Idea;
            case DialogueEmote.Sad: return NPCEmote.Sad;
            default: return NPCEmote.None; // None, Idea (no animation yet)
        }
    }

    private void OnDisable()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.OnLineShown -= HandleLineShown;
    }

}