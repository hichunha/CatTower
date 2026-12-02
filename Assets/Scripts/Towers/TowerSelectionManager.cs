using UnityEngine;
using System.Collections.Generic;

namespace CatDogTD
{
    /// <summary>
    /// Handles mobile taps & mouse clicks on TowerSpots and Towers,
    /// ignoring clicks over UI or camera drags.
    /// </summary>
    public class TowerSelectionManager : MonoBehaviour
    {
        public static TowerSelectionManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        [Header("Setup")]
        [SerializeField] private Tower towerPrefab;
        [SerializeField] private LayerMask clickableLayers = ~0;
        [SerializeField] private MobileCameraController cameraController;
        [SerializeField] private TowerUI towerUI;

        private Camera mainCam;
        private TowerSpot selectedSpot;
        private Tower selectedTower;
        private TowerSpot hoveredSpot;
        private readonly List<Collider2D> pointerHits = new List<Collider2D>(8);
        private ContactFilter2D pointerFilter;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            mainCam = Camera.main;
            pointerFilter = new ContactFilter2D();
            pointerFilter.SetLayerMask(clickableLayers);
            pointerFilter.useTriggers = true;
            if (cameraController == null && mainCam != null)
            {
                cameraController = mainCam.GetComponent<MobileCameraController>();
            }
        }

        private void Update()
        {
            if (cameraController != null && cameraController.WasDraggingThisFrame)
            {
                SetHoveredSpot(null);
                return;
            }

            // Mobile tap
            if (Input.touchCount == 1)
            {
                SetHoveredSpot(null);
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Ended && !MobileCameraController.IsScreenPositionOverUI(t.position))
                {
                    ProcessTap(t.position);
                }
                return;
            }

            if (Input.touchCount > 1)
            {
                SetHoveredSpot(null);
                return;
            }

            UpdateHoveredSpot(Input.mousePosition);

            // Mouse click in Unity Editor
            if (Input.GetMouseButtonUp(0) && !MobileCameraController.IsScreenPositionOverUI(Input.mousePosition))
            {
                ProcessTap(Input.mousePosition);
            }
        }

        private void UpdateHoveredSpot(Vector2 screenPosition)
        {
            if (MobileCameraController.IsScreenPositionOverUI(screenPosition))
            {
                SetHoveredSpot(null);
                return;
            }

            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null)
            {
                SetHoveredSpot(null);
                return;
            }

            Vector2 worldPosition = mainCam.ScreenToWorldPoint(screenPosition);
            CollectPointerHits(worldPosition);
            SetHoveredSpot(FindNearestSpot(worldPosition, requireUnoccupied: true));
        }

        private void SetHoveredSpot(TowerSpot spot)
        {
            if (hoveredSpot == spot) return;
            if (hoveredSpot != null) hoveredSpot.SetHovered(false);
            hoveredSpot = spot;
            if (hoveredSpot != null) hoveredSpot.SetHovered(true);
        }

        private void ProcessTap(Vector2 screenPos)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            Vector2 worldPos = mainCam.ScreenToWorldPoint(screenPos);

            // Nếu đang chọn kỹ năng trợ giúp (Thiên Thạch / Tướng Thủ Vệ) -> kích hoạt tại vị trí chạm
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.TryExecutePendingAt(worldPos))
            {
                return;
            }

            CollectPointerHits(worldPos);

            // World-space wave buttons take priority over units and build spots.
            for (int i = 0; i < pointerHits.Count; i++)
            {
                WaveSkullButton skull = pointerHits[i] != null
                    ? pointerHits[i].GetComponentInParent<WaveSkullButton>()
                    : null;
                if (skull != null)
                {
                    skull.OnTapped();
                    return;
                }
            }

            Tower tower = FindNearestTower(worldPos);
            if (tower != null)
            {
                SelectTower(tower);
                return;
            }

            TowerSpot spot = FindNearestSpot(worldPos, requireUnoccupied: false);
            if (spot != null)
            {
                if (spot.IsOccupied && spot.CurrentTower != null)
                    SelectTower(spot.CurrentTower);
                else if (!spot.IsOccupied)
                    SelectSpot(spot);
                return;
            }

            // Nếu đang chọn tháp Hiệp Sĩ và chạm vào bất kỳ đâu trong vòng tròn (đường đi, bãi cỏ, hoặc lên quái) -> dời Chó Cận Chiến tới đó
            if (selectedTower != null && selectedTower.IsBarracksTower && selectedTower.IsPointInRange(worldPos))
            {
                selectedTower.SetRallyPoint(worldPos);
                return;
            }

            DeselectAll();
        }

        private void CollectPointerHits(Vector2 worldPosition)
        {
            pointerHits.Clear();
            Physics2D.OverlapPoint(worldPosition, pointerFilter, pointerHits);
        }

        private Tower FindNearestTower(Vector2 worldPosition)
        {
            Tower nearest = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < pointerHits.Count; i++)
            {
                if (pointerHits[i] == null) continue;
                Tower candidate = pointerHits[i].GetComponentInParent<Tower>();
                if (candidate == null) continue;

                float distance = ((Vector2)candidate.transform.position - worldPosition).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            return nearest;
        }

        private TowerSpot FindNearestSpot(Vector2 worldPosition, bool requireUnoccupied)
        {
            TowerSpot nearest = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < pointerHits.Count; i++)
            {
                if (pointerHits[i] == null) continue;
                TowerSpot candidate = pointerHits[i].GetComponentInParent<TowerSpot>();
                if (candidate == null || (requireUnoccupied && candidate.IsOccupied)) continue;

                float distance = ((Vector2)candidate.CircleCenter - worldPosition).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            return nearest;
        }

        private void SelectSpot(TowerSpot spot)
        {
            DeselectAll();
            selectedSpot = spot;
            selectedSpot.SetHighlighted(true);
            if (towerUI != null) towerUI.ShowBuildMenu(spot);
        }

        private void SelectTower(Tower tower)
        {
            DeselectAll();
            selectedTower = tower;
            selectedTower.ShowRange(true);
            if (towerUI != null) towerUI.ShowUpgradeMenu(tower);
        }

        public void DeselectAll()
        {
            if (selectedSpot != null)
            {
                selectedSpot.SetHighlighted(false);
                selectedSpot = null;
            }
            if (selectedTower != null)
            {
                selectedTower.ShowRange(false);
                selectedTower = null;
            }
            if (towerUI != null) towerUI.HideAll();
        }

        public bool BuildTowerOnSelectedSpot(TowerData data)
        {
            if (selectedSpot == null || selectedSpot.IsOccupied || data == null || towerPrefab == null)
                return false;

            if (GameManager.Instance == null || !GameManager.Instance.SpendGold(data.level1.cost))
                return false;

            Tower newTower = Instantiate(towerPrefab, selectedSpot.TowerBuildPosition, Quaternion.identity);
            newTower.Initialize(data, selectedSpot);
            selectedSpot.AssignTower(newTower);

            DeselectAll();
            return true;
        }
    }
}
