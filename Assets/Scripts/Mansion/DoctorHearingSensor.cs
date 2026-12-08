using System;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// System 4: Hearing Detection.
    /// Listens to MansionNoiseBus for PlayerWalk, PlayerRun, DoorOpen, DoorSlam, ObjectDrop, and PocketWatch,
    /// each with distinct Inspector-adjustable hearing radii.
    /// </summary>
    public class DoctorHearingSensor : MonoBehaviour
    {
        [Header("Hearing Radii (Meters)")]
        [Range(1f, 30f)] public float PlayerWalkRadius = 5.5f;
        [Range(1f, 35f)] public float PlayerRunRadius = 12.5f;
        [Range(1f, 35f)] public float DoorOpenRadius = 9.0f;
        [Range(1f, 40f)] public float DoorSlamRadius = 18.0f;
        [Range(1f, 40f)] public float ObjectDropRadius = 15.0f;
        [Range(1f, 40f)] public float PocketWatchRadius = 16.0f;

        [Header("Acoustics & Filtering")]
        [Tooltip("Multiplies effective hearing radius when a solid wall sits between sound source and Doctor.")]
        [Range(0.25f, 1f)] public float WallAttenuation = 0.72f;
        [Tooltip("Reduces hearing distance across different floors (vertical distance > 2.4m).")]
        [Range(0.25f, 1f)] public float CrossFloorAttenuation = 0.65f;
        public LayerMask WallOcclusionMask = ~0;

        [Header("Debug Gizmos")]
        public bool DrawHearingGizmos = true;

        public event Action<MansionSoundEvent> OnSoundHeard;

        public bool HasHeardRecentSound => Time.time - LastHeardTimestamp <= 8f;
        public MansionSoundEvent LastHeardEvent { get; private set; }
        public float LastHeardTimestamp { get; private set; } = -999f;

        private void OnEnable()
        {
            MansionNoiseBus.OnSoundEmitted += HandleSoundEmitted;
        }

        private void OnDisable()
        {
            MansionNoiseBus.OnSoundEmitted -= HandleSoundEmitted;
        }

        public float GetRadiusForSound(MansionSoundType type)
        {
            switch (type)
            {
                case MansionSoundType.PlayerWalk: return PlayerWalkRadius;
                case MansionSoundType.PlayerRun: return PlayerRunRadius;
                case MansionSoundType.DoorOpen: return DoorOpenRadius;
                case MansionSoundType.DoorSlam: return DoorSlamRadius;
                case MansionSoundType.ObjectDrop: return ObjectDropRadius;
                case MansionSoundType.PocketWatch: return PocketWatchRadius;
                default: return 8f;
            }
        }

        private void HandleSoundEmitted(MansionSoundEvent soundEvent)
        {
            // Ignore sounds produced by the Doctor itself
            if (soundEvent.Source != null &&
                (soundEvent.Source == gameObject || soundEvent.Source.transform.IsChildOf(transform)))
                return;

            float baseRadius = soundEvent.RadiusOverride > 0f
                ? soundEvent.RadiusOverride
                : GetRadiusForSound(soundEvent.Type);

            Vector3 earPos = transform.position + Vector3.up * 1.55f;
            Vector3 delta = soundEvent.Position - earPos;
            float dist = delta.magnitude;

            float effectiveRadius = baseRadius;
            if (Mathf.Abs(soundEvent.Position.y - transform.position.y) > 2.4f)
                effectiveRadius *= CrossFloorAttenuation;

            if (dist > 0.25f && dist <= effectiveRadius)
            {
                if (Physics.Raycast(earPos, delta.normalized, out RaycastHit hit, dist - 0.15f, WallOcclusionMask, QueryTriggerInteraction.Ignore))
                {
                    bool hitSource = soundEvent.Source != null &&
                                     (hit.transform == soundEvent.Source.transform || hit.transform.IsChildOf(soundEvent.Source.transform));
                    if (!hitSource && !hit.transform.IsChildOf(transform))
                        effectiveRadius *= WallAttenuation;
                }
            }

            if (dist > effectiveRadius)
                return;

            LastHeardEvent = soundEvent;
            LastHeardTimestamp = Time.time;
            OnSoundHeard?.Invoke(soundEvent);
        }

        private void OnDrawGizmosSelected()
        {
            if (!DrawHearingGizmos) return;
            Vector3 pos = transform.position + Vector3.up * 0.15f;

            Gizmos.color = new Color(0.3f, 0.85f, 1f, 0.25f);
            Gizmos.DrawWireSphere(pos, PlayerWalkRadius);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.22f);
            Gizmos.DrawWireSphere(pos, PlayerRunRadius);

            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.18f);
            Gizmos.DrawWireSphere(pos, DoorSlamRadius);

            if (Application.isPlaying && HasHeardRecentSound)
            {
                Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
                Gizmos.DrawLine(transform.position + Vector3.up * 1.5f, LastHeardEvent.Position + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(LastHeardEvent.Position + Vector3.up * 0.3f, 0.45f);
            }
        }
    }
}
