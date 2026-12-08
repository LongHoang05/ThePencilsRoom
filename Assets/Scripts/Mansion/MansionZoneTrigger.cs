using UnityEngine;

namespace ThePencilRoom.Mansion
{
    public enum MansionZoneKind
    {
        Room = 0,
        SafeRoom = 1,
        DangerZone = 2,
        StartHatch = 3,
        MainExit = 4
    }

    /// <summary>
    /// Standalone zone trigger for Safe Room (Washroom), Danger Zones (Doctor's Bedroom, Research Lab),
    /// and room labels inside MansionMap.unity.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MansionZoneTrigger : MonoBehaviour
    {
        public string RoomTitle = "Room";
        public int FloorNumber = 1;
        public MansionZoneKind ZoneKind = MansionZoneKind.Room;

        private void Reset()
        {
            var box = GetComponent<BoxCollider>();
            if (box != null) box.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<MansionTestPlayer>();
            if (player != null)
                player.SetCurrentZone(this);
        }

        private void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<MansionTestPlayer>();
            if (player != null)
                player.ClearCurrentZone(this);
        }
    }
}
