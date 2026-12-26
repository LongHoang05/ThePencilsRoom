using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Coordinates the 3-seat "Last Supper 1954" Dining Table ritual puzzle.
    /// Once all 3 missing place settings (Father's Wine Glass, Mother's Gilded Teacup, Son's Antique Plate)
    /// are restored, releases the hidden mechanical latch on the Antique Sideboard's lower center cupboard
    /// so its doors creak open to reveal the missing Clock Brass Weight!
    /// </summary>
    public class MansionDiningTablePuzzle : MonoBehaviour
    {
        [Header("Table Ritual Slots (3 Missing Seats)")]
        public List<MansionDiningTableSlot> Slots = new List<MansionDiningTableSlot>();

        [Header("Reward: Sideboard Lower Cupboard Doors")]
        public List<MansionCabinetPart> MechanismLockedParts = new List<MansionCabinetPart>();
        public float CrackOpenFraction = 0.48f;

        [Header("Stage 1: Randomize Sideboard Key Inside Teapots")]
        [Tooltip("Mỗi lần chơi mới sẽ tự động giấu ngẫu nhiên Chìa Khóa Ngăn Kéo Búp-phê vào 1 chiếc ấm trà sứ bất kỳ trong Tủ Chén (hoặc trong Phòng Ăn).")]
        public bool RandomizeKeyInTeapots = true;
        public string SideboardKeyObjectName = "Prop_Dining_SideboardKeyPickup";

        public bool IsSolved { get; private set; }

        private void Start()
        {
            if (RandomizeKeyInTeapots)
                RandomizeSideboardKeyInTeapots();
        }

        private void RandomizeSideboardKeyInTeapots()
        {
            var allProps = FindObjectsByType<MansionBreakableProp>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allProps == null || allProps.Length == 0) return;

            GameObject keyObj = null;
            var cabinetTeapots = new List<MansionBreakableProp>();
            var anyDiningTeapots = new List<MansionBreakableProp>();

            GameObject chinaCab = GameObject.Find("Prop_Dining_ChinaCabinet");
            Transform cabTr = chinaCab != null ? chinaCab.transform : null;

            for (int i = 0; i < allProps.Length; i++)
            {
                var bp = allProps[i];
                if (bp == null || !bp.CanBreak || bp.IsBroken) continue;

                // Capture the existing hidden sideboard key reference & clear it before reassigning randomly
                if (bp.HiddenSceneObject != null && bp.HiddenSceneObject.name == SideboardKeyObjectName)
                {
                    keyObj = bp.HiddenSceneObject;
                    bp.HiddenSceneObject = null;
                }

                string n = (bp.gameObject.name + " " + bp.PropName).ToLowerInvariant();
                if (!n.Contains("teapot") && !n.Contains("ấm")) continue;

                // Only include teapots inside the Dining Room area (around X: -19..-11, Z: -4..5)
                Vector3 p = bp.transform.position;
                if (p.x >= -19.5f && p.x <= -10.5f && p.z >= -4.5f && p.z <= 5.5f && p.y < 3.5f)
                {
                    anyDiningTeapots.Add(bp);
                    if (cabTr != null && bp.transform.IsChildOf(cabTr))
                        cabinetTeapots.Add(bp);
                }
            }

            // Fallback: locate the key object directly even if inactive
            if (keyObj == null)
            {
                foreach (var pi in FindObjectsByType<MansionPickupItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (pi != null && (pi.gameObject.name == SideboardKeyObjectName || pi.ItemId == "SideboardDrawerKey"))
                    {
                        keyObj = pi.gameObject;
                        break;
                    }
                }
            }

            if (keyObj == null) return;

            // Prefer randomizing across all teapots in the China Cabinet (matches Butler's Diary clue);
            // if only 0-1 teapot is inside the cabinet, expand to all Dining Room teapots (incl. Serving Trolley)!
            List<MansionBreakableProp> pool = cabinetTeapots.Count >= 2 ? cabinetTeapots : anyDiningTeapots;
            if (pool.Count == 0) return;

            int chosenIdx = Random.Range(0, pool.Count);
            MansionBreakableProp chosen = pool[chosenIdx];

            chosen.HiddenSceneObject = keyObj;
            chosen.RevealOnPickup = false;
            chosen.PlayRattleHintWhenHidden = true;
            chosen.RattleHintToast = "";
            chosen.HiddenRevealToast = "";

            keyObj.transform.position = chosen.transform.position + Vector3.up * 0.04f;
            keyObj.SetActive(false);

            Debug.Log($"[MansionDiningTablePuzzle] Randomized SideboardDrawerKey inside '{chosen.name}' (#{chosenIdx + 1}/{pool.Count} teapots).");
        }

        public int FilledCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Slots.Count; i++)
                    if (Slots[i] != null && Slots[i].IsFilled) c++;
                return c;
            }
        }

        public void NotifySlotFilled(MansionDiningTableSlot slot, MansionTestPlayer player)
        {
            if (IsSolved) return;

            int filled = FilledCount;
            int total = Mathf.Max(1, Slots.Count);

            if (filled < total)
                return;

            // All 3 seats restored -> mechanically unlock & creak open the Sideboard lower center cupboard!
            IsSolved = true;
            Vector3 rewardPos = transform.position;
            for (int i = 0; i < MechanismLockedParts.Count; i++)
            {
                var part = MechanismLockedParts[i];
                if (part != null)
                {
                    part.UnlockAndCrackOpen(CrackOpenFraction);
                    rewardPos = part.transform.position;
                }
            }

            MansionNoiseBus.Emit(rewardPos, MansionSoundType.DoorOpen, gameObject, radiusOverride: 9.5f);
            player?.ShowToast("Có tiếng chốt mở vang lên từ phía tủ gỗ...", 3.0f);
        }
    }
}
