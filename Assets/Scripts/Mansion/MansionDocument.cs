using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Readable lore note, #06 warning, subject dossier, or audio tape transcript in MansionMap.unity.
    /// </summary>
    public class MansionDocument : MonoBehaviour, IMansionInteractable
    {
        [Header("Document Info")]
        public string DocumentTitle = "Ghi chú của #06";
        [TextArea(4, 12)]
        public string BodyText = "Đừng giao cây bút chì cuối cùng...";
        public string InteractVerb = "Đọc";

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            return $"[E] {InteractVerb}: {DocumentTitle}";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (player == null) return;
            player.OpenDocument(DocumentTitle, BodyText);
        }
    }
}
