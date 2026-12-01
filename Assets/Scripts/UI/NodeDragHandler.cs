using UnityEngine;
using UnityEngine.EventSystems;

namespace CatDogTD
{
    /// <summary>
    /// Lets the player drag a campaign node to reposition it while edit mode is on.
    /// The final anchored position is persisted through a callback so it survives restarts.
    /// </summary>
    public class NodeDragHandler : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        public int level;
        public RectTransform content;
        public Canvas canvas;
        public System.Action<int, Vector2> onMoved;

        private RectTransform rt;

        private void Awake()
        {
            rt = GetComponent<RectTransform>();
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            if (canvas == null || rt == null) return;
            rt.anchoredPosition += eventData.delta / canvas.scaleFactor;

            var r = content.rect;
            rt.anchoredPosition = new Vector2(
                Mathf.Clamp(rt.anchoredPosition.x, 0f, r.width),
                Mathf.Clamp(rt.anchoredPosition.y, -r.height * 0.5f, r.height * 0.5f));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (onMoved != null && rt != null) onMoved(level, rt.anchoredPosition);
        }
    }
}