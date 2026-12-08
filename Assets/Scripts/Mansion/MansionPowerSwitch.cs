using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Wall-mounted electrical breaker in Research Lab (Floor 2) to restore Emergency Exit power.
    /// </summary>
    public class MansionPowerSwitch : MonoBehaviour, IMansionInteractable
    {
        public string SwitchLabel = "Cầu dao nguồn điện Thoát Hiểm";
        public Transform LeverPivot;
        public Light IndicatorLight;
        public Renderer IndicatorRenderer;

        private bool _activated;

        private void Update()
        {
            if (LeverPivot != null)
            {
                Quaternion target = Quaternion.Euler(_activated ? -48f : 42f, 0f, 0f);
                LeverPivot.localRotation = Quaternion.Slerp(LeverPivot.localRotation, target, Time.deltaTime * 9f);
            }
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (_activated) return $"{SwitchLabel}: ĐÃ BẬT NGUỒN ĐIỆN";
            return $"[E] Gạt {SwitchLabel}";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (_activated)
            {
                player?.ShowToast("Nguồn điện thoát hiểm đã được khôi phục!", 2.2f);
                return;
            }

            _activated = true;

            if (IndicatorLight != null)
                IndicatorLight.color = new Color(0.22f, 0.96f, 0.42f);

            if (IndicatorRenderer != null && IndicatorRenderer.material != null)
            {
                Color green = new Color(0.18f, 0.92f, 0.36f);
                if (IndicatorRenderer.material.HasProperty("_BaseColor"))
                    IndicatorRenderer.material.SetColor("_BaseColor", green);
                if (IndicatorRenderer.material.HasProperty("_Color"))
                    IndicatorRenderer.material.SetColor("_Color", green);
            }

            if (MansionGameState.Instance != null)
            {
                MansionGameState.Instance.SetPowerRestored();
                MansionGameState.Instance.RefreshObjective(player);
                // Loud electrical surge noise (triggers Chase 1 in Step 2!)
                MansionGameState.Instance.EmitNoise(transform.position, 14f);
            }

            player?.ShowToast("ĐÃ KHÔI PHỤC NGUỒN ĐIỆN! Hệ thống Cửa Thoát Hiểm ở Tầng 1 đã được cấp điện!", 4.2f);
        }
    }
}
