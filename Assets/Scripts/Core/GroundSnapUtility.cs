using System.Collections.Generic;
using UnityEngine;
using DaniGame.Animation;

namespace DaniGame.Core
{
    /// <summary>
    /// Ensures grounded characters, monsters, and rescued companions sit firmly on
    /// the visual grass/stone surface without floating or sinking, using actual sprite bounds.
    /// </summary>
    public static class GroundSnapUtility
    {
        public const float GroundTopY = -3.80f;
        public const float DefaultFootSinkWorld = 0.095f;

        /// <summary>
        /// Inspects loaded idle/walk sprite bounds (or current SpriteRenderer sprite)
        /// and aligns the BoxCollider2D bottom + Transform Y cleanly to GroundTopY.
        /// Skips flying entities (gravityScale &lt;= 0.05f).
        /// </summary>
        public static void SnapColliderAndTransformToGround(
            GameObject go,
            float sinkIntoGrassWorld = DefaultFootSinkWorld,
            float groundTopY = GroundTopY,
            bool adjustColliderHeight = true)
        {
            if (go == null) return;

            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null && rb.gravityScale <= 0.05f) return; // Flying monster stays airborne

            var col = go.GetComponent<BoxCollider2D>();
            var sr = go.GetComponent<SpriteRenderer>();
            if (col == null || sr == null) return;

            if (!TryMeasureSpriteVisualBounds(go, sr, out float footLocalY, out float headLocalY, out float widthLocal))
            {
                return;
            }

            float scaleY = Mathf.Max(0.05f, Mathf.Abs(go.transform.localScale.y));
            float targetColBottomLocal = footLocalY + (sinkIntoGrassWorld / scaleY);

            Vector2 size = col.size;
            if (adjustColliderHeight)
            {
                float visualH = Mathf.Max(0.45f, headLocalY - footLocalY);
                // Keep collider proportional to the real character height while never lifting feet above ground
                float minSaneH = Mathf.Max(0.55f, visualH * 0.88f);
                if (size.y < minSaneH * 0.72f || size.y > visualH * 1.18f)
                {
                    size.y = minSaneH;
                }
                if (size.x < 0.45f)
                {
                    size.x = Mathf.Max(0.65f, widthLocal * 0.65f);
                }
            }

            col.size = size;
            col.offset = new Vector2(col.offset.x, targetColBottomLocal + size.y * 0.5f);

            float newY = groundTopY - (targetColBottomLocal * scaleY);
            Vector3 p = go.transform.position;
            p.y = newY;
            go.transform.position = p;
        }

        /// <summary>
        /// Snaps only transform.position.y using the already-calibrated BoxCollider2D bottom.
        /// </summary>
        public static void SnapTransformYToGround(GameObject go, float groundTopY = GroundTopY)
        {
            if (go == null) return;
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null && rb.gravityScale <= 0.05f) return;

            var col = go.GetComponent<BoxCollider2D>();
            if (col == null) return;

            float scaleY = Mathf.Max(0.05f, Mathf.Abs(go.transform.localScale.y));
            float colBottomLocal = col.offset.y - (col.size.y * 0.5f);
            Vector3 p = go.transform.position;
            p.y = groundTopY - (colBottomLocal * scaleY);
            go.transform.position = p;
        }

        public static bool TryMeasureSpriteVisualBounds(
            GameObject go,
            SpriteRenderer sr,
            out float footLocalY,
            out float headLocalY,
            out float widthLocal)
        {
            footLocalY = 0f;
            headLocalY = 1f;
            widthLocal = 1f;

            var samples = new List<Sprite>();
            var anim = go.GetComponent<FrameAnimation2D>();
            if (anim != null)
            {
                anim.RebuildDictionary();
                AddClipSamples(anim.GetClipFrames("idle"), samples, 4);
                if (samples.Count == 0) AddClipSamples(anim.GetClipFrames("walk"), samples, 4);
                if (samples.Count == 0) AddClipSamples(anim.GetClipFrames("walk_right"), samples, 4);
                if (samples.Count == 0) AddClipSamples(anim.GetClipFrames("run"), samples, 4);
            }

            if (samples.Count == 0 && sr != null && sr.sprite != null)
            {
                samples.Add(sr.sprite);
            }

            if (samples.Count == 0) return false;

            float sumMinY = 0f;
            float maxY = float.MinValue;
            float sumW = 0f;
            int valid = 0;

            for (int i = 0; i < samples.Count; i++)
            {
                var sp = samples[i];
                if (sp == null) continue;
                Bounds b = sp.bounds;
                if (b.size.y <= 0.001f) continue;

                // Use average idle stance foot line so slight animation bobbing stays grounded
                sumMinY += b.min.y;
                if (b.max.y > maxY) maxY = b.max.y;
                sumW += b.size.x;
                valid++;
            }

            if (valid == 0) return false;

            footLocalY = sumMinY / valid;
            headLocalY = maxY;
            widthLocal = sumW / valid;
            return true;
        }

        private static void AddClipSamples(Sprite[] frames, List<Sprite> dst, int maxCount)
        {
            if (frames == null) return;
            int limit = Mathf.Min(frames.Length, maxCount);
            for (int i = 0; i < limit; i++)
            {
                if (frames[i] != null) dst.Add(frames[i]);
            }
        }
    }
}
