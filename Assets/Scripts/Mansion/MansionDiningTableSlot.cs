using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Interactive Dining Table place-setting slot for the "Last Supper 1954" ritual puzzle.
    /// Player carries the required prop (e.g., Wine Glass, Mother's Gilded Teacup, Antique Plate)
    /// and presses [E] while aiming at the seat marker to snap it cleanly onto the tablecloth.
    /// </summary>
    public class MansionDiningTableSlot : MonoBehaviour, IMansionInteractable
    {
        [Header("Seat Ritual Config")]
        public string SeatLabel = "Chỗ Ngồi Chủ Nhà";
        public string RequiredDisplayName = "Ly Rượu Vang Đỏ";
        [Tooltip("Optional exact match against MansionBreakableProp.PuzzleItemId (e.g., 'MotherTeacup').")]
        public string RequiredPuzzleItemId = "";
        [Tooltip("Case-insensitive keyword(s) separated by '|' matched against PropName or GameObject name (e.g., 'Rượu|WineGlass').")]
        public string RequiredKeywords = "Rượu|WineGlass";
        [Tooltip("Exact local Y offset above this slot's origin where the placed prop's bottom rests.")]
        public float SnapSurfaceOffsetY = 0.002f;
        public float SnapYawDeg = 0f;

        [Header("References")]
        public MansionDiningTablePuzzle PuzzleController;
        public GameObject EmptyMarkerVisual;

        public bool IsFilled { get; private set; }
        public MansionBreakableProp PlacedProp { get; private set; }

        private Collider _slotCollider;
        private static AudioClip _sPlaceChimeClip;

        private void Awake()
        {
            _slotCollider = GetComponent<Collider>();
        }

        public bool MatchesProp(MansionBreakableProp prop)
        {
            if (prop == null) return false;

            if (!string.IsNullOrEmpty(RequiredPuzzleItemId))
            {
                return string.Equals(prop.PuzzleItemId, RequiredPuzzleItemId, System.StringComparison.OrdinalIgnoreCase);
            }

            if (string.IsNullOrEmpty(RequiredKeywords)) return true;

            string[] keys = RequiredKeywords.Split('|');
            string pName = prop.PropName ?? "";
            string gName = prop.gameObject.name ?? "";
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i].Trim();
                if (string.IsNullOrEmpty(k)) continue;
                if (pName.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    gName.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (IsFilled) return string.Empty;

            var held = MansionBreakableProp.ActiveHeldProp;
            if (held != null)
                return "Đặt";

            return string.Empty;
        }

        public void Interact(MansionTestPlayer player)
        {
            if (IsFilled) return;

            var held = MansionBreakableProp.ActiveHeldProp;
            if (held == null)
                return;

            if (!MatchesProp(held))
            {
                player?.ShowToast("Món này không hợp với chỗ ngồi này.", 2.0f);
                return;
            }

            // Snap prop gently onto the tablecloth right on this seat marker!
            Vector3 snapPos = transform.position + Vector3.up * SnapSurfaceOffsetY;
            Quaternion snapRot = Quaternion.Euler(0f, SnapYawDeg, 0f);
            held.PlaceOnSurface(snapPos, snapRot);

            // Lock placed ritual item so it stays pristine and cannot be accidentally knocked off or broken
            held.CanBreak = false;
            foreach (var c in held.GetComponentsInChildren<Collider>(true))
                c.enabled = false;

            IsFilled = true;
            PlacedProp = held;
            if (_slotCollider != null) _slotCollider.enabled = false;
            if (EmptyMarkerVisual != null) EmptyMarkerVisual.SetActive(false);

            AudioSource.PlayClipAtPoint(GetOrCreatePlaceChimeClip(), snapPos, 0.72f);

            if (PuzzleController != null)
                PuzzleController.NotifySlotFilled(this, player);
            else
                player?.ShowToast($"Đã đặt [{held.PropName}] vào {SeatLabel}.", 2.4f);
        }

        private static AudioClip GetOrCreatePlaceChimeClip()
        {
            if (_sPlaceChimeClip != null) return _sPlaceChimeClip;
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.42f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                // Delicate crystal/porcelain clink + subtle warm musical chime confirmation
                float clink = Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.36f * Mathf.Exp(-t * 36f)
                            + Mathf.Sin(2f * Mathf.PI * 2960f * t) * 0.22f * Mathf.Exp(-t * 48f);
                float chime = Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.30f * Mathf.Exp(-t * 7.5f)
                            + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.22f * Mathf.Exp(-t * 9.0f);
                data[i] = Mathf.Clamp((clink + chime) * 0.85f, -1f, 1f);
            }
            _sPlaceChimeClip = AudioClip.Create("DiningSlot_PlaceChime", len, 1, sr, false);
            _sPlaceChimeClip.SetData(data, 0);
            return _sPlaceChimeClip;
        }
    }
}
