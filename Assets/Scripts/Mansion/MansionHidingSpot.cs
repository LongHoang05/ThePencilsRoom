using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Hiding closet / wardrobe / under-desk spot for Stealth against the Professor.
    /// Player presses [E] to hide inside and [E] again to step out.
    /// </summary>
    public class MansionHidingSpot : MonoBehaviour, IMansionInteractable
    {
        public string SpotLabel = "Tủ ẩn nấp";
        public Transform HidePoint;
        public Transform ExitPoint;

        public bool IsOccupied { get; private set; }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (player != null && player.CurrentHidingSpot == this)
                return $"[E] Ra khỏi {SpotLabel}";
            return $"[E] Ẩn nấp trong {SpotLabel}";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (player == null) return;
            if (player.CurrentHidingSpot == this)
            {
                player.ExitHiding();
                IsOccupied = false;
            }
            else if (!player.IsHidden)
            {
                IsOccupied = true;
                player.EnterHiding(this);
            }
        }

        public Vector3 GetHidePosition()
        {
            return HidePoint != null ? HidePoint.position : transform.position;
        }

        public Quaternion GetHideRotation()
        {
            return HidePoint != null ? HidePoint.rotation : transform.rotation;
        }

        public Vector3 GetExitPosition()
        {
            return ExitPoint != null ? ExitPoint.position : transform.position + transform.forward * 1.1f;
        }
    }
}
