using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Debug.DrawRay(transform.position, Vector3.down * 1f, Color.red);

    public enum FacingDirection
    {
        left, right
    }

    [Header("References")]
    public Rigidbody2D body2D;
    public Collider2D playerCollision;

    [Header("Horizontal")]
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float decelerationTime = 0.15f;

    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    public float coyoteTime = 0.15f;

    private float coyoteTimeCounter;

    [Header("Ground Checking")]
    public Vector2 groundCheckOffset = new (0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Dash")]
    public float dashDistance = 3f;
    public float dashCD = 1f;
    public LayerMask dashMask; //Surfaces the teleport won't bypass (prevent the player from teleporting inside a wall)
    float dashCDTimer;
    bool dashBindPressed;

    private float acceleration;
    private float deceleration;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;

    private Vector2 velocity;

    private bool isGrounded = false;
    private bool isJumping = false;

    private FacingDirection facingDirection = FacingDirection.right;

    private Keyboard keyboard;

    void Start()
    {
        body2D.gravityScale = 0;

        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = gravity;

        keyboard = Keyboard.current;
    }

    void Update()
    {
		if (isGrounded)
		{
			coyoteTimeCounter = coyoteTime;
		}
		else
		{
			coyoteTimeCounter -= Time.deltaTime;
		}

        //If the Cooldown timer is greater than 0, count down overtime
        if (dashCDTimer > 0f)
        {
            dashCDTimer -= Time.deltaTime;
        }

		CheckForGround();

        Vector2 playerInput = new ();

        if (keyboard.aKey.isPressed)
        {
            playerInput.x += -1;
            facingDirection = FacingDirection.left;
        }

        if (keyboard.dKey.isPressed)
        {
            playerInput.x += 1;
            facingDirection = FacingDirection.right;
        }

        if (keyboard.spaceKey.wasPressedThisFrame && isGrounded)
        {
            isJumping = true;
        }
        //Ensure that when the required key is pressed and we are able to trigger coyote time, that you can't jump again by setting the timer back to 0
		if (keyboard.spaceKey.wasPressedThisFrame && coyoteTimeCounter > 0f)
		{
			isJumping = true;
			coyoteTimeCounter = 0f;
		}

        //If left shift key is pressed this frame, make the dashBindPressed check equal true and make the Cooldown Timer equal to the current dash Cooldown
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && dashCDTimer <= 0f)
        {
            dashBindPressed = true;
            dashCDTimer = dashCD;
        }

		MovementUpdate(playerInput);
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
			velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (dashBindPressed)
        {
            Dash();
            dashBindPressed = false;
        }
        
        if (!isGrounded)
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
        }
        else
        {
            velocity.y = 0;
        }

        if (isJumping)
        {
            velocity.y = jumpVelocity;
            isJumping = false;
        }
        
        body2D.linearVelocity = velocity;
    }

	private void Dash()
    {
		//https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/physics2d/boxcast
		//https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/collider2d/bounds
		//https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/physics2d
		//https://docs.unity3d.com/6000.1/Documentation/ScriptReference/Rigidbody2D.MovePosition.html
		//https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d
		//A combination of all of these methods were used. Most we covered during the Journal 5 show and tell

		//Determine the horizontal direction and starting maximum distance for a dash before checking for walls.
        //Convert facing direction enum into a multiplier, where positive is right and negative is left, using a ternary operator
		float direction = (facingDirection == FacingDirection.right) ? 1 : -1;
        Vector2 moveDirection = new Vector2(direction, 0f);
        float maxDistance = dashDistance;

        //Player collider bounds, pushed forward to avoid dashing inside a wall
        //If the playerCollider exists, (nullcheck) get the world space bounding box of the playerCollider (or bounds) as well as set the boxSize variable to the collider's width and (height at a slightly reduced number) so the floor isn't detected as a wall
        if (playerCollision != null)
        {
            Bounds bounds = playerCollision.bounds;
            Vector2 boxSize = new Vector2(bounds.size.x, bounds.size.y);

            //Declare a new raycaast2D avraible, which equals a Physics2D BoxCast. The BoxCast takes the moveDirection for a max distance declared by maxDistance, checking only for collisions in the dashMask layer
            RaycastHit2D hit = Physics2D.BoxCast(bounds.center, boxSize, 0f, moveDirection, maxDistance, dashMask);

            //If a dash does strike a collider in the dashMask layer, the maxDistance is clamped to 0 and sets the player's horizontal velocity to 0 so they can't dash past the wall or terrain blocking  them
            if (hit.collider != null)
            {
                maxDistance = Mathf.Max(0f, hit.distance);
                velocity.x = 0f;
            }
        }

        Vector2 targetPos = body2D.position + moveDirection * maxDistance;
        body2D.MovePosition(targetPos);
    }
    private void CheckForGround()
    {
        isGrounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);
    }

    public bool IsWalking()
    {
        return velocity.x != 0;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public FacingDirection GetFacingDirection()
    {
        return facingDirection;
    }

    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
}
