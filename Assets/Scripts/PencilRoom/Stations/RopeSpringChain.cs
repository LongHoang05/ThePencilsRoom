using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Independent procedural spring-bone chain for soft rope simulation (Bone -> Bone.001 -> Bone.002 -> ...):
    /// - Automatically discovers sequential child bones from top to bottom starting at rootBone
    /// - Keeps rootBone anchored to its parent (e.g. Hatch_BellClapper)
    /// - Updates child bone rotations in LateUpdate() with spring stiffness, damping, gravity pull, and maxBendAngle clamping
    /// </summary>
    public class RopeSpringChain : MonoBehaviour
    {
        [Header("Bone Chain Setup")]
        [Tooltip("Đốt xương gốc trên cùng bám theo cha (để trống sẽ tự quét xương con đầu tiên).")]
        [SerializeField] private Transform rootBone;
        [Tooltip("Tự động quét danh sách chuỗi xương con liên tiếp khi Awake.")]
        [SerializeField] private bool autoCollectChildBones = true;
        [SerializeField] private List<Transform> chainBones = new List<Transform>();

        [Header("Spring & Gravity Physics")]
        [Tooltip("Độ cứng đàn hồi kéo xương về hướng nghỉ tự nhiên (càng cao dây càng cứng).")]
        [SerializeField, Range(1f, 80f)] private float stiffness = 24f;
        [Tooltip("Độ tắt dần dao động (0..1, càng lớn càng nhanh đứng yên).")]
        [SerializeField, Range(0.05f, 0.98f)] private float damping = 0.84f;
        [Tooltip("Trọng số lực kéo trọng lực hướng xuống dưới (Vector3.down).")]
        [SerializeField, Range(0f, 3f)] private float gravityWeight = 1.25f;
        [Tooltip("Góc uốn cong tối đa (độ) của mỗi đốt xương so với tư thế nghỉ để tránh gãy lưới.")]
        [SerializeField, Range(5f, 75f)] private float maxBendAngle = 32f;

        private Vector3[] _tipWorldPos;
        private Vector3[] _tipWorldVel;
        private Quaternion[] _restLocalRots;
        private Vector3[] _boneLocalAxes;
        private float[] _boneLengths;
        private bool _initialized;

        public int BoneCount => chainBones != null ? chainBones.Count : 0;

        private void Awake()
        {
            if (autoCollectChildBones || chainBones.Count == 0)
                CollectBoneChain();
            InitializeSpringState();
        }

        [ContextMenu("Quét Chuỗi Xương Dây (Collect Bone Chain)")]
        public void CollectBoneChain()
        {
            chainBones.Clear();

            Transform cursor = rootBone;
            if (cursor == null)
            {
                // Auto-find first bone child named "Bone*" or first transform child
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform c = transform.GetChild(i);
                    if (c.name.IndexOf("Bone", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cursor = c;
                        break;
                    }
                }
                if (cursor == null && transform.childCount > 0)
                    cursor = transform.GetChild(0);
                rootBone = cursor;
            }

            while (cursor != null)
            {
                chainBones.Add(cursor);
                cursor = cursor.childCount > 0 ? cursor.GetChild(0) : null;
            }
        }

        private void InitializeSpringState()
        {
            int count = chainBones.Count;
            if (count == 0)
            {
                _initialized = false;
                return;
            }

            _tipWorldPos = new Vector3[count];
            _tipWorldVel = new Vector3[count];
            _restLocalRots = new Quaternion[count];
            _boneLocalAxes = new Vector3[count];
            _boneLengths = new float[count];

            for (int i = 0; i < count; i++)
            {
                Transform b = chainBones[i];
                if (b == null) continue;
                _restLocalRots[i] = b.localRotation;

                if (i + 1 < count && chainBones[i + 1] != null)
                {
                    Vector3 toNextLocal = b.InverseTransformPoint(chainBones[i + 1].position);
                    _boneLengths[i] = Mathf.Max(0.02f, Vector3.Distance(b.position, chainBones[i + 1].position));
                    _boneLocalAxes[i] = toNextLocal.sqrMagnitude > 0.00001f ? toNextLocal.normalized : Vector3.down;
                    _tipWorldPos[i] = chainBones[i + 1].position;
                }
                else
                {
                    _boneLengths[i] = i > 0 ? _boneLengths[i - 1] : 0.06f;
                    _boneLocalAxes[i] = i > 0 ? _boneLocalAxes[i - 1] : Vector3.down;
                    _tipWorldPos[i] = b.position + b.TransformDirection(_boneLocalAxes[i]) * _boneLengths[i];
                }
                _tipWorldVel[i] = Vector3.zero;
            }
            _initialized = true;
        }

        /// <summary>
        /// Truyền thêm xung lực quán tính (ví dụ khi người chơi giật dây hoặc chuông rung mạnh).
        /// </summary>
        public void AddImpulse(Vector3 worldImpulse)
        {
            if (!_initialized || _tipWorldVel == null) return;
            for (int i = 0; i < _tipWorldVel.Length; i++)
            {
                float weight = (i + 1f) / _tipWorldVel.Length; // Lower rope segments whip slightly more
                _tipWorldVel[i] += worldImpulse * weight;
            }
        }

        private void LateUpdate()
        {
            if (!_initialized || chainBones.Count < 2) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0.00001f) return;

            // Keep rootBone (index 0) anchored to parent; simulate child bones 0..N-1 rotation smoothly
            for (int i = 0; i < chainBones.Count; i++)
            {
                Transform bone = chainBones[i];
                if (bone == null || bone.parent == null) continue;

                // Restore rest pose first to compute world rest direction cleanly
                bone.localRotation = _restLocalRots[i];
                Vector3 restDirWorld = bone.TransformDirection(_boneLocalAxes[i]).normalized;
                Vector3 desiredDirWorld = (restDirWorld + Vector3.down * gravityWeight).normalized;
                Vector3 desiredTipWorld = bone.position + desiredDirWorld * _boneLengths[i];

                // Spring-damper integration on tip world position
                Vector3 force = (desiredTipWorld - _tipWorldPos[i]) * stiffness;
                _tipWorldVel[i] += force * dt;
                _tipWorldVel[i] *= Mathf.Pow(1f - damping, dt * 10f);
                _tipWorldPos[i] += _tipWorldVel[i] * dt;

                // Enforce constant segment length
                Vector3 simDirWorld = (_tipWorldPos[i] - bone.position);
                if (simDirWorld.sqrMagnitude < 0.00001f) simDirWorld = desiredDirWorld;
                simDirWorld.Normalize();
                _tipWorldPos[i] = bone.position + simDirWorld * _boneLengths[i];

                // Compute delta rotation from restDirWorld to simDirWorld and clamp to maxBendAngle
                Quaternion deltaRot = Quaternion.FromToRotation(restDirWorld, simDirWorld);
                deltaRot.ToAngleAxis(out float angleDeg, out Vector3 axis);
                if (angleDeg > 180f) angleDeg -= 360f;
                float clampedDeg = Mathf.Clamp(angleDeg, -maxBendAngle, maxBendAngle);
                if (axis.sqrMagnitude > 0.0001f && Mathf.Abs(clampedDeg) > 0.01f)
                {
                    bone.rotation = Quaternion.AngleAxis(clampedDeg, axis) * bone.rotation;
                }
            }
        }
    }
}
