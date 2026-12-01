using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Place this on buildable plot markers over your SVG map.
    /// Requires a Collider2D so mobile touch / mouse raycasts can detect taps.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TowerSpot : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer plotVisual;
        [SerializeField] private bool hideDefaultCircle = true;
        [SerializeField, Tooltip("Offset riêng của tháp so với tâm bệ. Chỉnh khi bệ nằm lệch khỏi vị trí đặt tháp trong hình nền.")]
        private Vector2 towerBuildOffset;
        [SerializeField, Tooltip("Drag the Tower Base handle in Scene view to align the sprite with the stone pad.")]
        private Vector2 towerVisualOffset;
        [SerializeField, Range(0.4f, 1.5f), Tooltip("Per spot scale for the tower artwork.")]
        private float towerArtScale = 1f;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.95f, 0.45f, 0.28f);

        private SpriteRenderer buildPadVisual;
        private bool isHighlighted;
        private bool isHovered;

        public Tower CurrentTower { get; private set; }
        public bool IsOccupied => CurrentTower != null;
        public Vector3 TowerBuildPosition
        {
            get
            {
                return CircleCenter + (Vector3)towerBuildOffset;
            }
        }
        public Vector3 CircleCenter
        {
            get
            {
                if (plotVisual == null) plotVisual = GetComponent<SpriteRenderer>();
                return plotVisual != null ? plotVisual.transform.position : transform.position;
            }
        }
        public Vector2 TowerVisualOffset => towerVisualOffset;
        public float TowerArtScale => towerArtScale;
        public Vector3 TowerVisualBasePosition => CircleCenter +
            transform.TransformVector(new Vector3(towerVisualOffset.x, towerVisualOffset.y, 0f)) +
            Vector3.down * (BuildCircleDiameter * 0.5f);
        public float BuildCircleDiameter
        {
            get
            {
                if (plotVisual == null) plotVisual = GetComponent<SpriteRenderer>();
                if (plotVisual != null && plotVisual.sprite != null)
                {
                    float width = plotVisual.drawMode == SpriteDrawMode.Simple
                        ? plotVisual.sprite.bounds.size.x
                        : plotVisual.size.x;
                    return width * Mathf.Abs(plotVisual.transform.lossyScale.x);
                }

                var circle = GetComponent<CircleCollider2D>();
                return circle != null
                    ? circle.radius * 2f * Mathf.Abs(transform.lossyScale.x)
                    : 1.21f;
            }
        }

        private void Awake()
        {
            if (plotVisual == null) plotVisual = GetComponent<SpriteRenderer>();
            if (hideDefaultCircle && plotVisual != null)
            {
                plotVisual.enabled = false;
            }
            SetHighlighted(false);
        }

        public void AssignTower(Tower tower)
        {
            CurrentTower = tower;
            isHighlighted = false;
            isHovered = false;
            if (plotVisual != null) plotVisual.enabled = false;
            if (buildPadVisual != null) buildPadVisual.enabled = false;
        }

        public void ClearTower()
        {
            CurrentTower = null;
            isHighlighted = false;
            isHovered = false;
            RefreshHighlight();
        }

        public void SetBuildPadVisual(Sprite sprite)
        {
            if (sprite == null) return;
            if (plotVisual == null) plotVisual = GetComponent<SpriteRenderer>();

            if (buildPadVisual == null)
            {
                var padObject = new GameObject("BuildPadVisual");
                padObject.transform.SetParent(transform, false);
                buildPadVisual = padObject.AddComponent<SpriteRenderer>();
            }

            buildPadVisual.sprite = sprite;
            buildPadVisual.color = Color.white;
            buildPadVisual.sortingLayerID = plotVisual != null ? plotVisual.sortingLayerID : 0;
            buildPadVisual.sortingOrder = plotVisual != null ? plotVisual.sortingOrder : 2;
            buildPadVisual.transform.localScale = Vector3.one;
            buildPadVisual.transform.localPosition = -sprite.bounds.center;
            RefreshHighlight();
        }

        public void SetHighlighted(bool highlighted)
        {
            isHighlighted = highlighted;
            RefreshHighlight();
        }

        public void SetHovered(bool hovered)
        {
            isHovered = hovered;
            RefreshHighlight();
        }

        private void RefreshHighlight()
        {
            if (IsOccupied)
            {
                if (plotVisual != null) plotVisual.enabled = false;
                if (buildPadVisual != null) buildPadVisual.enabled = false;
                return;
            }

            if (buildPadVisual != null)
            {
                if (plotVisual != null && hideDefaultCircle) plotVisual.enabled = false;
                buildPadVisual.enabled = true;
                buildPadVisual.color = isHighlighted
                    ? new Color(1f, 0.83f, 0.52f, 1f)
                    : isHovered ? new Color(1f, 0.94f, 0.79f, 1f) : Color.white;
                return;
            }

            if (plotVisual == null) return;
            if (hideDefaultCircle)
            {
                bool show = isHighlighted || isHovered;
                plotVisual.enabled = show;
                plotVisual.color = isHighlighted
                    ? selectedColor
                    : new Color(1f, 0.82f, 0.42f, 0.28f);
            }
            else
            {
                plotVisual.enabled = true;
                plotVisual.color = isHighlighted
                    ? selectedColor
                    : isHovered
                        ? new Color(1f, 0.86f, 0.58f, 0.72f)
                        : normalColor;
            }
        }
    }
}
