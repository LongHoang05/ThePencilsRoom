using UnityEngine;

namespace ThePencilRoom
{
    public enum HatchTriggerPart
    {
        BellRope = 0,
        ShutterDoor = 1
    }

    /// <summary>
    /// Lightweight per-part interactable trigger attached onto the Collider of Hatch_BellRope or Hatch_ShutterDoor.
    /// Allows any Raycast interaction system to ring the bell or toggle the shutter cleanly without coupling.
    /// </summary>
    public class HatchInteractTrigger : MonoBehaviour
    {
        [SerializeField] private ServiceHatchController hatchController;
        [SerializeField] private HatchTriggerPart triggerPart = HatchTriggerPart.BellRope;

        public HatchTriggerPart TriggerPart => triggerPart;
        public ServiceHatchController Controller => hatchController;

        private void Awake()
        {
            if (hatchController == null)
                hatchController = GetComponentInParent<ServiceHatchController>();
        }

        public void Configure(ServiceHatchController controller, HatchTriggerPart part)
        {
            hatchController = controller;
            triggerPart = part;
        }

        public void Interact()
        {
            if (hatchController == null)
                hatchController = GetComponentInParent<ServiceHatchController>();
            if (hatchController == null) return;

            if (triggerPart == HatchTriggerPart.BellRope)
                hatchController.RingBell();
            else
                hatchController.ToggleShutter();
        }

        public string GetInteractionPrompt()
        {
            if (triggerPart == HatchTriggerPart.BellRope)
                return "[F] Giật dây rung chuông giao hàng";

            bool isOpen = hatchController != null && hatchController.IsOpen;
            return isOpen ? "[F] Đóng cửa sập giao hàng" : "[F] Mở cửa sập giao hàng";
        }
    }
}
