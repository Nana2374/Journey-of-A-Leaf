using UnityEngine;

public class SfxEventRelay : MonoBehaviour
{
    PlayerSfx sfx;
    void Awake() => sfx = GetComponentInParent<PlayerSfx>();

    public void Footstep(AnimationEvent e) => sfx.Footstep(e);
    public void Jump() => sfx.Jump();
    public void Land() => sfx.Land();
}
