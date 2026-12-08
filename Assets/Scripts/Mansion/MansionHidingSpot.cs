using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Marks a hiding or suspicious corner/closet/under-table spot that the Doctor can inspect
    /// during Search / CheckHiding states without cheating about the player's actual location.
    /// </summary>
    public class MansionHidingSpot : MonoBehaviour
    {
        [Header("Hiding Spot Config")]
        public string SpotLabel = "Hiding Spot";
        [Tooltip("Optional explicit point on the NavMesh where the Doctor stands to check this spot.")]
        public Transform InspectStandPoint;
        [Tooltip("Optional target transform the Doctor looks at while checking.")]
        public Transform LookTarget;
        [Range(1f, 6f)] public float CheckDuration = 2.4f;
        [Tooltip("If the player is within this radius of the hiding spot while the Doctor checks it, the player is discovered.")]
        [Range(0.8f, 3.5f)] public float RevealRadius = 1.75f;
        [Tooltip("Optional manual flag if an interactive locker/closet script sets player-hiding state.")]
        public bool IsPlayerMarkedHiding;

        public Vector3 GetStandPosition()
        {
            if (InspectStandPoint != null) return InspectStandPoint.position;
            return transform.position + transform.forward * 1.15f;
        }

        public Vector3 GetLookPosition()
        {
            if (LookTarget != null) return LookTarget.position;
            return transform.position + Vector3.up * 0.9f;
        }

        public bool IsTargetInsideSpot(Transform target)
        {
            if (IsPlayerMarkedHiding) return true;
            if (target == null) return false;

            Vector3 diff = target.position - transform.position;
            float verticalDist = Mathf.Abs(diff.y);
            diff.y = 0f;
            return verticalDist <= 1.8f && diff.magnitude <= RevealRadius;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.12f, 0.85f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.75f, new Vector3(0.8f, 1.5f, 0.8f));
            Vector3 standPos = GetStandPosition();
            Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.9f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.4f, standPos + Vector3.up * 0.4f);
            Gizmos.DrawWireSphere(standPos + Vector3.up * 0.15f, 0.22f);
        }
    }
}
