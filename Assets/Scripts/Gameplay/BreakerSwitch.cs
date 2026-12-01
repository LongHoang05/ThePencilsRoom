using System.Collections.Generic;
using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Interactive Breaker Switch mounted on a utility pole's junction box.
    /// Flipping it with [E] cuts power to breaker-linked Active cables so they can be safely removed.
    /// </summary>
    public class BreakerSwitch : MonoBehaviour
    {
        public int PoleClusterId = 1;
        public Transform LeverPivot;
        public Renderer StatusLedRenderer;
        public bool IsPowerOff { get; private set; }

        public List<CableStrand> LinkedCables = new List<CableStrand>();

        public void FlipBreaker()
        {
            if (IsPowerOff) return;
            IsPowerOff = true;

            if (LeverPivot != null)
                LeverPivot.localEulerAngles = new Vector3(-55f, 0f, 0f);

            if (StatusLedRenderer != null && StatusLedRenderer.material != null)
            {
                StatusLedRenderer.material.SetColor("_BaseColor", Palette.AccentGreen);
                StatusLedRenderer.material.EnableKeyword("_EMISSION");
                StatusLedRenderer.material.SetColor("_EmissionColor", Palette.AccentGreen * 1.5f);
            }

            int poweredDown = 0;
            foreach (var cable in LinkedCables)
            {
                if (cable != null && cable.PowerDownFromBreaker())
                    poweredDown++;
            }

            SynthAudio.Instance?.PlayBreakerFlip();
            GameLoop.Instance?.OnBreakerFlipped(this, poweredDown);
        }

        public string GetPromptText()
        {
            return IsPowerOff
                ? $"CẦU DAO CỤM {PoleClusterId}: ĐÃ NGẮT ĐIỆN AN TOÀN"
                : $"[E] Gạt Cầu Dao Cụm {PoleClusterId} để ngắt điện các dây nối!";
        }
    }
}
