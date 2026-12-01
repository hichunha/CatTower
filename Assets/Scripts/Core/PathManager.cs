using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Holds ground and flying waypoint lanes placed over the SVG map.
    /// Also helps KnightDog towers find the nearest road point to deploy defenders.
    /// </summary>
    public class PathManager : MonoBehaviour
    {
        [System.Serializable]
        public class Lane
        {
            public string laneName = "Lane 1";
            public bool isFlyingLane;
            public Transform waypointsRoot;
            public Color gizmoColor = Color.yellow;

            private readonly List<Vector3> cachedPoints = new List<Vector3>();

            public IReadOnlyList<Vector3> GetPoints()
            {
                if (cachedPoints.Count == 0 && waypointsRoot != null)
                {
                    RefreshCache();
                }
                return cachedPoints;
            }

            public void RefreshCache()
            {
                cachedPoints.Clear();
                if (waypointsRoot == null) return;
                for (int i = 0; i < waypointsRoot.childCount; i++)
                {
                    cachedPoints.Add(waypointsRoot.GetChild(i).position);
                }
            }

            public float GetTotalLength()
            {
                var pts = GetPoints();
                float len = 0f;
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    len += Vector3.Distance(pts[i], pts[i + 1]);
                }
                return len;
            }
        }

        public static PathManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        [SerializeField] private List<Lane> lanes = new List<Lane>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            foreach (var lane in lanes)
            {
                lane.RefreshCache();
            }
        }

        public void SetLanes(List<Lane> newLanes)
        {
            lanes = newLanes;
        }

        public void RefreshLaneCaches()
        {
            foreach (var lane in lanes)
                lane?.RefreshCache();
        }

        public void ApplyCampaignPathVariation(int levelNumber, Vector2 minBounds, Vector2 maxBounds)
        {
            for (int laneIndex = 0; laneIndex < lanes.Count; laneIndex++)
            {
                Lane lane = lanes[laneIndex];
                Transform root = lane != null ? lane.waypointsRoot : null;
                if (root == null || root.childCount < 3) continue;

                // Keep the painted entrance and castle endpoints fixed, while reshaping
                // the bends between them so each stage has a recognizably different route.
                for (int i = 1; i < root.childCount - 1; i++)
                {
                    Transform point = root.GetChild(i);
                    Vector3 tangent = root.GetChild(i + 1).position - root.GetChild(i - 1).position;
                    tangent.z = 0f;
                    if (tangent.sqrMagnitude < 0.0001f) continue;
                    tangent.Normalize();
                    Vector3 normal = new Vector3(-tangent.y, tangent.x, 0f);
                    float phase = levelNumber * 1.37f + laneIndex * 2.11f + i * 1.83f;
                    float bend = Mathf.Sin(phase) * 0.72f + Mathf.Cos(phase * 0.67f) * 0.24f;

                    Vector3 varied = point.position + normal * bend;
                    varied.x = Mathf.Clamp(varied.x, minBounds.x + 0.45f, maxBounds.x - 0.45f);
                    varied.y = Mathf.Clamp(varied.y, minBounds.y + 0.45f, maxBounds.y - 0.45f);
                    point.position = varied;
                }
            }

            RefreshLaneCaches();
        }

        public Lane GetLane(int index, bool preferFlying = false)
        {
            if (lanes.Count == 0) return null;

            if (index >= 0 && index < lanes.Count && lanes[index].isFlyingLane == preferFlying)
            {
                return lanes[index];
            }

            foreach (var lane in lanes)
            {
                if (lane.isFlyingLane == preferFlying)
                    return lane;
            }

            return lanes[Mathf.Clamp(index, 0, lanes.Count - 1)];
        }

        public bool TryGetNearestSpawnPoint(Vector3 position, out Vector3 spawnPoint)
        {
            spawnPoint = position;
            float nearestDistance = float.MaxValue;
            bool found = false;

            foreach (Lane lane in lanes)
            {
                if (lane == null) continue;
                IReadOnlyList<Vector3> points = lane.GetPoints();
                if (points == null || points.Count == 0) continue;

                float distance = (points[0] - position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                spawnPoint = points[0];
                found = true;
            }

            return found;
        }

        /// <summary>Returns the ground lane whose entrance is nearest to a lane-specific wave skull.</summary>
        public int GetClosestGroundLaneIndex(Vector3 position)
        {
            int bestIndex = -1;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < lanes.Count; i++)
            {
                Lane lane = lanes[i];
                if (lane == null || lane.isFlyingLane) continue;

                IReadOnlyList<Vector3> points = lane.GetPoints();
                if (points == null || points.Count == 0) continue;

                float distance = (points[0] - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public int GetGroundLaneIndexByName(string laneObjectName)
        {
            if (string.IsNullOrEmpty(laneObjectName)) return -1;
            for (int i = 0; i < lanes.Count; i++)
            {
                Lane lane = lanes[i];
                if (lane != null && !lane.isFlyingLane && lane.waypointsRoot != null &&
                    string.Equals(lane.waypointsRoot.name, laneObjectName, System.StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public int GetGroundLaneCount()
        {
            int count = 0;
            foreach (Lane lane in lanes)
                if (lane != null && !lane.isFlyingLane && lane.GetPoints().Count > 0)
                    count++;
            return count;
        }

        /// <summary>Gets a ground lane, rotating from the lane selected by the player.</summary>
        public Lane GetGroundLaneFrom(int preferredLaneIndex, int offset = 0)
        {
            var groundLanes = new List<Lane>();
            foreach (Lane lane in lanes)
                if (lane != null && !lane.isFlyingLane && lane.GetPoints().Count > 0)
                    groundLanes.Add(lane);

            if (groundLanes.Count == 0) return null;

            Lane preferredLane = preferredLaneIndex >= 0 && preferredLaneIndex < lanes.Count
                ? lanes[preferredLaneIndex]
                : null;
            int start = groundLanes.IndexOf(preferredLane);
            if (start < 0) start = 0;
            return groundLanes[(start + Mathf.Max(0, offset)) % groundLanes.Count];
        }

        /// <summary>
        /// Finds the closest point on any ground lane to a tower position (for KnightDog rally points).
        /// </summary>
        public Vector3 GetNearestGroundPoint(Vector3 fromPos, float maxSearchRadius)
        {
            Vector3 bestPoint = fromPos + Vector3.down * 0.8f;
            float bestDist = float.MaxValue;

            foreach (var lane in lanes)
            {
                if (lane.isFlyingLane) continue;
                var pts = lane.GetPoints();
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    Vector3 proj = ProjectPointOnSegment(pts[i], pts[i + 1], fromPos);
                    float d = Vector2.Distance(fromPos, proj);
                    if (d < bestDist && d <= maxSearchRadius)
                    {
                        bestDist = d;
                        bestPoint = proj;
                    }
                }
            }

            return bestPoint;
        }

        private static Vector3 ProjectPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return a + (Vector3)(ab * t);
        }

        private void OnDrawGizmos()
        {
            if (lanes == null) return;

            foreach (var lane in lanes)
            {
                if (lane.waypointsRoot == null) continue;
                Gizmos.color = lane.gizmoColor;

                int count = lane.waypointsRoot.childCount;
                for (int i = 0; i < count; i++)
                {
                    Vector3 pos = lane.waypointsRoot.GetChild(i).position;
                    Gizmos.DrawSphere(pos, 0.2f);
                    if (i < count - 1)
                    {
                        Vector3 next = lane.waypointsRoot.GetChild(i + 1).position;
                        Gizmos.DrawLine(pos, next);
                    }
                }
            }
        }
    }
}
