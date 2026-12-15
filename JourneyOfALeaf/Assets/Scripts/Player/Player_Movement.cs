using UnityEngine;
public class Player_Movement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float playerSpeed = 5.0f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravityValue = -9.81f;
    [Header("Ground Detection")]
    [Tooltip("How long (seconds) IsGrounded stays true after the controller briefly loses the ground. Stops slope flicker reaching the Animator.")]
    [SerializeField] private float groundedGraceTime = 0.1f;
    [Tooltip("Surfaces flatter than this count as ground for slope-walking. Walls and steeper faces are ignored.")]
    [SerializeField] private float maxGroundAngle = 60f;
    [Header("References")]
    public CharacterController controller;
    // All raw input reading and camera-relative direction math now lives
    // in Player_Input. This script just consumes the result.
    private Player_Input playerInput;
    private Vector3 playerVelocity;
    private bool groundedPlayer;
    private float lastGroundedTime = -999f;
    private Vector3 groundNormal = Vector3.up;

    // Use THIS (not controller.isGrounded) for the Animator's IsGrounded parameter.
    // It stays true for a short grace period so one-frame flicker on slopes is ignored.
    public bool IsGrounded => Time.time - lastGroundedTime <= groundedGraceTime;

    // True from the moment a jump is actually triggered (button/key) until the player lands.
    // Use THIS for the jump animation: slopes and ledges can never set it.
    public bool IsJumping { get; private set; }

    // Set true by the UI Jump Button's OnClick(), consumed next Update
    private bool jumpButtonPressed = false;
    // Controlled by Player_Glide
    public bool IsGliding { get; private set; }
    // Controlled by PlayerWaterFloater
    public bool IsInWater { get; private set; }
    private void OnEnable()
    {
        playerInput = GetComponent<Player_Input>();
    }
    private void Update()
    {
        groundedPlayer = controller.isGrounded;
        if (groundedPlayer) lastGroundedTime = Time.time;
        // Landed: the jump is over (only once we're no longer moving upward)
        if (groundedPlayer && IsJumping && playerVelocity.y <= 0f) IsJumping = false;
        // -----------------------------------------
        // GROUNDING
        // -----------------------------------------
        if (groundedPlayer && playerVelocity.y < 0f)
        {
            playerVelocity.y = -2f;
        }
        // -----------------------------------------
        // MOVEMENT INPUT (camera-relative, computed in Player_Input)
        // -----------------------------------------
        Vector3 move = playerInput.MoveDirection;

        // -----------------------------------------
        // ROTATION
        // -----------------------------------------
        if (move.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(move, Vector3.up);
        }
        // -----------------------------------------
        // JUMP
        // -----------------------------------------
        bool jumpTriggered =
            playerInput.JumpPressedThisFrame ||
            jumpButtonPressed;
        if (groundedPlayer &&
            jumpTriggered &&
            !IsGliding &&
            !IsInWater)
        {
            playerVelocity.y =
                Mathf.Sqrt(
                    jumpHeight * -2f * gravityValue
                );
            lastGroundedTime = -999f; // leaving the ground on purpose: no grace period
            IsJumping = true;
        }
        // Reset the UI button flag every frame after it's been checked
        jumpButtonPressed = false;
        // -----------------------------------------
        // GRAVITY
        // -----------------------------------------
        if (!IsGliding && !IsInWater)
        {
            playerVelocity.y +=
                gravityValue * Time.deltaTime;
        }
        // -----------------------------------------
        // MOVEMENT
        // -----------------------------------------
        Vector3 horizontal = move * playerSpeed;
        horizontal.y = 0f;
        float slopeY = 0f;

        // Walk ALONG the slope surface instead of straight ahead, so the ant stays
        // pressed to the ground going up or down (prevents losing ground contact).
        if (groundedPlayer && playerVelocity.y <= 0f && !IsGliding && !IsInWater
            && horizontal.sqrMagnitude > 0.0001f)
        {
            Vector3 along = Vector3.ProjectOnPlane(horizontal, groundNormal);
            if (along.sqrMagnitude > 0.0001f)
            {
                along = along.normalized * horizontal.magnitude; // keep walking speed constant
                horizontal = new Vector3(along.x, 0f, along.z);
                slopeY = along.y;
            }
        }

        Vector3 finalMove = horizontal;
        finalMove.y = playerVelocity.y + slopeY;
        controller.Move(
            finalMove * Time.deltaTime
        );
    }

    // Remember the angle of the ground we're standing on (ignores walls and steep faces)
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Vector3.Angle(hit.normal, Vector3.up) <= maxGroundAngle)
            groundNormal = hit.normal;
    }
    // Call this from the UI Jump Button's OnClick() event
    public void TriggerJump()
    {
        jumpButtonPressed = true;
    }
    // Called by Player_Glide
    public void SetGliding(bool gliding)
    {
        IsGliding = gliding;
        if (gliding)
        {
            IsJumping = false; // gliding has its own animation
            // Remove normal falling velocity
            playerVelocity.y = 0f;
        }
    }
    // Called by PlayerWaterFloater when the player enters/exits the water volume
    public void SetInWater(bool inWater)
    {
        IsInWater = inWater;
        if (inWater)
        {
            IsJumping = false;
            // Remove normal falling/jumping velocity so gravity doesn't
            // keep accumulating underneath the float correction
            playerVelocity.y = 0f;
        }
    }
    // Allows Player_Glide to control vertical movement
    public void SetVerticalVelocity(float velocity)
    {
        playerVelocity.y = velocity;
    }
    public float GetVerticalVelocity()
    {
        return playerVelocity.y;
    }
}