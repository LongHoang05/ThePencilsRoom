using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ThePencilRoom
{
    public partial class FurnaceController : MonoBehaviour
    {
        private IEnumerator CoOpenDoorInternal()
        {
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
            {
                Quaternion targetLatch = _latchClosedRot * Quaternion.Euler(latchOpenEuler);
                yield return AnimateLocalRotation(latchPivot, _latchClosedRot, targetLatch, latchOpenDuration, easeOutOnly: false);
            }
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion targetDoor = _doorClosedRot * Quaternion.Euler(doorOpenEuler);
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorOpenDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float easeOut = 1f - Mathf.Pow(1f - u, 3f);
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(_doorClosedRot, targetDoor, easeOut);
                    _doorOpen01 = easeOut;
                    yield return null;
                }
                doorHingePivot.localRotation = targetDoor;
                _doorOpen01 = 1f;
            }
            IsDoorOpen = true;
            OnDoorOpened?.Invoke();
        }

        private IEnumerator CoCloseDoorInternal()
        {
            if (IsAshDrawerOpen)
            {
                if (ashClueCollider != null) ashClueCollider.enabled = false;
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                if (ashDrawerTransform != null)
                    yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, _ashClosedLocalPos, ashSlideDuration);
                IsAshDrawerOpen = false;
            }
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion startDoor = doorHingePivot.localRotation;
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorCloseDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = u * u * (3f - 2f * u);
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(startDoor, _doorClosedRot, ease);
                    _doorOpen01 = 1f - ease;
                    yield return null;
                }
                doorHingePivot.localRotation = _doorClosedRot;
                _doorOpen01 = 0f;
            }
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
                yield return AnimateLocalRotation(latchPivot, latchPivot.localRotation, _latchClosedRot, latchCloseDuration, easeOutOnly: false);
            IsDoorOpen = false;
            OnDoorClosed?.Invoke();
        }


        // =========================================================================
        // COROUTINE MECHANICAL SEQUENCES
        // =========================================================================

        private IEnumerator CoOpenDoorSequence()
        {
            IsAnimating = true;

            // Step 1: Latch_Open (0° -> 40° in 0.2s)
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
            {
                Quaternion targetLatch = _latchClosedRot * Quaternion.Euler(latchOpenEuler);
                yield return AnimateLocalRotation(latchPivot, _latchClosedRot, targetLatch, latchOpenDuration, easeOutOnly: false);
            }

            // Step 2: Door_Open (0° -> 100° around left hinge in 0.6s with smooth deceleration at end)
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion targetDoor = _doorClosedRot * Quaternion.Euler(doorOpenEuler);
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorOpenDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float easeOut = 1f - Mathf.Pow(1f - u, 3f); // Cubic ease-out deceleration
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(_doorClosedRot, targetDoor, easeOut);
                    _doorOpen01 = easeOut;
                    yield return null;
                }
                doorHingePivot.localRotation = targetDoor;
                _doorOpen01 = 1f;
            }

            IsDoorOpen = true;
            IsAnimating = false;
            OnDoorOpened?.Invoke();
        }

        private IEnumerator CoCloseDoorSequence()
        {
            IsAnimating = true;

            // Step 1 (if ash drawer was left pulled out): AshDraw_Push (0.5s) first!
            if (IsAshDrawerOpen)
            {
                if (ashClueCollider != null) ashClueCollider.enabled = false;
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                if (ashDrawerTransform != null)
                    yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, _ashClosedLocalPos, ashSlideDuration);
                IsAshDrawerOpen = false;
            }

            // Step 2: Door_Close (100° -> 0° in 0.5s)
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion startDoor = doorHingePivot.localRotation;
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorCloseDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = u * u * (3f - 2f * u);
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(startDoor, _doorClosedRot, ease);
                    _doorOpen01 = 1f - ease;
                    yield return null;
                }
                doorHingePivot.localRotation = _doorClosedRot;
                _doorOpen01 = 0f;
            }

            // Step 3: Latch_Close (40° -> 0° in 0.2s)
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
                yield return AnimateLocalRotation(latchPivot, latchPivot.localRotation, _latchClosedRot, latchCloseDuration, easeOutOnly: false);

            IsDoorOpen = false;
            IsAnimating = false;
            OnDoorClosed?.Invoke();
        }

        private IEnumerator CoSlideAshDrawer(bool open)
        {
            IsAnimating = true;
            if (!open && ashClueCollider != null)
                ashClueCollider.enabled = false;

            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            if (ashDrawerTransform != null)
            {
                Vector3 target = open ? _ashOpenLocalPos : _ashClosedLocalPos;
                yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, target, ashSlideDuration);
            }

            IsAshDrawerOpen = open;
            if (open && ashClueCollider != null)
                ashClueCollider.enabled = true;

            IsAnimating = false;
            if (open)
                OnAshDrawerOpened?.Invoke();
        }

        private static IEnumerator AnimateLocalRotation(Transform target, Quaternion from, Quaternion to, float duration, bool easeOutOnly)
        {
            float t = 0f;
            float dur = Mathf.Max(0.04f, duration);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = easeOutOnly ? (1f - Mathf.Pow(1f - u, 3f)) : (u * u * (3f - 2f * u));
                target.localRotation = Quaternion.SlerpUnclamped(from, to, ease);
                yield return null;
            }
            target.localRotation = to;
        }

        private static IEnumerator AnimateLocalPosition(Transform target, Vector3 from, Vector3 to, float duration)
        {
            float t = 0f;
            float dur = Mathf.Max(0.04f, duration);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = u * u * (3f - 2f * u);
                target.localPosition = Vector3.LerpUnclamped(from, to, ease);
                yield return null;
            }
            target.localPosition = to;
        }

        // =========================================================================
        // FIRE VFX & DYNAMIC LIGHT FLICKER
        // =========================================================================

        private void ApplyFireVisuals(float now)
        {
            float heat01 = Mathf.InverseLerp(ambientTempC, 580f, CurrentTemperatureC);
            float flicker = Mathf.PerlinNoise(_flickerSeed + now * 6.5f, now * 2.1f) * 0.28f
                          + Mathf.Sin(now * 14.3f + _flickerSeed) * 0.08f;

            float boostFactor = 0.55f + heat01 * 1.45f + _flarePulse01 * 0.85f;

            if (firePointLight != null)
            {
                float targetIntensity = (baseLightIntensity * (0.45f + heat01 * 0.85f) + _doorOpen01 * doorOpenLightBonus + heat01 * fueledLightBonus + _flarePulse01 * 3.5f) * (0.86f + flicker);
                firePointLight.intensity = Mathf.Max(0.45f, targetIntensity);
                firePointLight.range = Mathf.Lerp(2.4f, 4.2f, Mathf.Clamp01(_doorOpen01 * 0.5f + heat01 * 0.5f));
                firePointLight.color = IsOverheating
                    ? Color.Lerp(new Color(1.0f, 0.36f, 0.08f), new Color(1.0f, 0.16f, 0.04f), 0.5f + flicker)
                    : Color.Lerp(new Color(0.96f, 0.42f, 0.10f), new Color(1.0f, 0.58f, 0.16f), heat01);
            }

            if (doorSpillLight != null)
            {
                float spillTarget = _doorOpen01 * (1.6f + heat01 * 3.0f + _flarePulse01 * 2.5f) * (0.88f + flicker);
                doorSpillLight.intensity = Mathf.Max(0f, spillTarget);
                doorSpillLight.enabled = _doorOpen01 > 0.02f;
            }

            if (fireFlameParticles != null)
            {
                var em = fireFlameParticles.emission;
                em.rateOverTime = 12f * boostFactor + _doorOpen01 * 6f;
                var main = fireFlameParticles.main;
                main.startSizeMultiplier = Mathf.Lerp(0.08f, 0.22f, Mathf.Clamp01(heat01 * 0.8f + _flarePulse01 * 0.4f));
            }

            if (fireEmberParticles != null)
            {
                var em = fireEmberParticles.emission;
                em.rateOverTime = 6f * boostFactor + _doorOpen01 * 8f;
            }

            if (overheatSmokeParticles != null)
            {
                var em = overheatSmokeParticles.emission;
                em.rateOverTime = IsOverheating ? Mathf.Lerp(10f, 26f, Mathf.InverseLerp(550f, 635f, CurrentTemperatureC)) : 0f;
            }
        }

        private void SetBurningLogsVisible(int count)
        {
            if (burningLogObjects == null) return;
            for (int i = 0; i < burningLogObjects.Length; i++)
            {
                if (burningLogObjects[i] != null)
                    burningLogObjects[i].SetActive(i < count);
            }
        }

        private void PlaySoundOrFallback(AudioClip clip, int fallbackKind)
        {
            if (clip != null && furnaceAudioSource != null)
            {
                furnaceAudioSource.PlayOneShot(clip);
                return;
            }

            var audio = PencilRoomAudio.Instance;
            if (audio == null) return;
            switch (fallbackKind)
            {
                case 0: audio.PlayScrollTick(0.85f); break; // Latch snap
                case 1: audio.PlayPressClank(); break;      // Creaky iron door
                case 2: audio.PlayWoodBump(0.55f); break;   // Metal ash slide
                case 3: audio.PlayWoodBump(0.70f); break;   // Pickup firewood log
                case 4: audio.PlayConfirmSpace(); break;    // Firewood flare
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor helper invoked by PencilRoomBuilder to bind all generated pivots, VFX, and colliders cleanly.
        /// </summary>
        public void BindFromBuilder(
            Transform doorPivot,
            Transform latch,
            Transform ashDrawer,
            Collider ashClueCol,
            Collider fireboxCol,
            ParticleSystem flamePs,
            ParticleSystem emberPs,
            Light innerFireLight,
            Light spillLight,
            GameObject[] burningLogs,
            WorkStation kilnStation,
            ParticleSystem overheatSmokePs = null)
        {
            doorHingePivot = doorPivot;
            latchPivot = latch;
            ashDrawerTransform = ashDrawer;
            ashClueCollider = ashClueCol;
            fireboxCollider = fireboxCol;
            fireFlameParticles = flamePs;
            fireEmberParticles = emberPs;
            overheatSmokeParticles = overheatSmokePs;
            firePointLight = innerFireLight;
            doorSpillLight = spillLight;
            burningLogObjects = burningLogs;
            linkedKilnStation = kilnStation;
        }
#endif
    }
}
