using UnityEngine;
using DaniGame.Player;

namespace DaniGame.Enemies
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class BossFireBreath : MonoBehaviour
    {
        [SerializeField] private float speed = 7.2f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float lifeTime = 3f;

        private Vector2 direction = Vector2.left;
        private SpriteRenderer sr;

        public void Initialize(Vector2 dir, float fireDamage)
        {
            direction = dir.normalized;
            damage = fireDamage;

            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            if (sr.sprite == null)
            {
                sr.sprite = CreateFireballSprite();
            }

            sr.color = new Color(1f, 0.45f, 0.1f, 1f);
            transform.localScale = new Vector3(1.6f, 1.6f, 1f);

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            transform.Translate(direction * speed * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var pStats = collision.GetComponentInParent<PlayerStats>();
            if (pStats != null && !pStats.isDead)
            {
                Vector2 knockback = new Vector2(direction.x * 7f, 3.5f);
                pStats.TakeDamage(damage, knockback);
                Destroy(gameObject);
                return;
            }

            var comp = collision.GetComponentInParent<CompanionAI>();
            if (comp != null && comp.IsActiveForCombat)
            {
                Vector2 knockback = new Vector2(direction.x * 5f, 2.8f);
                comp.TakeDamage(damage, knockback);
                Destroy(gameObject);
            }
        }

        private Sprite CreateFireballSprite()
        {
            int size = 24;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color core = new Color(1f, 1f, 0.8f, 1f);
            Color fire = new Color(1f, 0.4f, 0.05f, 1f);
            Color outer = new Color(0.8f, 0.15f, 0.05f, 0.8f);
            Color clear = new Color(0, 0, 0, 0);

            Vector2 center = new Vector2(size / 2f, size / 2f);
            float radius = size / 2f - 1;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist < radius * 0.35f) tex.SetPixel(x, y, core);
                    else if (dist < radius * 0.75f) tex.SetPixel(x, y, fire);
                    else if (dist <= radius) tex.SetPixel(x, y, outer);
                    else tex.SetPixel(x, y, clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
