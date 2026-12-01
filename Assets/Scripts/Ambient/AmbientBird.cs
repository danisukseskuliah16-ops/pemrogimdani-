using UnityEngine;
using DaniGame.Animation;

namespace DaniGame.Ambient
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AmbientBird : MonoBehaviour
    {
        [Header("Flight Corridor")]
        [SerializeField] private float flightSpeed = 3.0f;
        [SerializeField] private float patrolRadius = 22f;
        [SerializeField] private float bobAmplitude = 0.45f;
        [SerializeField] private float bobFrequency = 2.0f;

        [Header("Flight Dynamics")]
        [SerializeField] private float flapDuration = 3.5f;
        [SerializeField] private float glideDuration = 1.8f;

        private Vector3 originPos;
        private int direction = 1; // 1 = right, -1 = left
        private float stateTimer = 0f;
        private bool isGliding = false;
        private float bobTimer = 0f;
        private SpriteRenderer sr;
        private FrameAnimation2D anim;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            anim = GetComponent<FrameAnimation2D>();
            originPos = transform.position;

            // Fix sprite renderer draw mode so bird isn't stretched or tiled!
            if (sr != null)
            {
                sr.drawMode = SpriteDrawMode.Simple;
                sr.sortingOrder = 3; // Layer above background canopy
            }

            // Slight random phase offset so multiple birds don't flap or turn in sync
            bobTimer = Random.Range(0f, Mathf.PI * 2f);
            direction = Random.value > 0.5f ? 1 : -1;
            flightSpeed += Random.Range(-0.35f, 0.45f);

            UpdateFacing();
        }

        private void Update()
        {
            bobTimer += Time.deltaTime;
            stateTimer += Time.deltaTime;

            // Cycle between active flapping and gliding
            if (!isGliding && stateTimer >= flapDuration)
            {
                isGliding = true;
                stateTimer = 0f;
                PlayGlideAnimation();
            }
            else if (isGliding && stateTimer >= glideDuration)
            {
                isGliding = false;
                stateTimer = 0f;
                PlayFlapAnimation();
            }

            // Horizontal Translation
            float moveStep = direction * flightSpeed * (isGliding ? 1.15f : 1.0f) * Time.deltaTime;
            Vector3 currentPos = transform.position;
            currentPos.x += moveStep;

            // Natural Sinusoidal Bobbing (relaxed during glide)
            float currentBobAmp = isGliding ? (bobAmplitude * 0.25f) : bobAmplitude;
            currentPos.y = originPos.y + Mathf.Sin(bobTimer * bobFrequency) * currentBobAmp;

            transform.position = currentPos;

            // Turn around when reaching patrol radius boundaries
            float offsetFromOrigin = currentPos.x - originPos.x;
            if (direction > 0 && offsetFromOrigin >= patrolRadius)
            {
                direction = -1;
                UpdateFacing();
            }
            else if (direction < 0 && offsetFromOrigin <= -patrolRadius)
            {
                direction = 1;
                UpdateFacing();
            }
        }

        private void UpdateFacing()
        {
            if (isGliding) PlayGlideAnimation();
            else PlayFlapAnimation();
        }

        private void PlayFlapAnimation()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();

            if (anim != null)
            {
                if (direction > 0)
                {
                    // Flying RIGHT:
                    if (anim.HasClip("fly_right"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("fly_right");
                    }
                    else if (anim.HasClip("fly"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("fly");
                    }
                    else if (anim.HasClip("fly_left"))
                    {
                        if (sr != null) sr.flipX = true;
                        anim.Play("fly_left");
                    }
                }
                else
                {
                    // Flying LEFT:
                    // fly_left is drawn facing left, so flipX must be false!
                    if (anim.HasClip("fly_left"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("fly_left");
                    }
                    else if (anim.HasClip("fly"))
                    {
                        // Fallback clip 'fly' is drawn facing right, flip it horizontally
                        if (sr != null) sr.flipX = true;
                        anim.Play("fly");
                    }
                    else if (anim.HasClip("fly_right"))
                    {
                        if (sr != null) sr.flipX = true;
                        anim.Play("fly_right");
                    }
                }
            }
            else if (sr != null)
            {
                // Fallback for static sprite (native frames default to fly_left)
                sr.flipX = (direction > 0);
            }
        }

        private void PlayGlideAnimation()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();

            if (anim != null)
            {
                if (direction > 0)
                {
                    // Gliding RIGHT:
                    if (anim.HasClip("glide_right"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("glide_right");
                    }
                    else if (anim.HasClip("glide"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("glide");
                    }
                    else if (anim.HasClip("glide_left"))
                    {
                        if (sr != null) sr.flipX = true;
                        anim.Play("glide_left");
                    }
                    else
                    {
                        PlayFlapAnimation();
                    }
                }
                else
                {
                    // Gliding LEFT:
                    // glide_left is drawn facing left, so flipX must be false!
                    if (anim.HasClip("glide_left"))
                    {
                        if (sr != null) sr.flipX = false;
                        anim.Play("glide_left");
                    }
                    else if (anim.HasClip("glide"))
                    {
                        if (sr != null) sr.flipX = true;
                        anim.Play("glide");
                    }
                    else if (anim.HasClip("glide_right"))
                    {
                        if (sr != null) sr.flipX = true;
                        anim.Play("glide_right");
                    }
                    else
                    {
                        PlayFlapAnimation();
                    }
                }
            }
            else if (sr != null)
            {
                sr.flipX = (direction > 0);
            }
        }
    }
}
