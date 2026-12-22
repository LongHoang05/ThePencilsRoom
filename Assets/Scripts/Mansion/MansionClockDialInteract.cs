using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Child interactable trigger placed directly over Clock_Dial inside Door_Hood
    /// so the player can focus on the Roman dial and solve the 09:20 real-time puzzle.
    /// (Must live in its own .cs file matching its MonoBehaviour class name so Unity serializes m_Script into prefabs!)
    /// </summary>
    public class MansionClockDialInteract : MonoBehaviour, IMansionInteractable
    {
        public MansionGrandfatherClock Clock;

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (Clock == null) Clock = GetComponentInParent<MansionGrandfatherClock>();
            return Clock != null ? Clock.GetDialPrompt(player) : "";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (Clock == null) Clock = GetComponentInParent<MansionGrandfatherClock>();
            if (Clock != null) Clock.InteractDial(player);
        }
    }
}
