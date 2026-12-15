using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DaniGame.Animation
{
    [System.Serializable]
    public class AnimationClip2D
    {
        public string clipName;
        public Sprite[] frames;
        public float fps = 12f;
        public bool loop = true;

        public AnimationClip2D(string name, Sprite[] frames, float fps = 12f, bool loop = true)
        {
            this.clipName = name;
            this.frames = frames;
            this.fps = fps;
            this.loop = loop;
        }
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class FrameAnimation2D : MonoBehaviour
    {
        [SerializeField] private List<AnimationClip2D> clips = new List<AnimationClip2D>();
        [SerializeField] private bool autoPlayFirstClip = false;
        private Dictionary<string, AnimationClip2D> clipDict = new Dictionary<string, AnimationClip2D>();

        public void SetAutoPlay(bool enabled) => autoPlayFirstClip = enabled;

        private void Start()
        {
            if (autoPlayFirstClip && !isPlaying && clips.Count > 0 && clips[0] != null)
            {
                Play(clips[0].clipName);
            }
        }

        private SpriteRenderer spriteRenderer;
        private AnimationClip2D currentClip;
        private int currentFrameIndex = 0;
        private float frameTimer = 0f;
        private Action onCompleteCallback;
        private bool isPlaying = false;
        private Color originalColor = Color.white;
        private Coroutine flashCoroutine;

        private void Awake()
        {
            EnsureSpriteRenderer();
            originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            RebuildDictionary();
            if (spriteRenderer != null && spriteRenderer.sprite == null)
            {
                Sprite fallback = GetClipFirstSprite("idle") ?? GetClipFirstSprite("fly_right") ?? GetClipFirstSprite("fly");
                if (fallback != null) spriteRenderer.sprite = fallback;
            }
        }

        private void EnsureSpriteRenderer()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void RebuildDictionary()
        {
            clipDict.Clear();
            foreach (var clip in clips)
            {
                if (clip != null && !string.IsNullOrEmpty(clip.clipName))
                {
                    clipDict[clip.clipName.ToLower()] = clip;
                }
            }
        }

        public void AddClip(string name, Sprite[] frames, float fps = 12f, bool loop = true)
        {
            if (frames == null || frames.Length == 0) return;
            string key = name.ToLower();
            var clip = new AnimationClip2D(name, frames, fps, loop);
            clipDict[key] = clip;

            int existingIdx = clips.FindIndex(c => c.clipName.ToLower() == key);
            if (existingIdx >= 0) clips[existingIdx] = clip;
            else clips.Add(clip);
        }

        public bool HasClip(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return clipDict.ContainsKey(name.ToLower());
        }

        public bool HasValidClip(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (!clipDict.TryGetValue(name.ToLower(), out var clip) || clip == null || clip.frames == null || clip.frames.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < clip.frames.Length; i++)
            {
                if (clip.frames[i] == null) return false;
            }
            return true;
        }

        public Sprite GetClipFirstSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (clipDict.TryGetValue(name.ToLower(), out var clip) && clip != null && clip.frames != null)
            {
                for (int i = 0; i < clip.frames.Length; i++)
                {
                    if (clip.frames[i] != null) return clip.frames[i];
                }
            }
            return null;
        }

        public Sprite[] GetClipFrames(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (clipDict.TryGetValue(name.ToLower(), out var clip))
            {
                return clip?.frames;
            }
            return null;
        }

        public void Play(string name, bool forceRestart = false, Action onComplete = null)
        {
            EnsureSpriteRenderer();
            string key = name.ToLower();
            if (!clipDict.TryGetValue(key, out var clip))
            {
                return;
            }

            if (!forceRestart && currentClip == clip && isPlaying)
            {
                return;
            }

            currentClip = clip;
            currentFrameIndex = 0;
            frameTimer = 0f;
            isPlaying = true;
            onCompleteCallback = onComplete;

            Sprite firstValid = GetClipFirstSprite(key);
            if (spriteRenderer != null && firstValid != null)
            {
                spriteRenderer.sprite = firstValid;
            }
        }

        public void Stop()
        {
            isPlaying = false;
        }

        public bool IsPlaying(string name)
        {
            return isPlaying && currentClip != null && currentClip.clipName.Equals(name, StringComparison.OrdinalIgnoreCase);
        }

        public string GetCurrentClipName()
        {
            return currentClip != null ? currentClip.clipName : string.Empty;
        }

        public void SetFacing(bool facingRight)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !facingRight;
            }
        }

        public bool IsFacingRight()
        {
            return spriteRenderer != null ? !spriteRenderer.flipX : true;
        }

        private void Update()
        {
            if (!isPlaying || currentClip == null || currentClip.frames == null || currentClip.frames.Length == 0)
                return;

            float frameDuration = 1f / Mathf.Max(currentClip.fps, 1f);
            frameTimer += Time.deltaTime;

            if (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                currentFrameIndex++;

                if (currentFrameIndex >= currentClip.frames.Length)
                {
                    if (currentClip.loop)
                    {
                        currentFrameIndex = 0;
                    }
                    else
                    {
                        currentFrameIndex = currentClip.frames.Length - 1;
                        isPlaying = false;
                        var cb = onCompleteCallback;
                        onCompleteCallback = null;
                        cb?.Invoke();
                        return;
                    }
                }

                if (currentFrameIndex < currentClip.frames.Length && currentClip.frames[currentFrameIndex] != null)
                {
                    spriteRenderer.sprite = currentClip.frames[currentFrameIndex];
                }
            }
        }

        public void FlashColor(Color color, float duration = 0.15f)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
                yield return new WaitForSeconds(duration);
                spriteRenderer.color = originalColor;
            }
            flashCoroutine = null;
        }
    }
}
