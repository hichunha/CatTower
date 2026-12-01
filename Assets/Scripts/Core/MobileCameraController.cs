using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace CatDogTD
{
    /// <summary>
    /// Mobile-friendly 2D orthographic camera controller (1-finger pan + 2-finger pinch zoom).
    /// Also supports mouse drag & scroll wheel in Unity Editor for quick testing.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MobileCameraController : MonoBehaviour
    {
        private static readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();
        [Header("Zoom Limits")]
        [SerializeField] private float minOrthoSize = 3.5f;
        [SerializeField] private float maxOrthoSize = 8.5f;
        [SerializeField] private float pinchZoomSpeed = 0.01f;
        [SerializeField] private float mouseScrollSpeed = 1.5f;

        [Header("Map World Bounds")]
        [SerializeField] private Vector2 minBounds = new Vector2(-10f, -6f);
        [SerializeField] private Vector2 maxBounds = new Vector2(10f, 6f);
        [SerializeField] private float dragThresholdPixels = 12f;

        private Camera cam;
        private Vector3 dragOriginWorld;
        private Vector2 pointerDownScreen;
        private bool isDragging;
        private bool pointerStartedOverUI;

        public bool WasDraggingThisFrame { get; private set; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        private void Start()
        {
            ClampZoomAndPosition();
        }

        private float GetEffectiveMaxOrtho()
        {
            float mapH = Mathf.Max(1f, maxBounds.y - minBounds.y);
            float mapW = Mathf.Max(1f, maxBounds.x - minBounds.x);
            float maxByHeight = mapH * 0.5f;
            float maxByWidth = (mapW * 0.5f) / Mathf.Max(0.1f, cam.aspect);
            return Mathf.Min(maxOrthoSize, maxByHeight, maxByWidth);
        }

        private void ClampZoomAndPosition()
        {
            float effectiveMax = GetEffectiveMaxOrtho();
            float effectiveMin = Mathf.Min(minOrthoSize, effectiveMax);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, effectiveMin, effectiveMax);
            ClampCameraPosition();
        }

        private void Update()
        {
            WasDraggingThisFrame = false;

            if (Input.touchCount == 2)
            {
                HandlePinchZoom();
                isDragging = false;
                return;
            }

            if (Input.touchCount == 1)
            {
                HandleTouchPan(Input.GetTouch(0));
                return;
            }

            HandleMouseEditorControls();
        }

        private void HandlePinchZoom()
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            if (IsScreenPositionOverUI(t0.position) || IsScreenPositionOverUI(t1.position))
                return;

            Vector2 prev0 = t0.position - t0.deltaPosition;
            Vector2 prev1 = t1.position - t1.deltaPosition;

            float prevMag = (prev0 - prev1).magnitude;
            float currMag = (t0.position - t1.position).magnitude;
            float delta = prevMag - currMag;

            cam.orthographicSize += delta * pinchZoomSpeed;
            ClampZoomAndPosition();
        }

        private void HandleTouchPan(Touch touch)
        {
            if (touch.phase == TouchPhase.Began)
            {
                pointerStartedOverUI = IsScreenPositionOverUI(touch.position);
                pointerDownScreen = touch.position;
                dragOriginWorld = cam.ScreenToWorldPoint(touch.position);
                isDragging = false;
            }
            else if (touch.phase == TouchPhase.Moved && !pointerStartedOverUI)
            {
                if (!isDragging && Vector2.Distance(touch.position, pointerDownScreen) > dragThresholdPixels)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    Vector3 currentWorld = cam.ScreenToWorldPoint(touch.position);
                    Vector3 diff = dragOriginWorld - currentWorld;
                    transform.position += new Vector3(diff.x, diff.y, 0f);
                    ClampCameraPosition();
                    WasDraggingThisFrame = true;
                }
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                if (isDragging) WasDraggingThisFrame = true;
                isDragging = false;
            }
        }

        private void HandleMouseEditorControls()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f && !IsScreenPositionOverUI(Input.mousePosition))
            {
                cam.orthographicSize -= scroll * mouseScrollSpeed;
                ClampZoomAndPosition();
            }

            if (Input.GetMouseButtonDown(0))
            {
                pointerStartedOverUI = IsScreenPositionOverUI(Input.mousePosition);
                pointerDownScreen = Input.mousePosition;
                dragOriginWorld = cam.ScreenToWorldPoint(Input.mousePosition);
                isDragging = false;
            }
            else if (Input.GetMouseButton(0) && !pointerStartedOverUI)
            {
                if (!isDragging && Vector2.Distance(Input.mousePosition, pointerDownScreen) > dragThresholdPixels)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    Vector3 currentWorld = cam.ScreenToWorldPoint(Input.mousePosition);
                    Vector3 diff = dragOriginWorld - currentWorld;
                    transform.position += new Vector3(diff.x, diff.y, 0f);
                    ClampCameraPosition();
                    WasDraggingThisFrame = true;
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (isDragging) WasDraggingThisFrame = true;
                isDragging = false;
            }
        }

        private void ClampCameraPosition()
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float minX = minBounds.x + halfWidth;
            float maxX = maxBounds.x - halfWidth;
            float minY = minBounds.y + halfHeight;
            float maxY = maxBounds.y - halfHeight;

            Vector3 pos = transform.position;
            pos.x = (minX > maxX) ? (minBounds.x + maxBounds.x) * 0.5f : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = (minY > maxY) ? (minBounds.y + maxBounds.y) * 0.5f : Mathf.Clamp(pos.y, minY, maxY);
            transform.position = pos;
        }

        public static bool IsPointerOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        public static bool IsScreenPositionOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            var pointer = new PointerEventData(eventSystem) { position = screenPosition };
            uiRaycastResults.Clear();
            eventSystem.RaycastAll(pointer, uiRaycastResults);
            for (int i = 0; i < uiRaycastResults.Count; i++)
            {
                if (uiRaycastResults[i].gameObject.GetComponentInParent<Canvas>() != null)
                    return true;
            }
            return false;
        }
    }
}
