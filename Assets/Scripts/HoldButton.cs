using UnityEngine;
using UnityEngine.EventSystems;

namespace StarCatcher
{
    /// <summary>
    /// Handles press-and-hold touch/mouse controls for on-screen Left and Right buttons.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool isLeft;
        public PlayerController player;

        private void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }
        }

        private void SetPressed(bool pressed)
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }
            if (player == null)
            {
                return;
            }

            if (isLeft)
            {
                player.SetHoldLeft(pressed);
            }
            else
            {
                player.SetHoldRight(pressed);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            SetPressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetPressed(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetPressed(false);
        }

        private void OnDisable()
        {
            SetPressed(false);
        }
    }
}
