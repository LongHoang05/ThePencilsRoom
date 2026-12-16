using UnityEngine;

namespace ThePencilRoom
{
    public enum FurnacePartType
    {
        Door = 0,
        Latch = 1,
        AshDrawer = 2,
        AshClue = 3,
        Firebox = 4,
        WoodPile = 5
    }

    /// <summary>
    /// Lightweight per-part Raycast trigger placed on the individual Colliders of
    /// Furnace_Door, Furnace_Latch, Furnace_AshDrawer, AshClue, Firebox, and FirewoodPile.
    /// Delegates all interaction &amp; UI prompt queries cleanly to FurnaceController.
    /// </summary>
    public class FurnaceInteractTrigger : MonoBehaviour
    {
        [SerializeField] private FurnaceController furnaceController;
        [SerializeField] private FurnacePartType partType = FurnacePartType.Door;

        public FurnacePartType PartType => partType;
        public FurnaceController Controller
        {
            get
            {
                if (furnaceController == null)
                    furnaceController = GetComponentInParent<FurnaceController>();
                return furnaceController;
            }
        }

        public void Configure(FurnaceController controller, FurnacePartType part)
        {
            furnaceController = controller;
            partType = part;
        }

        public string GetPromptText(PlayerController player)
        {
            var ctrl = Controller;
            return ctrl != null ? ctrl.GetPromptForPart(partType, player) : string.Empty;
        }

        public void InteractPrimary(PlayerController player)
        {
            var ctrl = Controller;
            if (ctrl != null)
                ctrl.InteractPart(partType, player);
        }

        public void InteractSecondary(PlayerController player)
        {
            var ctrl = Controller;
            if (ctrl == null) return;

            // Convenience: pressing [F] on Door/Latch/Firebox toggles the door even while holding firewood
            if (partType == FurnacePartType.Door || partType == FurnacePartType.Latch || partType == FurnacePartType.Firebox)
                ctrl.ToggleDoor();
            else if (partType == FurnacePartType.AshDrawer)
                ctrl.ToggleAshDrawer();
        }
    }
}
