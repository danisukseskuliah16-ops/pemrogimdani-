using UnityEngine;
using DaniGame.Core;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Shop
{
    public class ShopTrigger : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 6.5f;
        [SerializeField] private string shopName = "Toko Petualang";

        private bool playerNearby = false;
        private Transform playerTransform;

        private void Start()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        public void SetRadius(float r)
        {
            interactRadius = r;
        }

        public void SetShopName(string name)
        {
            shopName = name;
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
                else return;
            }

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            bool inRange = dist <= interactRadius;

            if (inRange && !playerNearby)
            {
                playerNearby = true;
                if (playerTransform != null)
                {
                    var pStats = playerTransform.GetComponent<PlayerStats>();
                    if (pStats != null)
                    {
                        Vector3 newSpawn = new Vector3(transform.position.x, -2.65f, 0f);
                        if (Vector2.Distance(pStats.SpawnPoint, newSpawn) > 1.5f)
                        {
                            pStats.SetSpawnPoint(newSpawn);
                            FloatingTextManager.ShowText($"🚩 Checkpoint: {shopName}", transform.position + Vector3.up * 2.2f, new Color(0.4f, 1f, 0.7f, 1f), 1.6f);
                        }
                        else
                        {
                            pStats.SetSpawnPoint(newSpawn);
                        }
                    }
                }
                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.RegisterShopInRange(this, true, $"[E] Buka {shopName}");
                }
            }
            else if (!inRange && playerNearby)
            {
                playerNearby = false;
                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.RegisterShopInRange(this, false);
                }
            }
        }

        private void OnDisable()
        {
            if (playerNearby && GameUIManager.Instance != null)
            {
                playerNearby = false;
                GameUIManager.Instance.RegisterShopInRange(this, false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}

