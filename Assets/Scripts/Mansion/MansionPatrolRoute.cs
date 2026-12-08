using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Single patrol waypoint with configurable pause duration (2-3s default) and look-around behavior.
    /// </summary>
    public class MansionPatrolPoint : MonoBehaviour
    {
        [Header("Waypoint Behavior")]
        public string PointLabel = "Patrol Point";
        [Range(0f, 10f)] public float WaitTimeMin = 2.0f;
        [Range(0f, 10f)] public float WaitTimeMax = 3.0f;
        public bool LookAround = true;
        [Range(15f, 140f)] public float LookAroundAngle = 65f;

        public float GetRandomWaitDuration()
        {
            float min = Mathf.Min(WaitTimeMin, WaitTimeMax);
            float max = Mathf.Max(WaitTimeMin, WaitTimeMax);
            return Random.Range(min, max);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.25f, 0.78f, 1f, 0.85f);
            Gizmos.DrawSphere(transform.position + Vector3.up * 0.18f, 0.18f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.18f,
                transform.position + Vector3.up * 0.18f + transform.forward * 0.65f);
        }
    }

    /// <summary>
    /// Named patrol route supporting loop or ping-pong traversal across rooms, hallways, and floors.
    /// </summary>
    public class MansionPatrolRoute : MonoBehaviour
    {
        public string RouteName = "Patrol Route";
        [Tooltip("If true, reverses direction at route ends instead of looping back to index 0.")]
        public bool PingPong = false;
        public Color GizmoColor = new Color(0.2f, 0.85f, 1f, 0.9f);
        public List<MansionPatrolPoint> Waypoints = new List<MansionPatrolPoint>();

        public int Count
        {
            get
            {
                EnsureWaypointsPopulated();
                return Waypoints.Count;
            }
        }

        public MansionPatrolPoint GetWaypoint(int index)
        {
            EnsureWaypointsPopulated();
            if (Waypoints.Count == 0) return null;
            int clamped = ((index % Waypoints.Count) + Waypoints.Count) % Waypoints.Count;
            return Waypoints[clamped];
        }

        public int FindNearestWaypointIndex(Vector3 worldPos)
        {
            EnsureWaypointsPopulated();
            int bestIdx = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Waypoints.Count; i++)
            {
                if (Waypoints[i] == null) continue;
                float dSq = (Waypoints[i].transform.position - worldPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public void RefreshChildrenWaypoints()
        {
            Waypoints.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                var pt = transform.GetChild(i).GetComponent<MansionPatrolPoint>();
                if (pt != null) Waypoints.Add(pt);
            }
        }

        private void EnsureWaypointsPopulated()
        {
            if (Waypoints == null) Waypoints = new List<MansionPatrolPoint>();
            if (Waypoints.Count == 0 && transform.childCount > 0)
                RefreshChildrenWaypoints();
        }

        private void OnDrawGizmos()
        {
            EnsureWaypointsPopulated();
            if (Waypoints == null || Waypoints.Count < 2) return;

            Gizmos.color = GizmoColor;
            for (int i = 0; i < Waypoints.Count - 1; i++)
            {
                if (Waypoints[i] == null || Waypoints[i + 1] == null) continue;
                Gizmos.DrawLine(
                    Waypoints[i].transform.position + Vector3.up * 0.2f,
                    Waypoints[i + 1].transform.position + Vector3.up * 0.2f);
            }
            if (!PingPong && Waypoints[0] != null && Waypoints[Waypoints.Count - 1] != null)
            {
                Gizmos.DrawLine(
                    Waypoints[Waypoints.Count - 1].transform.position + Vector3.up * 0.2f,
                    Waypoints[0].transform.position + Vector3.up * 0.2f);
            }
        }
    }
}
