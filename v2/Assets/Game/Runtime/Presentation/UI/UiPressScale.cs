using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Squashes a button slightly while it is held and springs back on release (unscaled time, works when paused).
    public sealed class UiPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.92f;
        [SerializeField] private float speed = 18f;

        private Vector3 baseScale = Vector3.one;
        private float target = 1f;
        private float current = 1f;
        private Selectable selectable;

        private void Awake()
        {
            baseScale = transform.localScale;
            selectable = GetComponent<Selectable>();
        }

        private void OnDisable()
        {
            target = current = 1f;
            transform.localScale = baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable == null || selectable.IsInteractable()) target = pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) => target = 1f;
        public void OnPointerExit(PointerEventData eventData) => target = 1f;

        private void Update()
        {
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, speed * Time.unscaledDeltaTime * Mathf.Abs(1f - pressedScale) * 4f);
            transform.localScale = baseScale * current;
        }
    }
}
