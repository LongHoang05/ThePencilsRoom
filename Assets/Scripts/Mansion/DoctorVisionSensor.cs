using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// System 2: Vision Detection.
    /// - 100-degree FOV (default, adjustable in Inspector)
    /// - 12m view distance (default, adjustable in Inspector)
    /// - Vector3.Angle FOV check + Physics.Raycast obstruction check (cannot see through walls)
    /// - Detection Timer buildup & decay so detection is not instant and loses target behind cover
    /// - Debug Vision Cone drawn with Gizmos
    /// </summary>
    public class DoctorVisionSensor : MonoBehaviour
    {
        [Header("Target")]
        public Transform TargetPlayer;
        public string PlayerFallbackName = "MansionTestPlayer";

        [Header("Vision Cone Settings")]
        public Transform EyeOrigin;
        [Range(2f, 35f)] public float ViewDistance = 12f;
        [Range(20f, 180f)] public float FieldOfViewAngle = 100f;
        [Tooltip("Height offset used if EyeOrigin is null.")]
        public float FallbackEyeHeight = 1.62f;
        [Tooltip("Layers that block vision (walls, closed doors, props). Triggers are ignored.")]
        public LayerMask ObstructionMask = ~0;

        [Header("Detection Timer Settings")]
        [Tooltip("Seconds to reach 100% detection at mid-range before transitioning to Chase.")]
        [Min(0.1f)] public float DetectionTimeToChase = 1.15f;
        [Tooltip("Within this close distance, detection fills faster (up to 2.5x).")]
        [Min(0.5f)] public float CloseRangeDistance = 3.2f;
        [Tooltip("Rate per second at which detection decays when the player is out of sight.")]
        [Min(0.05f)] public float DetectionDecayRate = 0.55f;
        [Tooltip("Threshold (0..1) where the Doctor becomes Suspicious.")]
        [Range(0.05f, 0.95f)] public float SuspiciousThreshold = 0.28f;

        [Header("Debug Gizmos")]
        public bool DrawVisionGizmos = true;
        [Range(6, 48)] public int GizmoArcSegments = 20;

        public bool CanSeePlayer { get; private set; }
        public float DetectionProgress { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }
        public bool HasEverSeenPlayer { get; private set; }
        public float LastSeenTimestamp { get; private set; } = -999f;
        public float DistanceToPlayer { get; private set; } = float.MaxValue;

        public bool IsSuspiciousLevel => DetectionProgress >= SuspiciousThreshold;
        public bool IsFullyDetected => DetectionProgress >= 1f;

        private Vector3 _lastVisibleSamplePoint;

        public Vector3 GetEyePosition()
        {
            if (EyeOrigin != null) return EyeOrigin.position;
            return transform.position + Vector3.up * FallbackEyeHeight;
        }

        public Vector3 GetEyeForward()
        {
            // Use Doctor's facing direction blended horizontally with head look direction if EyeOrigin is assigned
            if (EyeOrigin != null)
            {
                Vector3 f = EyeOrigin.forward;
                f.y = Mathf.Clamp(f.y, -0.35f, 0.35f);
                if (f.sqrMagnitude > 0.001f) return f.normalized;
            }
            return transform.forward;
        }

        public void SetTarget(Transform target)
        {
            TargetPlayer = target;
        }

        public void ResetDetection()
        {
            DetectionProgress = 0f;
            CanSeePlayer = false;
        }

        public void ForceFullDetection(Vector3 spottedPosition)
        {
            DetectionProgress = 1f;
            CanSeePlayer = true;
            LastSeenPosition = spottedPosition;
            HasEverSeenPlayer = true;
            LastSeenTimestamp = Time.time;
        }

        public void TickVision(float deltaTime, bool isChasing)
        {
            EnsureTarget();
            CanSeePlayer = false;
            DistanceToPlayer = float.MaxValue;

            if (TargetPlayer != null)
            {
                CanSeePlayer = EvaluateLineOfSight(TargetPlayer, out Vector3 visiblePoint, out float dist);
                DistanceToPlayer = dist;
                if (CanSeePlayer)
                {
                    _lastVisibleSamplePoint = visiblePoint;
                    LastSeenPosition = TargetPlayer.position;
                    HasEverSeenPlayer = true;
                    LastSeenTimestamp = Time.time;
                }
            }

            if (CanSeePlayer)
            {
                // Faster detection at close range, slower at the edge of the 12m cone
                float distanceFactor = Mathf.Lerp(2.4f, 0.72f, Mathf.Clamp01((DistanceToPlayer - CloseRangeDistance) / Mathf.Max(0.5f, ViewDistance - CloseRangeDistance)));
                if (isChasing) distanceFactor = Mathf.Max(distanceFactor, 2.5f);
                float fillRate = (1f / Mathf.Max(0.1f, DetectionTimeToChase)) * distanceFactor;
                DetectionProgress = Mathf.Clamp01(DetectionProgress + fillRate * deltaTime);
            }
            else
            {
                DetectionProgress = Mathf.Clamp01(DetectionProgress - DetectionDecayRate * deltaTime);
            }
        }

        /// <summary>
        /// Direct line-of-sight check usable for capture verification (prevents catching through walls).
        /// </summary>
        public bool HasClearLineOfSightTo(Transform target, float maxDist)
        {
            if (target == null) return false;
            Vector3 eye = GetEyePosition();
            Vector3[] samplePoints = GetTargetSamplePoints(target);
            for (int i = 0; i < samplePoints.Length; i++)
            {
                Vector3 toSample = samplePoints[i] - eye;
                float dist = toSample.magnitude;
                if (dist > maxDist || dist < 0.01f) continue;

                if (!IsBlockedByObstacle(eye, toSample / dist, dist, target))
                    return true;
            }
            return false;
        }

        private bool EvaluateLineOfSight(Transform target, out Vector3 visiblePoint, out float distance)
        {
            visiblePoint = target.position;

            // Respect interactive hiding closets/wardrobes: Doctor cannot visually spot a hidden player
            // and must physically inspect the MansionHidingSpot during CheckHiding!
            var tp = target.GetComponent<MansionTestPlayer>();
            if (tp != null && tp.IsHidden)
            {
                distance = Vector3.Distance(GetEyePosition(), target.position);
                return false;
            }

            Vector3 eyePos = GetEyePosition();
            Vector3 eyeFwd = GetEyeForward();

            Vector3 targetBase = target.position;
            distance = Vector3.Distance(eyePos, targetBase + Vector3.up * 0.4f);
            if (distance > ViewDistance)
                return false;

            // Check horizontal/3D angle using Vector3.Angle against half of the 100-degree FOV
            Vector3 dirToPlayer = (targetBase + Vector3.up * 0.35f) - eyePos;
            Vector3 flatFwd = new Vector3(eyeFwd.x, 0f, eyeFwd.z).normalized;
            Vector3 flatDir = new Vector3(dirToPlayer.x, 0f, dirToPlayer.z).normalized;

            float halfFov = FieldOfViewAngle * 0.5f;
            float angleHorizontal = flatFwd.sqrMagnitude > 0.001f && flatDir.sqrMagnitude > 0.001f
                ? Vector3.Angle(flatFwd, flatDir)
                : 0f;
            if (angleHorizontal > halfFov)
                return false;

            // Also reject extreme vertical differences (e.g., player directly on another floor above/below)
            float verticalAngle = Vector3.Angle(eyeFwd, dirToPlayer.normalized);
            if (verticalAngle > Mathf.Max(halfFov + 18f, 65f))
                return false;

            // Multi-point Physics.Raycast check so partial cover / walls block sight accurately
            Vector3[] samples = GetTargetSamplePoints(target);
            for (int i = 0; i < samples.Length; i++)
            {
                Vector3 delta = samples[i] - eyePos;
                float sampleDist = delta.magnitude;
                if (sampleDist > ViewDistance || sampleDist < 0.02f) continue;

                if (!IsBlockedByObstacle(eyePos, delta / sampleDist, sampleDist, target))
                {
                    visiblePoint = samples[i];
                    distance = sampleDist;
                    return true;
                }
            }

            return false;
        }

        private bool IsBlockedByObstacle(Vector3 origin, Vector3 dir, float dist, Transform targetRoot)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, ObstructionMask, QueryTriggerInteraction.Ignore);
            float nearestObstruction = float.MaxValue;
            float targetHitDist = dist;

            for (int i = 0; i < hits.Length; i++)
            {
                Transform h = hits[i].transform;
                if (h == null) continue;
                // Ignore self colliders
                if (h.IsChildOf(transform)) continue;

                if (h == targetRoot || h.IsChildOf(targetRoot))
                {
                    if (hits[i].distance < targetHitDist)
                        targetHitDist = hits[i].distance;
                }
                else
                {
                    if (hits[i].distance < nearestObstruction)
                        nearestObstruction = hits[i].distance;
                }
            }

            return nearestObstruction < targetHitDist - 0.05f;
        }

        private static Vector3[] GetTargetSamplePoints(Transform target)
        {
            var cc = target.GetComponent<CharacterController>();
            if (cc != null)
            {
                Vector3 center = target.TransformPoint(cc.center);
                float halfH = cc.height * 0.5f;
                return new[]
                {
                    center + Vector3.up * (halfH * 0.72f), // head
                    center + Vector3.up * (halfH * 0.15f), // chest
                    center - Vector3.up * (halfH * 0.35f)  // waist/legs
                };
            }

            return new[]
            {
                target.position + Vector3.up * 0.65f,
                target.position + Vector3.up * 0.15f,
                target.position - Vector3.up * 0.30f
            };
        }

        private void EnsureTarget()
        {
            if (TargetPlayer != null) return;
            var tp = FindAnyObjectByType<MansionTestPlayer>();
            if (tp != null)
            {
                TargetPlayer = tp.transform;
                return;
            }
            if (!string.IsNullOrEmpty(PlayerFallbackName))
            {
                var go = GameObject.Find(PlayerFallbackName);
                if (go != null) TargetPlayer = go.transform;
            }
        }

        private void OnDrawGizmos()
        {
            if (!DrawVisionGizmos) return;
            DrawVisionConeGizmo(0.32f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!DrawVisionGizmos) return;
            DrawVisionConeGizmo(0.85f);
        }

        private void DrawVisionConeGizmo(float alpha)
        {
            Vector3 eye = GetEyePosition();
            Vector3 fwd = GetEyeForward();
            Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = transform.forward;
            flatFwd.Normalize();

            float halfAngle = FieldOfViewAngle * 0.5f;
            Color coneColor = CanSeePlayer
                ? new Color(1f, 0.18f, 0.18f, alpha)
                : (IsSuspiciousLevel ? new Color(1f, 0.78f, 0.12f, alpha) : new Color(0.22f, 0.95f, 0.45f, alpha));

            Gizmos.color = coneColor;

            Vector3 leftDir = Quaternion.Euler(0f, -halfAngle, 0f) * flatFwd;
            Vector3 rightDir = Quaternion.Euler(0f, halfAngle, 0f) * flatFwd;
            Gizmos.DrawLine(eye, eye + leftDir * ViewDistance);
            Gizmos.DrawLine(eye, eye + rightDir * ViewDistance);

            Vector3 prevPoint = eye + leftDir * ViewDistance;
            int steps = Mathf.Max(6, GizmoArcSegments);
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = Mathf.Lerp(-halfAngle, halfAngle, t);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * flatFwd;
                Vector3 nextPoint = eye + dir * ViewDistance;
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }

            // Inner close-range arc
            Gizmos.color = new Color(coneColor.r, coneColor.g, coneColor.b, alpha * 0.5f);
            Vector3 prevInner = eye + leftDir * CloseRangeDistance;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = Mathf.Lerp(-halfAngle, halfAngle, t);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * flatFwd;
                Vector3 nextInner = eye + dir * CloseRangeDistance;
                Gizmos.DrawLine(prevInner, nextInner);
                prevInner = nextInner;
            }

            // Active line of sight ray
            if (Application.isPlaying && CanSeePlayer)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(eye, _lastVisibleSamplePoint);
                Gizmos.DrawSphere(_lastVisibleSamplePoint, 0.14f);
            }
        }
    }
}
