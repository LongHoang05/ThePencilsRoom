using System;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Drives the Doctor's Animator (Idle, Walking, Running, RunFast) plus procedural LateUpdate bone layers:
    /// - Realistic head look-around during Patrol / Search / Investigate / CheckHiding
    /// - Right-hand finger grip around the WPS1 sword hilt
    /// - Menacing sword-ready chase posture
    /// - 4-Phase Impale / Pierce-Through Sword Stab when catching the player:
    ///   Phase 1: Wind-up & aim blade tip straight at player's chest
    ///   Phase 2: Violent forward lunge — blade physically plunges THROUGH the player's chest
    ///   Phase 3: Impale hold & blade twist inside the player's torso
    ///   Phase 4: Brutal blade pull-out back to Doctor's side
    /// </summary>
    public class DoctorAnimationDriver : MonoBehaviour
    {
        [Header("Animator & Rig References")]
        public Animator ModelAnimator;
        public Transform HeadBone;
        public Transform NeckBone;
        public Transform SpineUpperBone;
        public Transform RightShoulderBone;
        public Transform RightArmBone;
        public Transform RightForeArmBone;
        public Transform RightHandBone;
        public Transform SwordGripSocket;

        [Header("Locomotion Thresholds")]
        public float WalkSpeedThreshold = 0.15f;
        public float RunSpeedThreshold = 2.85f;
        public float FastRunSpeedThreshold = 4.1f;

        [Header("Procedural Look-Around")]
        public float HeadTurnSmooth = 5.5f;
        [Range(0f, 75f)] public float MaxHeadYawDeg = 55f;

        [Header("Procedural Impale Stab Sequence")]
        public float StabWindupDuration = 0.28f;
        public float StabPierceDuration = 0.16f;
        public float StabImpaleHoldDuration = 0.68f;
        public float StabPulloutDuration = 0.26f;
        [Tooltip("How far forward the Doctor lunges his body during the stab.")]
        public float BodyLungeDistance = 0.44f;

        /// <summary>Fired at exact moment the blade pierces into the player's chest.</summary>
        public event Action OnStabImpact;
        /// <summary>Fired when the Doctor yanks the blade back out of the player's chest.</summary>
        public event Action OnStabPullout;

        public bool IsPlayingCatch => _playingCatch;
        public Vector3 CurrentBladeEntryPoint => _stabTargetWorldPos;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int HashIsFastRunning = Animator.StringToHash("IsFastRunning");
        private static readonly int HashCatch = Animator.StringToHash("Catch");
        private static readonly int HashStateId = Animator.StringToHash("StateId");

        private float _currentHeadYaw;
        private float _targetHeadYaw;
        private float _currentHeadPitch;
        private float _targetHeadPitch;

        private bool _playingCatch;
        private bool _impactFired;
        private bool _pulloutFired;
        private float _catchTimer;
        private bool _isHoldingSwordReady;

        private Transform _stabTargetTransform;
        private Vector3 _stabTargetWorldPos;
        private Transform[] _rightFingerCurlBones;
        private Vector3 _baseModelLocalPos;
        private Vector3 _baseSwordSocketLocalPos;
        private Quaternion _baseSwordSocketLocalRot;
        private bool _cachedBaseTransforms;

        private void Awake()
        {
            AutoResolveBones();
        }

        public void AutoResolveBones()
        {
            if (ModelAnimator == null)
                ModelAnimator = GetComponentInChildren<Animator>();

            if (HeadBone == null) HeadBone = FindDeepChild(transform, "Head");
            if (NeckBone == null) NeckBone = FindDeepChild(transform, "neck");
            if (SpineUpperBone == null) SpineUpperBone = FindDeepChild(transform, "Spine02");
            if (RightShoulderBone == null) RightShoulderBone = FindDeepChild(transform, "RightShoulder");
            if (RightArmBone == null) RightArmBone = FindDeepChild(transform, "RightArm");
            if (RightForeArmBone == null) RightForeArmBone = FindDeepChild(transform, "RightForeArm");
            if (RightHandBone == null) RightHandBone = FindDeepChild(transform, "RightHand");
            if (SwordGripSocket == null) SwordGripSocket = FindDeepChild(transform, "SwordGripSocket");

            if (!_cachedBaseTransforms)
            {
                if (ModelAnimator != null)
                    _baseModelLocalPos = ModelAnimator.transform.localPosition;
                if (SwordGripSocket != null)
                {
                    _baseSwordSocketLocalPos = SwordGripSocket.localPosition;
                    _baseSwordSocketLocalRot = SwordGripSocket.localRotation;
                }
                _cachedBaseTransforms = true;
            }

            var fingerNames = new[]
            {
                "RightHandIndex1", "RightHandIndex2", "RightHandIndex3",
                "RightHandMiddle1", "RightHandMiddle2", "RightHandMiddle3",
                "RightHandRing1", "RightHandRing2", "RightHandRing3",
                "RightHandPinky1", "RightHandPinky2", "RightHandPinky3"
            };
            _rightFingerCurlBones = new Transform[fingerNames.Length];
            for (int i = 0; i < fingerNames.Length; i++)
                _rightFingerCurlBones[i] = FindDeepChild(transform, fingerNames[i]);
        }

        public void UpdateLocomotion(float horizontalSpeed, DoctorAIState state)
        {
            _isHoldingSwordReady = state == DoctorAIState.Chase || state == DoctorAIState.Suspicious;

            if (ModelAnimator == null || ModelAnimator.runtimeAnimatorController == null)
                return;

            bool isRunning = horizontalSpeed >= RunSpeedThreshold;
            bool isFast = horizontalSpeed >= FastRunSpeedThreshold || (state == DoctorAIState.Chase && horizontalSpeed > WalkSpeedThreshold);

            ModelAnimator.SetFloat(HashSpeed, horizontalSpeed, 0.1f, Time.deltaTime);
            ModelAnimator.SetBool(HashIsRunning, isRunning);
            ModelAnimator.SetBool(HashIsFastRunning, isFast);
            ModelAnimator.SetInteger(HashStateId, (int)state);
        }

        public void SetLookYawTarget(float yawDeg, float pitchDeg = 0f)
        {
            _targetHeadYaw = Mathf.Clamp(yawDeg, -MaxHeadYawDeg, MaxHeadYawDeg);
            _targetHeadPitch = Mathf.Clamp(pitchDeg, -25f, 25f);
        }

        public void SetLookAtWorldPoint(Vector3 worldPoint)
        {
            Vector3 refOrigin = HeadBone != null ? HeadBone.position : (transform.position + Vector3.up * 1.62f);
            Vector3 localDir = transform.InverseTransformDirection((worldPoint - refOrigin).normalized);
            float yaw = Mathf.Atan2(localDir.x, Mathf.Max(0.05f, localDir.z)) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(localDir.y, -0.8f, 0.8f)) * Mathf.Rad2Deg;
            SetLookYawTarget(yaw, pitch);
        }

        public void ClearLookTarget()
        {
            _targetHeadYaw = 0f;
            _targetHeadPitch = 0f;
        }

        public void TriggerCatchAnimation(Transform victimTransform = null)
        {
            _playingCatch = true;
            _impactFired = false;
            _pulloutFired = false;
            _catchTimer = 0f;
            _stabTargetTransform = victimTransform;
            _stabTargetWorldPos = ResolveVictimChestPos();

            if (ModelAnimator != null && ModelAnimator.runtimeAnimatorController != null)
                ModelAnimator.SetTrigger(HashCatch);
        }

        public void ResetCatchAnimation()
        {
            _playingCatch = false;
            _impactFired = false;
            _pulloutFired = false;
            _catchTimer = 0f;
            _stabTargetTransform = null;

            if (_cachedBaseTransforms)
            {
                if (ModelAnimator != null)
                    ModelAnimator.transform.localPosition = _baseModelLocalPos;
                if (SwordGripSocket != null)
                {
                    SwordGripSocket.localPosition = _baseSwordSocketLocalPos;
                    SwordGripSocket.localRotation = _baseSwordSocketLocalRot;
                }
            }
        }

        private Vector3 ResolveVictimChestPos()
        {
            if (_stabTargetTransform != null)
            {
                // Player CharacterController center is at transform.position (waist/chest), camera ~+0.72m.
                // Chest stab entry is right around +0.34m above transform.position (~0.38m below eye level).
                return _stabTargetTransform.position + Vector3.up * 0.34f;
            }
            return transform.position + transform.forward * 1.0f + Vector3.up * 1.25f;
        }

        private void LateUpdate()
        {
            _currentHeadYaw = Mathf.Lerp(_currentHeadYaw, _targetHeadYaw, Time.deltaTime * HeadTurnSmooth);
            _currentHeadPitch = Mathf.Lerp(_currentHeadPitch, _targetHeadPitch, Time.deltaTime * HeadTurnSmooth);

            // Apply procedural head & neck look-around after Animator evaluation
            if (Mathf.Abs(_currentHeadYaw) > 0.1f || Mathf.Abs(_currentHeadPitch) > 0.1f)
            {
                if (NeckBone != null)
                    NeckBone.localRotation = NeckBone.localRotation * Quaternion.Euler(_currentHeadPitch * 0.35f, _currentHeadYaw * 0.35f, 0f);
                if (HeadBone != null)
                    HeadBone.localRotation = HeadBone.localRotation * Quaternion.Euler(_currentHeadPitch * 0.65f, _currentHeadYaw * 0.65f, 0f);
            }

            // Curl right-hand fingers naturally around the WPS1 sword hilt
            if (_rightFingerCurlBones != null)
            {
                Quaternion curl = Quaternion.Euler(0f, 0f, 38f);
                for (int i = 0; i < _rightFingerCurlBones.Length; i++)
                {
                    if (_rightFingerCurlBones[i] != null)
                        _rightFingerCurlBones[i].localRotation = _rightFingerCurlBones[i].localRotation * curl;
                }
            }

            // Procedural sword-ready pose while chasing/suspicious
            if (_isHoldingSwordReady && !_playingCatch)
            {
                if (RightArmBone != null)
                    RightArmBone.localRotation = RightArmBone.localRotation * Quaternion.Euler(-16f, 0f, -8f);
                if (RightForeArmBone != null)
                    RightForeArmBone.localRotation = RightForeArmBone.localRotation * Quaternion.Euler(-20f, 0f, 0f);
            }

            if (_playingCatch)
                ApplyImpaleStabPose(Time.deltaTime);
        }

        private void ApplyImpaleStabPose(float dt)
        {
            _catchTimer += dt;
            if (_stabTargetTransform != null)
                _stabTargetWorldPos = ResolveVictimChestPos();

            float t1 = StabWindupDuration;
            float t2 = t1 + StabPierceDuration;
            float t3 = t2 + StabImpaleHoldDuration;
            float t4 = t3 + StabPulloutDuration;

            // Fire Impact event right as blade enters player's chest (~55% into thrust)
            float tImpact = t1 + StabPierceDuration * 0.50f;
            if (!_impactFired && _catchTimer >= tImpact)
            {
                _impactFired = true;
                OnStabImpact?.Invoke();
            }

            // Fire Pullout event right as Doctor yanks the blade back out of the player's chest
            if (!_pulloutFired && _catchTimer >= t3 + 0.04f)
            {
                _pulloutFired = true;
                OnStabPullout?.Invoke();
            }

            float lungeAmount;       // 0 = standing, 1 = lunged forward
            float thrustDepth;       // -0.18 = pulled back, +0.44 = blade buried deep through chest!
            float bladeRollTwistDeg; // twist inside chest
            float spinePitch, spineYaw;
            float armPitch, armYaw, armRoll, forearmBend;
            float aimBlend;          // 0..1 how tightly sword aims dead-straight at victim's chest

            if (_catchTimer < t1)
            {
                // Phase 1: Wind-up — draw sword back beside ribs, point tip dead-straight at player's chest
                float u = SmoothEaseOut(_catchTimer / Mathf.Max(0.05f, StabWindupDuration));
                lungeAmount = Mathf.Lerp(0f, -0.08f, u);
                thrustDepth = Mathf.Lerp(0f, -0.18f, u);
                bladeRollTwistDeg = 0f;
                spinePitch = Mathf.Lerp(0f, -8f, u);
                spineYaw = Mathf.Lerp(0f, 26f, u);
                armPitch = Mathf.Lerp(0f, 22f, u);
                armYaw = Mathf.Lerp(0f, 26f, u);
                armRoll = Mathf.Lerp(0f, -15f, u);
                forearmBend = Mathf.Lerp(0f, -68f, u);
                aimBlend = u;
            }
            else if (_catchTimer < t2)
            {
                // Phase 2: Violent forward lunge & straight pierce THROUGH the player's chest!
                float u = SmoothEaseInOut((_catchTimer - t1) / Mathf.Max(0.05f, StabPierceDuration));
                lungeAmount = Mathf.Lerp(-0.08f, 1.0f, u);
                thrustDepth = Mathf.Lerp(-0.18f, 0.44f, u);
                bladeRollTwistDeg = Mathf.Lerp(0f, 8f, u);
                spinePitch = Mathf.Lerp(-8f, 18f, u);
                spineYaw = Mathf.Lerp(26f, -24f, u);
                armPitch = Mathf.Lerp(22f, -62f, u);
                armYaw = Mathf.Lerp(26f, -14f, u);
                armRoll = Mathf.Lerp(-15f, 10f, u);
                forearmBend = Mathf.Lerp(-68f, -4f, u);
                aimBlend = 1f;
            }
            else if (_catchTimer < t3)
            {
                // Phase 3: Hold impaled deep inside player's chest & slowly twist the blade!
                float u = (_catchTimer - t2) / Mathf.Max(0.05f, StabImpaleHoldDuration);
                lungeAmount = 1.0f;
                thrustDepth = 0.44f + Mathf.Sin(u * Mathf.PI) * 0.06f; // push slightly deeper mid-hold!
                bladeRollTwistDeg = 8f + Mathf.Sin(u * Mathf.PI * 2.2f) * 18f;
                spinePitch = 18f;
                spineYaw = -24f;
                armPitch = -62f;
                armYaw = -14f;
                armRoll = 10f;
                forearmBend = -4f;
                aimBlend = 1f;
            }
            else if (_catchTimer < t4)
            {
                // Phase 4: Brutally yank the sword straight back out of the player's chest!
                float u = SmoothEaseInOut((_catchTimer - t3) / Mathf.Max(0.05f, StabPulloutDuration));
                lungeAmount = Mathf.Lerp(1.0f, 0.18f, u);
                thrustDepth = Mathf.Lerp(0.44f, -0.05f, u);
                bladeRollTwistDeg = Mathf.Lerp(8f, 0f, u);
                spinePitch = Mathf.Lerp(18f, 4f, u);
                spineYaw = Mathf.Lerp(-24f, 6f, u);
                armPitch = Mathf.Lerp(-62f, -18f, u);
                armYaw = Mathf.Lerp(-14f, 4f, u);
                armRoll = Mathf.Lerp(10f, 0f, u);
                forearmBend = Mathf.Lerp(-4f, -24f, u);
                aimBlend = Mathf.Lerp(1f, 0.45f, u);
            }
            else
            {
                // Post-pullout cold stance staring down at the fallen player
                lungeAmount = 0.18f;
                thrustDepth = -0.05f;
                bladeRollTwistDeg = 0f;
                spinePitch = 8f;
                spineYaw = 6f;
                armPitch = -18f;
                armYaw = 4f;
                armRoll = 0f;
                forearmBend = -24f;
                aimBlend = 0.35f;
            }

            // 1. Apply forward body lunge on DoctorModel child (keeps NavMeshAgent root clean!)
            if (ModelAnimator != null)
                ModelAnimator.transform.localPosition = _baseModelLocalPos + Vector3.forward * (lungeAmount * BodyLungeDistance);

            // 2. Apply upper body & right arm thrust rotations
            if (SpineUpperBone != null)
                SpineUpperBone.localRotation = SpineUpperBone.localRotation * Quaternion.Euler(spinePitch, spineYaw, 0f);
            if (RightShoulderBone != null)
                RightShoulderBone.localRotation = RightShoulderBone.localRotation * Quaternion.Euler(0f, spineYaw * 0.35f, 0f);
            if (RightArmBone != null)
                RightArmBone.localRotation = RightArmBone.localRotation * Quaternion.Euler(armPitch, armYaw, armRoll);
            if (RightForeArmBone != null)
                RightForeArmBone.localRotation = RightForeArmBone.localRotation * Quaternion.Euler(forearmBend, 0f, 0f);

            // 3. Aim WPS1 sword dead-straight into the victim's chest and plunge it physically THROUGH the body!
            // (WPS1 blade points along SwordGripSocket's local -X axis!)
            if (SwordGripSocket != null && RightHandBone != null && _cachedBaseTransforms)
            {
                // Restore base local position first so we compute world aim from the actual hand position
                SwordGripSocket.localPosition = _baseSwordSocketLocalPos;
                SwordGripSocket.localRotation = _baseSwordSocketLocalRot;

                Vector3 handWorldPos = SwordGripSocket.position;
                Vector3 toChest = _stabTargetWorldPos - handWorldPos;
                if (toChest.sqrMagnitude > 0.0004f)
                {
                    Vector3 aimDir = toChest.normalized;
                    Vector3 fwdAxis = Vector3.Cross(-aimDir, Vector3.up);
                    if (fwdAxis.sqrMagnitude < 0.001f) fwdAxis = Vector3.right;
                    Quaternion exactAimWorldRot = Quaternion.LookRotation(fwdAxis.normalized, Vector3.up);
                    // Twist around the blade axis (local X) while impaled!
                    exactAimWorldRot = exactAimWorldRot * Quaternion.Euler(bladeRollTwistDeg, 0f, 0f);

                    SwordGripSocket.rotation = Quaternion.Slerp(SwordGripSocket.rotation, exactAimWorldRot, aimBlend);
                    // Slide hilt forward along the exact thrust line so the 0.96m blade plunges deeply through the player's chest!
                    SwordGripSocket.position = handWorldPos + aimDir * thrustDepth;
                }
            }
        }

        private static float SmoothEaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        private static float SmoothEaseInOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform found = FindDeepChild(c, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
