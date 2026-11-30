using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Climbable and portable CleanWire aluminum/yellow extension ladder.
    /// Players can climb ladders near utility poles to reach high wire nests, or pick up &amp; reposition them with [E].
    /// </summary>
    public class LadderClimbable : MonoBehaviour
    {
        [Header("Ladder Dimensions")]
        public float Height = 3.6f;
        public float Width = 0.64f;
        public float LeanAngleDeg = 12f;

        private Collider[] _colliders;
        private Renderer[] _renderers;
        private BoxCollider _climbZone;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            EnsureClimbZone();
        }

        private void EnsureClimbZone()
        {
            var zoneTransform = transform.Find("ClimbZone");
            if (zoneTransform != null)
            {
                _climbZone = zoneTransform.GetComponent<BoxCollider>();
                return;
            }

            var go = new GameObject("ClimbZone");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, Height * 0.5f, -0.35f);
            _climbZone = go.AddComponent<BoxCollider>();
            _climbZone.isTrigger = true;
            _climbZone.size = new Vector3(Width + 0.7f, Height + 0.6f, 1.3f);
        }

        public Vector3 GetBottomWorldPos()
        {
            return transform.TransformPoint(new Vector3(0f, 0.05f, -0.62f));
        }

        public Vector3 GetTopWorldPos()
        {
            return transform.TransformPoint(new Vector3(0f, Height - 0.15f, -0.58f));
        }

        public Vector3 GetClosestClimbPoint(Vector3 playerWorldPos, out float normalizedHeight)
        {
            Vector3 bot = GetBottomWorldPos();
            Vector3 top = GetTopWorldPos();
            Vector3 axis = top - bot;
            float lenSq = axis.sqrMagnitude;
            if (lenSq < 0.001f)
            {
                normalizedHeight = 0f;
                return bot;
            }
            normalizedHeight = Mathf.Clamp01(Vector3.Dot(playerWorldPos - bot, axis) / lenSq);
            return Vector3.Lerp(bot, top, normalizedHeight);
        }

        public bool IsPlayerNearClimbZone(Vector3 playerPos)
        {
            Vector3 closest = GetClosestClimbPoint(playerPos, out _);
            Vector2 horizDiff = new Vector2(playerPos.x - closest.x, playerPos.z - closest.z);
            return horizDiff.magnitude <= 1.25f && playerPos.y >= transform.position.y - 0.5f && playerPos.y <= transform.position.y + Height + 1.2f;
        }

        public void SetCarriedState(bool carried)
        {
            if (_colliders == null) _colliders = GetComponentsInChildren<Collider>(true);
            foreach (var c in _colliders)
            {
                if (c != null) c.enabled = !carried;
            }
        }
    }
}
