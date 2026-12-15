using System.Collections.Generic;
using UnityEngine;
using DaniGame.Enemies;
using DaniGame.UI;

namespace DaniGame.Player
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class CompanionProjectile : MonoBehaviour
    {
        private Vector2 direction = Vector2.right;
        private float speed = 13f;
        private float damage = 15f;
        private float aoeRadius = 0f;
        private Color projectileColor = Color.cyan;
        private CompanionAI owner;
        private SpriteRenderer sr;
        private bool hasHit = false;

        public void Initialize(
            CompanionAI ownerCompanion,
            Vector2 dir,
            float dmg,
            Color tint,
            float moveSpeed = 13f,
            float scale = 1.15f,
            float splashRadius = 0f,
            bool isArrow = false)
        {
            owner = ownerCompanion;
            direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            damage = dmg;
            projectileColor = tint;
            speed = moveSpeed;
            aoeRadius = splashRadius;

            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = isArrow ? CreateArrowSprite() : CreateOrbSprite();
            sr.color = tint;
            sr.sortingOrder = 6;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(scale, scale, 1f);

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.34f;

            Destroy(gameObject, 2.4f);
        }

        private void Update()
        {
            transform.Translate(Vector3.right * (speed * Time.deltaTime), Space.Self);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit) return;

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead) return;

            hasHit = true;

            if (aoeRadius > 0.05f)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
                HashSet<EnemyBase> hitSet = new HashSet<EnemyBase>();
                foreach (var h in hits)
                {
                    var e = h.GetComponentInParent<EnemyBase>();
                    if (e != null && !e.IsDead && !hitSet.Contains(e))
                    {
                        hitSet.Add(e);
                        ApplyHit(e, e == enemy ? damage : damage * 0.65f);
                    }
                }
            }
            else
            {
                ApplyHit(enemy, damage);
            }

            Destroy(gameObject);
        }

        private void ApplyHit(EnemyBase enemy, float dmg)
        {
            bool wasDead = enemy.IsDead;
            Vector2 kb = new Vector2(Mathf.Sign(direction.x) * 4.5f, 2.4f);
            enemy.TakeDamage(dmg, kb);

            if (!wasDead && enemy.IsDead && owner != null)
            {
                owner.RegisterKill();
            }

            if (GameUIManager.Instance != null && enemy.Tier < 4 && !enemy.IsDead)
            {
                GameUIManager.Instance.RegisterTargetEnemy(enemy);
            }
        }

        private static Sprite CreateArrowSprite()
        {
            int w = 22, h = 10;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] cols = new Color[w * h];
            tex.SetPixels(cols);

            for (int x = 2; x < 16; x++)
            {
                tex.SetPixel(x, 4, Color.white);
                tex.SetPixel(x, 5, Color.white);
            }
            for (int x = 15; x <= 20; x++)
            {
                int spread = Mathf.Max(0, 20 - x) / 2;
                for (int y = 4 - spread; y <= 5 + spread; y++)
                {
                    if (y >= 0 && y < h) tex.SetPixel(x, y, new Color(1f, 0.95f, 0.7f, 1f));
                }
            }
            tex.SetPixel(2, 3, new Color(0.6f, 1f, 0.85f, 1f));
            tex.SetPixel(2, 6, new Color(0.6f, 1f, 0.85f, 1f));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        }

        private static Sprite CreateOrbSprite()
        {
            int s = 20;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float r = s * 0.44f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d <= r * 0.45f) tex.SetPixel(x, y, Color.white);
                    else if (d <= r * 0.82f) tex.SetPixel(x, y, new Color(0.95f, 0.85f, 1f, 0.95f));
                    else if (d <= r) tex.SetPixel(x, y, new Color(0.7f, 0.4f, 1f, 0.55f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
