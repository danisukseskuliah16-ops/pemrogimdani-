using UnityEngine;
using DaniGame.Player;

namespace DaniGame.Core
{
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { get; private set; }

        [Header("Target & Offset")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(1.5f, 1.4f, -10f);
        [SerializeField] private float smoothSpeed = 0.18f;

        [Header("Zoom & POV Settings")]
        [SerializeField] private float defaultOrthographicSize = 7.0f;
        [SerializeField] private float minZoom = 4.5f;
        [SerializeField] private float maxZoom = 9.5f;
        [SerializeField] private bool allowScrollZoom = true;

        [Header("Bounds")]
        [SerializeField] private float minX = -4f;
        [SerializeField] private float maxX = 935f;
        [SerializeField] private float minY = -0.5f;
        [SerializeField] private float maxY = 14f;

        private Camera cam;
        private float targetZoom = 7.0f;
        private Vector3 currentVelocity;
        private static float shakeTimer = 0f;
        private static float shakeIntensity = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = defaultOrthographicSize;
            }
            targetZoom = defaultOrthographicSize;
        }

        private void Start()
        {
            if (target == null && PlayerStats.Instance != null)
            {
                target = PlayerStats.Instance.transform;
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetZoom(float size)
        {
            targetZoom = Mathf.Clamp(size, minZoom, maxZoom);
        }

        public static void TriggerShake(float intensity = 0.25f, float duration = 0.2f)
        {
            shakeIntensity = intensity;
            shakeTimer = duration;
        }

        private void LateUpdate()
        {
            // Handle Zoom via mouse scroll wheel
            if (allowScrollZoom && cam != null)
            {
                float scroll = InputHelper.GetScrollDelta();
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    targetZoom = Mathf.Clamp(targetZoom - scroll * 0.8f, minZoom, maxZoom);
                }
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, 8f * Time.deltaTime);
            }

            if (target == null)
            {
                if (PlayerStats.Instance != null) target = PlayerStats.Instance.transform;
                else return;
            }

            Vector3 desiredPosition = target.position + offset;
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            desiredPosition.z = offset.z;

            Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothSpeed);

            // Apply screen shake offset
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                Vector3 shakeOffset = (Vector3)Random.insideUnitCircle * shakeIntensity;
                smoothedPosition += shakeOffset;
            }

            transform.position = smoothedPosition;
        }
    }
}
