using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom
{
    public partial class PencilRoomGameManager : MonoBehaviour
    {
        private void StepMechanicalAndSignPolish()
        {
            if (ExhaustFanBlades != null && Profile.PowerBreakerOn)
                ExhaustFanBlades.Rotate(0f, 0f, 220f * Time.deltaTime, Space.Self);

            if (Player == null || Player.CameraTransform == null) return;
            if (_fadeSigns == null)
            {
                var allTm = FindObjectsByType<TextMesh>();
                var list = new System.Collections.Generic.List<FadeSign>(allTm.Length);
                foreach (var tm in allTm)
                {
                    if (tm == null || tm == BenchCarvingTextMesh || !tm.gameObject.name.StartsWith("Sign_")) continue;
                    bool wallPlaque = tm.text.Contains("NGÀY LÀM") || tm.text.Contains("KHU VỰC") || tm.text.Contains("KHO LƯU");
                    list.Add(new FadeSign
                    {
                        Tm = tm,
                        BaseCol = tm.color,
                        MaxDist = wallPlaque ? 8.5f : 3.5f,
                        CheckView = !wallPlaque
                    });
                }
                _fadeSigns = list.ToArray();
            }

            Vector3 camPos = Player.CameraTransform.position;
            Vector3 camFwd = Player.CameraTransform.forward;
            for (int i = 0; i < _fadeSigns.Length; i++)
            {
                var fs = _fadeSigns[i];
                if (fs.Tm == null) continue;
                bool hideUnbought = (fs.Tm.text.Contains("MÁY CẮT RÃNH") && !Profile.HasGrooveMachine)
                    || ((fs.Tm.text.Contains("MÁY ÉP & NUNG CHÌ") || fs.Tm.text.Contains("MÁY CẮT GRAPHITE")) && !Profile.HasGraphiteMachine);
                if (hideUnbought)
                {
                    var hc = fs.BaseCol; hc.a = 0f; fs.Tm.color = hc;
                    continue;
                }
                Vector3 to = fs.Tm.transform.position - camPos;
                float dist = to.magnitude;
                float a = Mathf.InverseLerp(fs.MaxDist, fs.MaxDist * 0.55f, dist);
                if (fs.CheckView && dist > 0.01f)
                {
                    float dot = Vector3.Dot(camFwd, to / dist);
                    a *= Mathf.InverseLerp(0.32f, 0.78f, dot);
                }
                var c = fs.BaseCol;
                c.a = a;
                fs.Tm.color = c;
            }
        }

        private void EnsurePostRefs()
        {
            if (GlobalPostVolume == null) GlobalPostVolume = FindAnyObjectByType<Volume>();
            if (GlobalPostVolume == null || GlobalPostVolume.profile == null) return;
            GlobalPostVolume.profile.TryGet(out _colorAdj);
            GlobalPostVolume.profile.TryGet(out _dof);
            GlobalPostVolume.profile.TryGet(out _vignette);
        }

        private void StepPostAndMemoryAtmosphere()
        {
            EnsurePostRefs();
            float mem01 = Mathf.Clamp01(Profile.MemoryLevel / 100f);

            // Stylized dark industrial teal haze, subtly warming as memories surface
            Color coldFog = new Color(0.07f, 0.11f, 0.13f);
            Color warmFog = new Color(0.11f, 0.15f, 0.17f);
            RenderSettings.fogColor = Color.Lerp(coldFog, warmFog, mem01);

            bool inFocus = Player != null && Player.IsFocusMode;
            bool closeFocus = inFocus || (Player != null && Player.IsInspecting) || ScreenState == RoomScreenState.LorePopup;

            // Smoothly blend between Gameplay Volume (Priority 0) and FocusMode Volume (Priority 1, includes DoF)
            if (FocusModePostVolume != null)
                FocusModePostVolume.weight = Mathf.Lerp(FocusModePostVolume.weight, closeFocus ? 1f : 0f, Time.deltaTime * 8f);

            if (_colorAdj != null)
            {
                Color coldTint = new Color(0.97f, 1.00f, 1.01f);
                Color warmTint = new Color(1.03f, 0.99f, 0.94f);
                _colorAdj.colorFilter.value = Color.Lerp(coldTint, warmTint, mem01);
                _colorAdj.postExposure.value = Mathf.Lerp(_colorAdj.postExposure.value, 0.95f, Time.deltaTime * 6f);
                _colorAdj.contrast.value = 6f;
                _colorAdj.saturation.value = Mathf.Lerp(-8f, -2f, mem01);
            }
            if (_vignette != null)
            {
                float targetVig = IsPlayerHidingInArchive ? 0.40f : (Profile.PowerBreakerOn ? 0.16f : 0.34f);
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, targetVig, Time.deltaTime * 8f);
            }
            if (_dof != null && FocusModePostVolume == null)
            {
                _dof.active = closeFocus;
            }
        }

        private void StepLightingAtmosphere()
        {
            if (CeilingFluorescents == null) return;
            if (!Profile.PowerBreakerOn)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 5.2f);
                for (int i = 0; i < CeilingFluorescents.Length; i++)
                {
                    var lt = CeilingFluorescents[i];
                    if (lt == null) continue;
                    lt.color = new Color(0.85f, 0.14f, 0.12f); // Emergency blackout red
                    lt.intensity = (i % 2 == 0) ? (0.45f + pulse * 1.95f) : (0.18f + (1f - pulse) * 0.75f);
                }
                return;
            }

            _flickerTimer -= Time.deltaTime;
            if (_flickerTimer > 0f) return;
            _flickerTimer = Random.Range(0.20f, 0.75f);

            bool anyJam = Profile.GrooveMachineJammed || Profile.GraphiteMachineJammed;
            for (int i = 0; i < CeilingFluorescents.Length; i++)
            {
                var lt = CeilingFluorescents[i];
                if (lt == null) continue;
                // Cool-neutral fluorescent vs warm #F2D98D shift as Memory grows
                Color coldFl = new Color(0.86f, 0.90f, 0.84f);
                Color warmShift = new Color(0.96f, 0.85f, 0.58f);
                lt.color = Color.Lerp(coldFl, warmShift, Mathf.Clamp01(Profile.MemoryLevel / 100f) * 0.55f);

                // Art Bible Section 7: Rare purposeful flicker (corridor Day 5+, or machine jam)
                bool eerieCorridor = Profile.Day >= 5 && i == CeilingFluorescents.Length - 1;
                bool jamFlicker = anyJam && i == CeilingFluorescents.Length - 2;
                float steadyI = (i == 0 || i == 1 || i == 3) ? 10.5f : 9.0f;
                lt.intensity = (eerieCorridor || jamFlicker) && Random.value < 0.25f ? Random.Range(1.8f, 3.8f) : steadyI;
            }
        }

        private void RecalculateMemoryLevel()
        {
            int clues = 0;
            for (int i = 0; i < 6; i++) if ((Profile.CollectedCluesMask & (1 << i)) != 0) clues++;
            int echoes = 0;
            for (int i = 0; i < 5; i++) if ((Profile.MemoryEchoesMask & (1 << i)) != 0) echoes++;

            int mem = (Profile.Day - 1) * 10
                + clues * 6
                + echoes * 5
                + (Profile.KeptRedPencil_Day2 ? 5 : 0)
                + (Profile.ReadForbiddenLetter_Day4 ? 8 : 0)
                + (Profile.InterruptedMachine_Day5 ? 6 : 0)
                + (Profile.ListenedToOwnRecording_Day6 ? 14 : 0);

            if (EndingTitle != null && EndingTitle.Contains("NHỚ LẠI")) mem = 100;
            Profile.MemoryLevel = Mathf.Clamp(mem, 0, 100);
        }

        private void SyncRoomEnvironment()
        {
            RecalculateMemoryLevel();
            if (Profile.Day >= 4) Profile.MachineRoomOpen = true;
            // Day 7 rule: Basement hatch ONLY unlocks when Main circuit breaker is flipped with Breaker Key!
            if (Profile.Day < 7) Profile.BasementHatchOpen = false;

            if (CorridorDoorLeaf != null)
            {
                CorridorDoorLeaf.SetActive(true);
                float doorAngle = Profile.Day < 6
                    ? 0f
                    : (Profile.LockedCorridorOpen ? -92f : -14f); // Cracked ajar on Day 6 from #06's pry marks
                CorridorDoorLeaf.transform.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            }
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Profile.BasementHatchOpen ? Quaternion.Euler(-78f, 0f, 0f) : Quaternion.identity;
            if (GrooveMachineVisual != null) GrooveMachineVisual.SetActive(Profile.HasGrooveMachine);
            if (GraphiteMachineVisual != null) GraphiteMachineVisual.SetActive(Profile.HasGraphiteMachine);
            ProfessorStealth?.SyncActiveForDay();

            // Art Bible v2.0: Memory leaks into the factory (Linh's painting & flower sprout)
            if (LinhPaintingProp != null) LinhPaintingProp.SetActive(Profile.MemoryLevel >= 20 || Profile.Day >= 3);
            if (LinhMemoryLight != null)
            {
                LinhMemoryLight.gameObject.SetActive(Profile.MemoryLevel >= 35 || Profile.Day >= 4);
                LinhMemoryLight.intensity = Mathf.Lerp(0.6f, 2.8f, Mathf.Clamp01(Profile.MemoryLevel / 100f));
            }
            if (MemoryFlowerProp != null) MemoryFlowerProp.SetActive(Profile.MemoryLevel >= 55 || Profile.Day >= 5);

            if (LorePropObjects != null)
            {
                bool[] visible =
                {
                    Profile.Day >= 2 || Profile.OrderCompletedToday || (Profile.CollectedCluesMask & 1) != 0,
                    Profile.Day >= 3 || (Profile.CollectedCluesMask & 2) != 0,
                    Profile.Day >= 3 || (Profile.CollectedCluesMask & 4) != 0,
                    Profile.Day >= 5 || (Profile.CollectedCluesMask & 8) != 0,
                    Profile.LockedCorridorOpen || (Profile.CollectedCluesMask & 16) != 0,
                    Profile.LockedCorridorOpen || (Profile.CollectedCluesMask & 32) != 0
                };
                for (int i = 0; i < LorePropObjects.Length && i < visible.Length; i++)
                    if (LorePropObjects[i] != null) LorePropObjects[i].SetActive(visible[i]);
            }

            if (BenchCarvingTextMesh != null)
            {
                bool showCarve = Profile.LoopResetCount > 0;
                BenchCarvingTextMesh.gameObject.SetActive(showCarve);
                if (showCarve) BenchCarvingTextMesh.text = $"LẦN THỨ {Profile.LoopResetCount:00}. ĐỪNG QUÊN CÔ ẤY.";
            }
        }
    }
}
