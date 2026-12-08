using System;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Categorized sound types detectable by the Doctor's Hearing Detection system.
    /// </summary>
    public enum MansionSoundType
    {
        PlayerWalk = 0,
        PlayerRun = 1,
        DoorOpen = 2,
        DoorSlam = 3,
        ObjectDrop = 4,
        PocketWatch = 5
    }

    /// <summary>
    /// Payload emitted through MansionNoiseBus whenever an audible event occurs in MansionMap.
    /// </summary>
    public struct MansionSoundEvent
    {
        public Vector3 Position;
        public MansionSoundType Type;
        public float RadiusOverride;
        public GameObject Source;
        public float Timestamp;
        public int Priority;

        public string GetDisplayName()
        {
            switch (Type)
            {
                case MansionSoundType.PlayerWalk: return "Bước chân đi bộ";
                case MansionSoundType.PlayerRun: return "Bước chân chạy";
                case MansionSoundType.DoorOpen: return "Mở cửa";
                case MansionSoundType.DoorSlam: return "Đóng cửa mạnh";
                case MansionSoundType.ObjectDrop: return "Đồ vật rơi";
                case MansionSoundType.PocketWatch: return "Đồng hồ quả quýt";
                default: return Type.ToString();
            }
        }
    }

    /// <summary>
    /// Global static noise event bus for MansionMap so any GameObject (player, doors, props, pocket watch)
    /// can emit sound events cleanly without direct coupling to the Doctor AI.
    /// </summary>
    public static class MansionNoiseBus
    {
        public static event Action<MansionSoundEvent> OnSoundEmitted;

        public static void Emit(Vector3 position, MansionSoundType type, GameObject source = null, float radiusOverride = 0f)
        {
            var evt = new MansionSoundEvent
            {
                Position = position,
                Type = type,
                RadiusOverride = radiusOverride,
                Source = source,
                Timestamp = Time.time,
                Priority = GetDefaultPriority(type)
            };
            OnSoundEmitted?.Invoke(evt);
        }

        public static void PlayerFootstep(Vector3 position, bool isRunning, GameObject source = null, float radiusOverride = 0f)
        {
            Emit(position, isRunning ? MansionSoundType.PlayerRun : MansionSoundType.PlayerWalk, source, radiusOverride);
        }

        public static void DoorSound(Vector3 position, bool isSlam, GameObject source = null, float radiusOverride = 0f)
        {
            Emit(position, isSlam ? MansionSoundType.DoorSlam : MansionSoundType.DoorOpen, source, radiusOverride);
        }

        public static void ObjectDrop(Vector3 position, GameObject source = null, float radiusOverride = 0f)
        {
            Emit(position, MansionSoundType.ObjectDrop, source, radiusOverride);
        }

        public static void PocketWatch(Vector3 position, GameObject source = null, float radiusOverride = 0f)
        {
            Emit(position, MansionSoundType.PocketWatch, source, radiusOverride);
        }

        public static int GetDefaultPriority(MansionSoundType type)
        {
            switch (type)
            {
                case MansionSoundType.PlayerWalk: return 1;
                case MansionSoundType.DoorOpen: return 2;
                case MansionSoundType.PlayerRun: return 3;
                case MansionSoundType.ObjectDrop: return 4;
                case MansionSoundType.PocketWatch: return 5;
                case MansionSoundType.DoorSlam: return 5;
                default: return 1;
            }
        }
    }

    /// <summary>
    /// Reusable component attachable to any prop, door, or trigger in MansionMap
    /// to emit PlayerFootstep, DoorSound, ObjectDrop, or PocketWatch events.
    /// </summary>
    public class MansionSoundEmitter : MonoBehaviour
    {
        [Header("Default Emission")]
        public MansionSoundType DefaultSoundType = MansionSoundType.ObjectDrop;
        [Min(0f)]
        [Tooltip("If > 0, overrides the Doctor's default hearing radius for this specific sound.")]
        public float RadiusOverride = 0f;

        [Header("Auto Emit On Physics Impact (ObjectDrop)")]
        public bool EmitOnCollision = false;
        [Min(0.1f)] public float MinImpactVelocity = 1.5f;
        [Min(0.05f)] public float ImpactCooldown = 0.6f;

        private float _lastEmitTime = -10f;

        public void EmitDefault()
        {
            MansionNoiseBus.Emit(transform.position, DefaultSoundType, gameObject, RadiusOverride);
        }

        public void PlayerFootstep(bool isRunning)
        {
            MansionNoiseBus.PlayerFootstep(transform.position, isRunning, gameObject, RadiusOverride);
        }

        public void DoorSound(bool isSlam)
        {
            MansionNoiseBus.DoorSound(transform.position, isSlam, gameObject, RadiusOverride);
        }

        public void ObjectDrop()
        {
            MansionNoiseBus.ObjectDrop(transform.position, gameObject, RadiusOverride);
        }

        public void PocketWatch()
        {
            MansionNoiseBus.PocketWatch(transform.position, gameObject, RadiusOverride);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!EmitOnCollision) return;
            if (Time.time - _lastEmitTime < ImpactCooldown) return;
            if (collision.relativeVelocity.magnitude < MinImpactVelocity) return;

            _lastEmitTime = Time.time;
            MansionNoiseBus.ObjectDrop(transform.position, gameObject, RadiusOverride);
        }
    }
}
