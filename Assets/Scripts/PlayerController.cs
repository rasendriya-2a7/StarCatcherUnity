using UnityEngine;
using UnityEngine.InputSystem;

namespace StarCatcher
{
    /// <summary>
    /// Controls horizontal paddle movement using keyboard and on-screen hold buttons.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public float playerSpeed = 9.5f;
        public float minX = -8f;
        public float maxX = 8f;

        private bool _holdLeft;
        private bool _holdRight;
        private Vector3 _initialPosition;

        private void Reset()
        {
            ConfigureRigidbody();
        }

        private void Awake()
        {
            _initialPosition = transform.position;
            ConfigureRigidbody();
        }

        private void ConfigureRigidbody()
        {
            var rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            float direction = 0f;
            var keyboard = Keyboard.current;

            bool leftPressed = _holdLeft || (keyboard != null && (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed));
            bool rightPressed = _holdRight || (keyboard != null && (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed));

            if (leftPressed)
            {
                direction -= 1f;
            }
            if (rightPressed)
            {
                direction += 1f;
            }

            if (Mathf.Approximately(direction, 0f))
            {
                return;
            }

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + direction * playerSpeed * Time.deltaTime, minX, maxX);
            transform.position = pos;
        }

        public void SetHoldLeft(bool held)
        {
            _holdLeft = held;
        }

        public void SetHoldRight(bool held)
        {
            _holdRight = held;
        }

        public void ResetPosition()
        {
            Vector3 pos = transform.position;
            pos.x = _initialPosition.x;
            transform.position = pos;
            _holdLeft = false;
            _holdRight = false;
        }
    }
}
