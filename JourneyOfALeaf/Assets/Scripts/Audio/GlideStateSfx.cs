using UnityEngine;

public class GlideStateSfx : StateMachineBehaviour
{
    public enum Phase { Start, Loop, End }

    [SerializeField] Phase phase;

    PlayerSfx sfx;

    public override void OnStateEnter(Animator a, AnimatorStateInfo s, int l)
    {
        if (sfx == null) sfx = a.GetComponentInParent<PlayerSfx>();

        switch (phase)
        {
            case Phase.Start: sfx.GlideStart(); break;
            case Phase.Loop: sfx.GlideLoop(); break;
            case Phase.End: sfx.GlideEnd(); break;
        }
    }

    public override void OnStateExit(Animator a, AnimatorStateInfo s, int l)
    {
        if (phase == Phase.Loop && sfx != null) sfx.StopLoop();
    }
}