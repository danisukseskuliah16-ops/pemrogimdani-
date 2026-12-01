using UnityEngine;
using DaniGame.Core;
using DaniGame.Animation;

namespace DaniGame.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float jumpForce = 15f;
        [SerializeField] private LayerMask groundLayer;

        [Header("Ground Check")]
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private float groundCheckRadius = 0.25f;

        private Rigidbody2D rb;
        private BoxCollider2D col;
        private FrameAnimation2D anim;
        private PlayerStats stats;
        private PlayerCombat combat;

        private bool isGrounded = false;
        private bool facingRight = true;
        private float coyoteTimer = 0f;
        private float jumpBufferTimer = 0f;

        public bool IsGrounded => isGrounded;
        public bool FacingRight => facingRight;
        public bool CanMove { get; set; } = true;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<BoxCollider2D>();
            anim = GetComponent<FrameAnimation2D>();
            stats = GetComponent<PlayerStats>();
            combat = GetComponent<PlayerCombat>();

            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Auto-fit BoxCollider2D to match Knight pixel art feet
            col.size = new Vector2(0.9f, 2.1f);
            col.offset = new Vector2(0f, -0.1f);
        }

        private void OnEnable()
        {
            if (stats != null)
            {
                stats.OnPlayerDied += HandleDeath;
                stats.OnPlayerRespawn += HandleRespawn;
            }
        }

        private void OnDisable()
        {
            if (stats != null)
            {
                stats.OnPlayerDied -= HandleDeath;
                stats.OnPlayerRespawn -= HandleRespawn;
            }
        }

        private void Update()
        {
            if (stats != null && stats.isDead) return;

            CheckGrounded();
            HandleInputTimers();
            HandleJump();
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            if (stats != null && stats.isDead) return;

            if (combat != null && combat.IsHeavyThrusting)
            {
                return; // Heavy thrust overrides fixed update velocity
            }

            if (!CanMove || (combat != null && combat.IsAttacking))
            {
                // Slow down quickly during attack
                rb.linearVelocity = new Vector2(Mathf.Lerp(rb.linearVelocity.x, 0, 15f * Time.fixedDeltaTime), rb.linearVelocity.y);
                return;
            }

            float horizontal = InputHelper.GetHorizontalMove();

            if (stats != null && stats.isBlocking)
            {
                horizontal *= 0.25f; // Slow walk while blocking
            }

            rb.linearVelocity = new Vector2(horizontal * moveSpeed, rb.linearVelocity.y);

            if (Mathf.Abs(horizontal) > 0.05f)
            {
                facingRight = horizontal > 0;
                if (anim != null) anim.SetFacing(facingRight);
            }
        }

        private void CheckGrounded()
        {
            if (col == null) return;

            // Use col.Cast to cast the player's collider downwards without self-collision
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = false;
            RaycastHit2D[] results = new RaycastHit2D[6];
            int count = col.Cast(Vector2.down, filter, results, 0.14f);

            bool foundGround = false;
            for (int i = 0; i < count; i++)
            {
                if (results[i].collider != null && results[i].collider.gameObject != gameObject && !results[i].collider.isTrigger)
                {
                    if (results[i].normal.y > 0.4f)
                    {
                        foundGround = true;
                        break;
                    }
                }
            }

            if (foundGround)
            {
                isGrounded = true;
                coyoteTimer = 0.2f;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
                if (coyoteTimer <= 0f)
                {
                    isGrounded = false;
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (contact.normal.y > 0.4f)
                {
                    isGrounded = true;
                    coyoteTimer = 0.2f;
                    return;
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            OnCollisionStay2D(collision);
        }

        private void HandleInputTimers()
        {
            if (InputHelper.IsJumpPressed())
            {
                jumpBufferTimer = 0.2f;
            }
            else
            {
                jumpBufferTimer -= Time.deltaTime;
            }
        }

        private void HandleJump()
        {
            if (!CanMove || (stats != null && stats.isBlocking)) return;

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                isGrounded = false;

                if (anim != null && anim.HasClip("jump_start"))
                {
                    anim.Play("jump_start", true);
                }
            }
        }

        private void UpdateAnimation()
        {
            if (anim == null) return;

            // Combat & action animations take priority
            if (combat != null && (combat.IsAttacking || combat.IsHeavyThrusting))
                return;

            if (stats != null && stats.isBlocking)
            {
                if (anim.HasClip("block")) anim.Play("block");
                return;
            }

            if (!isGrounded)
            {
                if (rb.linearVelocity.y > 0.5f)
                {
                    if (anim.HasClip("jump_start")) anim.Play("jump_start");
                }
                else
                {
                    if (anim.HasClip("jump_fall")) anim.Play("jump_fall");
                }
                return;
            }

            float horizontal = Mathf.Abs(InputHelper.GetHorizontalMove());
            if (horizontal > 0.1f)
            {
                if (anim.HasClip("run")) anim.Play("run");
                else if (anim.HasClip("walk")) anim.Play("walk");
            }
            else
            {
                if (anim.HasClip("idle")) anim.Play("idle");
            }
        }

        private void HandleDeath()
        {
            CanMove = false;
            rb.linearVelocity = Vector2.zero;
            if (anim != null && anim.HasClip("death"))
            {
                anim.Play("death", true);
            }
        }

        private void HandleRespawn()
        {
            CanMove = true;
            if (anim != null && anim.HasClip("idle"))
            {
                anim.Play("idle", true);
            }
        }
    }
}
