using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// CleanWire Drop-off &amp; Recycling Station. Players dump collected wire spools here with [E]
    /// (or by stepping right up to the hopper) to convert them into Coins with bonus multiplier.
    /// </summary>
    public class RecyclerStation : MonoBehaviour
    {
        public Transform HopperVisual;
        public Renderer ScreenRenderer;

        public void TryDumpBag()
        {
            GameLoop.Instance?.RecycleCarriedBag(transform.position + Vector3.up * 1.8f);
        }

        public string GetPromptText()
        {
            var g = GameLoop.Instance;
            if (g == null) return "";
            if (g.BagSpoolCount <= 0)
                return "MÁY TÁI CHẾ CLEANWIRE — Cắt dây để thu gom cuộn dây trước!";
            return $"[E] Bỏ {g.BagSpoolCount} cuộn dây vào Máy Tái Chế (+Coins!)";
        }
    }
}
