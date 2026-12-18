using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Poses the rigged Mixamo basement character (SM_Basement_Son.glb) sitting hunched forward on the
    /// basement chair with elbows propped on his thighs and both hands flat side-by-side covering his face.
    /// Persists true bind-pose bone rotations so scene reloads and Play Mode transitions never double-apply rotations.
    /// </summary>
    [ExecuteAlways]
    public class BasementSonPoseController : MonoBehaviour
    {
        [Header("Bật/Tắt Tự Động Chỉnh Dáng (Bỏ tick nếu muốn tự xoay từng xương bằng tay)")]
        public bool EnableProceduralPose = true;

        [Header("Vị Trí Ngồi Trên Ghế")]
        [Range(0.45f, 0.95f)] public float SeatedHipY = 0.72f;
        [Range(-0.15f, 0.25f)] public float SeatedHipZ = 0.04f;

        [Header("Độ Cúi Lưng & Đầu (Độ)")]
        [Range(-10f, 35f)] public float PelvisForwardTilt = 8f;
        [Range(-10f, 45f)] public float SpineBend = 12f;
        [Range(-10f, 45f)] public float Spine1Bend = 12f;
        [Range(-10f, 45f)] public float Spine2Bend = 10f;
        [Range(-20f, 40f)] public float NeckBend = 4f;
        [Range(-20f, 45f)] public float HeadBend = 4f;

        [Header("Dáng Chân Trên Ghế (Độ)")]
        [Range(40f, 115f)] public float ThighLiftDeg = 82f;
        [Range(0f, 35f)] public float ThighSplayDeg = 12f;
        [Range(30f, 120f)] public float KneeBendDeg = 76f;
        [Range(-35f, 35f)] public float FootFlatDeg = 0f;

        [Header("Vị Trí Khuỷu Tay & Bàn Tay Che Mặt")]
        public Vector3 LeftElbowTargetLocal = new Vector3(-0.17f, 0.77f, 0.37f);
        public Vector3 RightElbowTargetLocal = new Vector3(0.17f, 0.77f, 0.37f);
        [Tooltip("Khoảng cách tay tới trước mặt (nhỏ = ép sát mặt hơn, lớn = xa mặt hơn)")]
        [Range(0.06f, 0.24f)] public float HandForwardFromHead = 0.122f;
        [Tooltip("Độ cao tay so với mặt (âm hơn = đưa tay LÊN CAO hơn về phía trán, dương = hạ xuống cằm)")]
        [Range(-0.14f, 0.12f)] public float HandDownFromHead = -0.042f;
        [Tooltip("Khoảng cách tách ngang giữa 2 bàn tay (lớn hơn = tách xa nhau hơn)")]
        [Range(0.02f, 0.14f)] public float HandSideSeparation = 0.052f;
        [Tooltip("Độ nghiêng đầu ngón tay áp sát lên trán")]
        [Range(0.0f, 0.75f)] public float HandTiltTowardForehead = 0.38f;
        [Tooltip("Độ khum hai lòng bàn tay ôm vào hai má")]
        [Range(0.0f, 0.55f)] public float HandInwardCup = 0.18f;

        [Header("Thở & Run Nhẹ Khi Play")]
        public bool EnableBreathingAndTremble = true;

        // Serialized true bind pose (captured once on the untouched GLB prefab -> prevents double-bending on scene reload / Play!)
        [SerializeField, HideInInspector] private bool _hasSavedBind;
        [SerializeField, HideInInspector] private Vector3 _bindHipsLocalPos;
        [SerializeField, HideInInspector] private List<Transform> _savedBindBones = new List<Transform>();
        [SerializeField, HideInInspector] private List<Quaternion> _savedBindRots = new List<Quaternion>();

        private Transform _hips;
        private Transform _spine, _spine1, _spine2, _neck, _head;
        private Transform _leftUpLeg, _leftLeg, _leftFoot;
        private Transform _rightUpLeg, _rightLeg, _rightFoot;
        private Transform _leftShoulder, _leftArm, _leftForeArm, _leftHand;
        private Transform _rightShoulder, _rightArm, _rightForeArm, _rightHand;

        private void OnEnable()
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.enabled = false;
            ResolveBones();
            if (!_hasSavedBind)
                CaptureBindPoseFromCurrentBones();
            ApplySlumpedPose(0f, false);
        }

        private void OnValidate()
        {
            if (EnableProceduralPose && _hasSavedBind)
                ApplySlumpedPose(0f, false);
        }

        private void LateUpdate()
        {
            if (!EnableProceduralPose) return;
            if (_hips == null) ResolveBones();
            if (!_hasSavedBind || _hips == null) return;

            float t = Application.isPlaying && EnableBreathingAndTremble ? Time.time : 0f;
            bool unlocked = Application.isPlaying && PencilRoomGameManager.Instance != null && PencilRoomGameManager.Instance.HasUnlockedSonChains;
            ApplySlumpedPose(t, unlocked);
        }

        public void ResolveAndCaptureBind()
        {
            ResolveBones();
            if (!_hasSavedBind)
                CaptureBindPoseFromCurrentBones();
        }

        private void ResolveBones()
        {
            _hips = FindBone("mixamorig:Hips");
            _spine = FindBone("mixamorig:Spine");
            _spine1 = FindBone("mixamorig:Spine1");
            _spine2 = FindBone("mixamorig:Spine2");
            _neck = FindBone("mixamorig:Neck");
            _head = FindBone("mixamorig:Head");

            _leftUpLeg = FindBone("mixamorig:LeftUpLeg");
            _leftLeg = FindBone("mixamorig:LeftLeg");
            _leftFoot = FindBone("mixamorig:LeftFoot");

            _rightUpLeg = FindBone("mixamorig:RightUpLeg");
            _rightLeg = FindBone("mixamorig:RightLeg");
            _rightFoot = FindBone("mixamorig:RightFoot");

            _leftShoulder = FindBone("mixamorig:LeftShoulder");
            _leftArm = FindBone("mixamorig:LeftArm");
            _leftForeArm = FindBone("mixamorig:LeftForeArm");
            _leftHand = FindBone("mixamorig:LeftHand");

            _rightShoulder = FindBone("mixamorig:RightShoulder");
            _rightArm = FindBone("mixamorig:RightArm");
            _rightForeArm = FindBone("mixamorig:RightForeArm");
            _rightHand = FindBone("mixamorig:RightHand");
        }

        public void CaptureBindPoseFromCurrentBones()
        {
            ResolveBones();
            if (_hips == null) return;

            _savedBindBones.Clear();
            _savedBindRots.Clear();
            foreach (Transform tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr == transform) continue;
                _savedBindBones.Add(tr);
                _savedBindRots.Add(tr.localRotation);
            }
            _bindHipsLocalPos = _hips.localPosition;
            _hasSavedBind = true;
        }

        private Transform FindBone(string exactName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == exactName) return t;
            return null;
        }

        private void ResetToBind()
        {
            int count = Mathf.Min(_savedBindBones.Count, _savedBindRots.Count);
            for (int i = 0; i < count; i++)
            {
                if (_savedBindBones[i] != null)
                    _savedBindBones[i].localRotation = _savedBindRots[i];
            }
            if (_hips != null) _hips.localPosition = _bindHipsLocalPos;
        }

        private void RotateBoneAroundRootAxis(Transform bone, Vector3 rootAxis, float angleDeg)
        {
            if (bone == null || Mathf.Abs(angleDeg) < 0.001f) return;
            Vector3 worldAxis = transform.TransformDirection(rootAxis.normalized);
            bone.rotation = Quaternion.AngleAxis(angleDeg, worldAxis) * bone.rotation;
        }

        private void AimLimbTowards(Transform bone, Transform childJoint, Vector3 targetLocalPos)
        {
            if (bone == null || childJoint == null) return;
            Vector3 boneLocal = transform.InverseTransformPoint(bone.position);
            Vector3 curChildLocal = transform.InverseTransformPoint(childJoint.position);
            Vector3 curDir = (curChildLocal - boneLocal).normalized;
            Vector3 desiredDir = (targetLocalPos - boneLocal).normalized;
            if (curDir.sqrMagnitude < 0.0001f || desiredDir.sqrMagnitude < 0.0001f) return;

            Quaternion deltaLocal = Quaternion.FromToRotation(curDir, desiredDir);
            Vector3 worldAxis;
            float angle;
            deltaLocal.ToAngleAxis(out angle, out worldAxis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.01f && worldAxis.sqrMagnitude > 0.0001f)
            {
                Vector3 wAxis = transform.TransformDirection(worldAxis.normalized);
                bone.rotation = Quaternion.AngleAxis(angle, wAxis) * bone.rotation;
            }
        }

        public void ApplySlumpedPose(float timeSec, bool chainsUnlocked)
        {
            if (_hips == null) ResolveBones();
            if (!_hasSavedBind || _hips == null) return;

            ResetToBind();

            float breath = timeSec > 0f ? Mathf.Sin(timeSec * 1.65f) : 0f;
            float shiverAmp = (timeSec > 0f && !chainsUnlocked) ? 1f : 0.15f;
            float shiver = timeSec > 0f ? (Mathf.Sin(timeSec * 17f) * 0.55f + Mathf.Sin(timeSec * 29f) * 0.35f) * shiverAmp : 0f;

            // 1. Drop hips squarely onto the wooden chair seat and tilt pelvis slightly forward
            _hips.localPosition = new Vector3(_bindHipsLocalPos.x, SeatedHipY, SeatedHipZ);
            RotateBoneAroundRootAxis(_hips, Vector3.right, PelvisForwardTilt);

            // 2. Legs: thighs forward & slightly splayed over seat edge, shins nearly vertical to floor, feet flat!
            if (_leftUpLeg != null)
            {
                RotateBoneAroundRootAxis(_leftUpLeg, Vector3.right, -(ThighLiftDeg + PelvisForwardTilt));
                RotateBoneAroundRootAxis(_leftUpLeg, Vector3.up, -ThighSplayDeg);
                RotateBoneAroundRootAxis(_leftUpLeg, Vector3.forward, -4f);
            }
            if (_leftLeg != null)
            {
                RotateBoneAroundRootAxis(_leftLeg, Vector3.right, KneeBendDeg);
            }
            if (_leftFoot != null)
            {
                RotateBoneAroundRootAxis(_leftFoot, Vector3.right, FootFlatDeg);
                RotateBoneAroundRootAxis(_leftFoot, Vector3.up, -10f);
            }

            if (_rightUpLeg != null)
            {
                RotateBoneAroundRootAxis(_rightUpLeg, Vector3.right, -(ThighLiftDeg + PelvisForwardTilt));
                RotateBoneAroundRootAxis(_rightUpLeg, Vector3.up, ThighSplayDeg);
                RotateBoneAroundRootAxis(_rightUpLeg, Vector3.forward, 4f);
            }
            if (_rightLeg != null)
            {
                RotateBoneAroundRootAxis(_rightLeg, Vector3.right, KneeBendDeg);
            }
            if (_rightFoot != null)
            {
                RotateBoneAroundRootAxis(_rightFoot, Vector3.right, FootFlatDeg);
                RotateBoneAroundRootAxis(_rightFoot, Vector3.up, 12f);
            }

            // 3. Torso & Head: hunched forward on chair, head bowed so face angles forward-down into both palms
            RotateBoneAroundRootAxis(_spine, Vector3.right, SpineBend + breath * 1.0f);
            RotateBoneAroundRootAxis(_spine1, Vector3.right, Spine1Bend + breath * 1.2f);
            RotateBoneAroundRootAxis(_spine2, Vector3.right, Spine2Bend + breath * 1.0f);
            RotateBoneAroundRootAxis(_neck, Vector3.right, NeckBend + shiver * 0.5f);
            RotateBoneAroundRootAxis(_head, Vector3.right, HeadBend + breath * 1.1f);
            RotateBoneAroundRootAxis(_head, Vector3.up, shiver * 0.8f);

            // 4. Roll shoulders gently forward & prop elbows onto thighs
            if (_leftShoulder != null)
            {
                RotateBoneAroundRootAxis(_leftShoulder, Vector3.up, 14f);
                RotateBoneAroundRootAxis(_leftShoulder, Vector3.forward, 6f);
            }
            if (_rightShoulder != null)
            {
                RotateBoneAroundRootAxis(_rightShoulder, Vector3.up, -14f);
                RotateBoneAroundRootAxis(_rightShoulder, Vector3.forward, -6f);
            }

            Vector3 shivOff = new Vector3(shiver * 0.003f, breath * 0.004f, 0f);
            AimLimbTowards(_leftArm, _leftForeArm, LeftElbowTargetLocal + shivOff);
            AimLimbTowards(_rightArm, _rightForeArm, RightElbowTargetLocal - shivOff);

            // 5. Place both wrists cleanly side-by-side in front of the cheeks/eyes (zero hand-to-hand overlap!)
            if (_head != null)
            {
                Vector3 headLocal = transform.InverseTransformPoint(_head.position);
                Vector3 headFwd = transform.InverseTransformDirection(_head.forward).normalized;
                Vector3 headUp = transform.InverseTransformDirection(_head.up).normalized;
                Vector3 headRight = transform.InverseTransformDirection(_head.right).normalized;

                Vector3 leftWristTarget = headLocal + headFwd * HandForwardFromHead - headUp * HandDownFromHead - headRight * HandSideSeparation;
                Vector3 rightWristTarget = headLocal + headFwd * HandForwardFromHead - headUp * HandDownFromHead + headRight * HandSideSeparation;

                AimLimbTowards(_leftForeArm, _leftHand, leftWristTarget);
                AimLimbTowards(_rightForeArm, _rightHand, rightWristTarget);

                // Orient both palms flat over eyes/cheeks (hand.forward = palm normal -> -headFwd; hand.up = fingers -> +headUp!)
                Vector3 worldHeadFwd = _head.forward.normalized;
                Vector3 worldHeadUp = _head.up.normalized;
                Vector3 worldHeadRight = _head.right.normalized;

                if (_leftHand != null)
                {
                    Vector3 palmL = (-worldHeadFwd - worldHeadUp * HandTiltTowardForehead + worldHeadRight * HandInwardCup).normalized;
                    Vector3 fingerL = (worldHeadUp - worldHeadFwd * HandTiltTowardForehead + worldHeadRight * (HandInwardCup * 0.65f)).normalized;
                    _leftHand.rotation = Quaternion.LookRotation(palmL, fingerL);
                }
                if (_rightHand != null)
                {
                    Vector3 palmR = (-worldHeadFwd - worldHeadUp * HandTiltTowardForehead - worldHeadRight * HandInwardCup).normalized;
                    Vector3 fingerR = (worldHeadUp - worldHeadFwd * HandTiltTowardForehead - worldHeadRight * (HandInwardCup * 0.65f)).normalized;
                    _rightHand.rotation = Quaternion.LookRotation(palmR, fingerR);
                }
            }
        }
    }
}
