using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Child interactable trigger placed inside the open Door_Trunk cavity of the Grandfather Clock
    /// so the player can hang the missing Center Brass Weight onto the empty chain hook.
    /// (Must live in its own .cs file matching its MonoBehaviour class name so Unity serializes m_Script into prefabs!)
    /// </summary>
    public class MansionClockWeightHook : MonoBehaviour, IMansionInteractable
    {
        public MansionGrandfatherClock Clock;

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (Clock == null) Clock = GetComponentInParent<MansionGrandfatherClock>();
            return Clock != null ? Clock.GetWeightHookPrompt(player) : "";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (Clock == null) Clock = GetComponentInParent<MansionGrandfatherClock>();
            if (Clock != null) Clock.InteractWeightHook(player);
        }
    }
}
