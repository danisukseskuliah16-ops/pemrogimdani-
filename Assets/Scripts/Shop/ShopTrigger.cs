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
                        pStats.SetSpawnPoint(new Vector3(transform.position.x, -2.65f, 0));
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

