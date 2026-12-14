using UnityEngine;

namespace StarCatcher
{
    /// <summary>
    /// Moves falling stars and meteors downward and notifies GameManager when caught by Player.
    /// </summary>
    public class FallingItem : MonoBehaviour
    {
        public bool isMeteor;
        public float fallSpeed = 3.5f;
        public float destroyY = -6f;

        private bool _consumed;

        private void Awake()
        {
            var rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                return;
            }

            transform.Translate(Vector3.down * (fallSpeed * Time.deltaTime), Space.World);

            if (transform.position.y < destroyY)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_consumed || !other.CompareTag("Player"))
            {
                return;
            }

            _consumed = true;
            GameManager.Instance?.HandleItemCaught(isMeteor, transform.position);
            Destroy(gameObject);
        }
    }
}
