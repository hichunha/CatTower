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
        [SerializeField] private Sprite defaultBuildPadSprite;
        [SerializeField, Tooltip("Offset riêng của tháp so với tâm bệ. Chỉnh khi bệ nằm lệch khỏi vị trí đặt tháp trong hình nền.")]
        private Vector2 towerBuildOffset;
        [SerializeField, Tooltip("Drag the Tower Base handle in Scene view to align the sprite with the stone pad.")]
        private Vector2 towerVisualOffset;
        [SerializeField, Range(0.4f, 1.5f), Tooltip("Per spot scale for the tower artwork.")]
        private float towerArtScale = 1f;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.95f, 0.45f, 0.28f);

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
            if (defaultBuildPadSprite != null) SetBuildPadVisual(defaultBuildPadSprite);
            // Không ẩn pad mặc định; RefreshHighlight sẽ luôn hiện bệ khi chưa có tháp.
            SetHighlighted(false);
        }

        public void AssignTower(Tower tower)
        {
            CurrentTower = tower;
            isHighlighted = false;
            isHovered = false;
            if (plotVisual != null) plotVisual.enabled = false;
        }

        public void ClearTower()
        {
            CurrentTower = null;
            isHighlighted = false;
            isHovered = false;
            if (plotVisual != null && defaultBuildPadSprite != null)
                plotVisual.sprite = defaultBuildPadSprite;
            RefreshHighlight();
        }

        public void SetBuildPadVisual(Sprite sprite)
        {
            if (sprite == null) return;
            if (plotVisual == null) plotVisual = GetComponent<SpriteRenderer>();
            if (plotVisual == null) return;

            // Keep the pad on the spot's main renderer. A child renderer could inherit a
            // different draw order from map sorting groups and disappear behind the map.
            plotVisual.sprite = sprite;
            plotVisual.color = Color.white;
            plotVisual.enabled = true;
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
                return;
            }

            if (plotVisual == null) return;

            // Không có buildPadVisual: luôn hiện bệ (pad) mặc định khi chưa xây.
            plotVisual.enabled = true;
            Color baseColor = normalColor.a > 0.01f ? normalColor : Color.white;
            plotVisual.color = isHighlighted
                ? selectedColor
                : isHovered
                    ? new Color(1f, 0.86f, 0.58f, 0.72f)
                    : baseColor;
        }
    }
}
