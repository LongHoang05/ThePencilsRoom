using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Interactive breakable porcelain prop (Teapot, Teacup, Plate) for MansionMap.
    /// - Sit 100% stable (kinematic) on China Cabinet shelves until picked up with [E].
    /// - While held: [Q] or [E] drops gently, [G] or Left Mouse Button throws & shatters.
    /// - Shattering spawns matching ceramic shards, plays a crisp procedural porcelain crash sound,
    ///   emits MansionNoiseBus.ObjectDrop so DoctorAIController hears and investigates the crash,
    ///   and cleanly reveals any secret item hidden inside (HiddenSceneObject and/or HiddenPrefabToSpawn).
    /// </summary>
    public class MansionBreakableProp : MonoBehaviour, IMansionInteractable
    {
        public static MansionBreakableProp ActiveHeldProp { get; private set; }

        [Header("Thông Tin Đồ Sứ (Porcelain Info)")]
        public string PropName = "Đồ Sứ Cổ";
        [Tooltip("Tùy chọn: Mã vật phẩm giải đố (vd: 'ClockBrassWeight') nếu món đồ cầm tay này có thể lắp vào cơ quan giải đố.")]
        public string PuzzleItemId = "";
        [Tooltip("Vị trí món đồ khi cầm trên tay (theo tọa độ camera góc nhìn thứ nhất).")]
        public Vector3 HoldLocalOffset = new Vector3(0.22f, -0.17f, 0.56f);
        public Vector3 HoldLocalEuler = new Vector3(5f, -18f, 0f);
        public float HoldFollowSpeed = 18f;
        [Tooltip("Khoảng cách tối đa có thể đặt nhẹ đồ sứ xuống bàn, kệ tủ hoặc sàn nhà.")]
        public float MaxPlaceDistance = 1.95f;

        [Header("Rơi Vỡ & Vật Lý (Physics & Shatter)")]
        [Tooltip("Bật cho đồ sứ/thủy tinh (rơi mạnh sẽ vỡ). Tắt cho đồ kim loại như dao, nĩa, thìa bạc (ném kêu leng keng thu hút Giáo sư mà không vỡ!).")]
        public bool CanBreak = true;
        [Tooltip("Phát âm thanh kim loại leng keng thay vì tiếng sứ (dành cho dao, nĩa, thìa bạc).")]
        public bool UseMetallicSound = false;
        [Tooltip("Lực ném khi bấm [G] hoặc Chuột trái.")]
        public float ThrowSpeed = 5.4f;
        [Tooltip("Lực thả nhẹ khi bấm [Q] hoặc [E].")]
        public float DropGentleSpeed = 0.55f;
        [Tooltip("Tốc độ va chạm tối thiểu (m/s) để vỡ tan. Thả từ độ cao đứng (~1.4m) đạt ~5.2 m/s sẽ vỡ; đặt nhẹ sát mặt bàn (< 18cm) giữ nguyên vẹn.")]
        public float BreakImpactSpeed = 1.95f;
        [Tooltip("Bán kính âm thanh vỡ mà Giáo sư có thể nghe thấy.")]
        public float BreakNoiseRadius = 16.5f;
        [Range(4, 18)]
        public int ShardCount = 10;
        public float ShardLifetime = 12f;
        public Color FallbackShardColor = new Color(0.86f, 0.83f, 0.76f, 1f);

        [Header("Giấu Đồ Bí Mật Bên Trong (Hidden Item)")]
        [Tooltip("Kéo một GameObject có sẵn trong Scene vào đây (vd: Chìa khóa, Tài liệu, Vật phẩm). Nó sẽ TỰ ĐỘNG ẨN khi vào game và hiện ra ngay tại chỗ vỡ!")]
        public GameObject HiddenSceneObject;
        [Tooltip("(Tùy chọn) Kéo một Prefab vào đây để tự sinh ra khi món đồ sứ này bị vỡ.")]
        public GameObject HiddenPrefabToSpawn;
        [Tooltip("Tắt (mặc định): bắt buộc làm rơi / ném vỡ mới lộ đồ. Bật: chỉ cần nhặt lên là lộ đồ ngay.")]
        public bool RevealOnPickup = false;
        [Tooltip("Phát tiếng lách cách khe khẽ + gợi ý khi người chơi nhặt món đồ có giấu vật bên trong.")]
        public bool PlayRattleHintWhenHidden = true;
        public string HiddenRevealToast = "Có vật gì đó rơi ra từ đống mảnh sứ vỡ!";
        public string RattleHintToast = "Nghe có tiếng lách cách bên trong... (Thả rơi [Q]/[E] hoặc ném vỡ [G]/Chuột trái)";

        public bool HasHiddenItem => HiddenSceneObject != null || HiddenPrefabToSpawn != null;
        public bool IsBroken => _isBroken;
        public bool IsHeld => _isHeld;

        private Rigidbody _rb;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private MansionTestPlayer _holder;
        private bool _isHeld;
        private bool _isBroken;
        private bool _armedForBreak;
        private bool _hiddenRevealed;
        private float _lastClinkTime = -5f;

        // Smooth tactile placement glide state
        private bool _isPlacingGlide;
        private float _placeGlideT;
        private Vector3 _placeStartPos;
        private Quaternion _placeStartRot;
        private Vector3 _placeTargetPos;
        private Quaternion _placeTargetRot;
        private const float PlaceGlideDuration = 0.11f;

        // First-person held hand sway inertia (gives tactile weight & drives realistic wine sloshing + hidden key rattle!)
        private float _lastCamYaw;
        private float _lastCamPitch;
        private Vector3 _lastCamPos;
        private float _swayRoll;
        private float _swayPitch;
        private float _bobPhase;
        private bool _hasHoldSample;
        private float _lastShakeRattleTime = -5f;
        private float _rattleVisualJolt;
        private bool _shownShakeToast;
        private AudioSource _heldAudioSource;

        private static AudioClip _sharedShatterClip;
        private static AudioClip _sharedClinkClip;
        private static AudioClip[] _sharedRattleClips;
        private static AudioClip _sharedMetalClangClip;
        private static BoxCollider _syncedTableCollider;

        private void Awake()
        {
            SyncDiningTableColliderToTablecloth();

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = true;
            _rb.mass = 0.65f;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);

            // Auto-hide any secret scene object assigned inside this porcelain prop until broken!
            if (HiddenSceneObject != null && !_hiddenRevealed)
                HiddenSceneObject.SetActive(false);
        }

        /// <summary>
        /// Aligns the Dining Table's BoxCollider top height with the draped Tablecloth's actual top surface
        /// once per play session so thin plates, teacups, teapots, and shards rest cleanly ON TOP of the cloth
        /// with zero cloth clipping through the center of plates.
        /// </summary>
        private static void SyncDiningTableColliderToTablecloth()
        {
            GameObject table = GameObject.Find("Prop_Dining_WalnutTable");
            GameObject cloth = GameObject.Find("Prop_Dining_Tablecloth");
            if (table == null || cloth == null) return;

            var tableBox = table.GetComponent<BoxCollider>();
            if (tableBox == null) return;

            if (_syncedTableCollider == tableBox) return;
            _syncedTableCollider = tableBox;

            float clothTopY = float.NegativeInfinity;
            var renderers = cloth.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].bounds.max.y > clothTopY)
                    clothTopY = renderers[i].bounds.max.y;
            }
            if (float.IsNegativeInfinity(clothTopY)) return;

            float boxTopY = tableBox.bounds.max.y;
            float deltaY = (clothTopY + 0.002f) - boxTopY;
            if (deltaY > 0.0005f && deltaY < 0.05f)
            {
                float scaleY = Mathf.Max(0.001f, Mathf.Abs(table.transform.lossyScale.y));
                float localDelta = deltaY / scaleY;
                Vector3 sz = tableBox.size;
                Vector3 ctr = tableBox.center;
                sz.y += localDelta;
                ctr.y += localDelta * 0.5f;
                tableBox.size = sz;
                tableBox.center = ctr;
            }
        }

        private void OnDestroy()
        {
            if (ActiveHeldProp == this)
                ActiveHeldProp = null;
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (_isBroken || _isHeld) return string.Empty;
            return "Nhặt";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (_isBroken || _isHeld || player == null) return;

            // If player is somehow holding another prop, drop it gently first
            if (ActiveHeldProp != null && ActiveHeldProp != this)
                ActiveHeldProp.ReleaseFromHand(throwHard: false);

            PickUp(player);
        }

        private void PickUp(MansionTestPlayer player)
        {
            ActiveHeldProp = this;
            _holder = player;
            _isHeld = true;
            _isPlacingGlide = false;
            _armedForBreak = false;
            _hasHoldSample = false;
            _swayRoll = 0f;
            _swayPitch = 0f;
            _rattleVisualJolt = 0f;
            _shownShakeToast = false;
            _lastShakeRattleTime = Time.time - 0.10f;

            // Detach from cabinet shelf hierarchy so opening/closing cabinet doors never affects the held item
            if (transform.parent != null)
                transform.SetParent(null, worldPositionStays: true);

            if (_rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }

            SetCollidersEnabled(false);

            if (HasHiddenItem && !_hiddenRevealed)
            {
                if (RevealOnPickup)
                {
                    RevealHiddenItem(transform.position);
                }
                else if (PlayRattleHintWhenHidden)
                {
                    PlayHeldSound(GetOrCreateRattleClip(), 0.72f, Random.Range(0.95f, 1.07f));
                    if (!string.IsNullOrEmpty(RattleHintToast))
                        player.ShowToast(RattleHintToast, 3.0f);
                }
                else
                {
                    PlaySoundAt(GetOrCreateClinkClip(), transform.position, 0.45f);
                }
            }
            else
            {
                PlaySoundAt(UseMetallicSound ? GetOrCreateMetalClangClip() : GetOrCreateClinkClip(), transform.position, UseMetallicSound ? 0.35f : 0.45f);
            }
        }

        /// <summary>
        /// Cleanly consumes this held prop when installed into a puzzle mechanism (e.g., hanging the Brass Weight in the Grandfather Clock).
        /// </summary>
        public void ConsumeFromHand()
        {
            if (ActiveHeldProp == this)
                ActiveHeldProp = null;
            _isHeld = false;
            _isPlacingGlide = false;
            _armedForBreak = false;
            _holder = null;
            SetCollidersEnabled(false);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Releases the currently held porcelain prop.
        /// throwHard = true ([G] / Left Click): throws forward to smash it.
        /// throwHard = false ([Q] / [E]): drops gently in front of the player (breaks if dropped from standing height, stays intact if set close to a table/shelf).
        /// </summary>
        public void ReleaseFromHand(bool throwHard)
        {
            if (!_isHeld) return;

            MansionTestPlayer prevHolder = _holder;
            Transform cam = prevHolder != null && prevHolder.CameraTransform != null
                ? prevHolder.CameraTransform
                : (Camera.main != null ? Camera.main.transform : null);

            if (ActiveHeldProp == this)
                ActiveHeldProp = null;

            _isHeld = false;
            _holder = null;

            // Place cleanly in front of camera without clipping through a wall
            if (cam != null)
            {
                float spawnDist = 0.56f;
                Vector3 origin = cam.position;
                Vector3 dir = cam.forward;
                if (Physics.Raycast(origin, dir, out RaycastHit hit, spawnDist + 0.14f, ~0, QueryTriggerInteraction.Ignore))
                    spawnDist = Mathf.Max(0.24f, hit.distance - 0.14f);

                transform.position = origin + dir * spawnDist + Vector3.down * 0.08f;
            }

            SetCollidersEnabled(true);

            // Prevent immediate collision bounce against the player's own CharacterController
            if (prevHolder != null)
            {
                var cc = prevHolder.GetComponent<CharacterController>();
                if (cc != null && _colliders != null)
                {
                    for (int i = 0; i < _colliders.Length; i++)
                    {
                        if (_colliders[i] != null)
                            Physics.IgnoreCollision(_colliders[i], cc, true);
                    }
                }
            }

            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.useGravity = true;
                _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                Vector3 forward = cam != null ? cam.forward : transform.forward;
                if (throwHard)
                {
                    _rb.linearVelocity = forward * ThrowSpeed + Vector3.up * 0.9f;
                    _rb.angularVelocity = Random.insideUnitSphere * 9.5f;
                }
                else
                {
                    _rb.linearVelocity = forward * DropGentleSpeed + Vector3.down * 0.35f;
                    _rb.angularVelocity = Random.insideUnitSphere * 2.2f;
                }
            }

            _armedForBreak = true;
        }

        /// <summary>
        /// Checks whether the player is currently aiming at a flat surface (table, cabinet shelf, floor, crate)
        /// where this porcelain prop can be placed down cleanly without breaking.
        /// </summary>
        public bool TryGetPlacementPose(Transform cam, Transform playerRoot, out Vector3 placePos, out Quaternion placeRot)
        {
            placePos = Vector3.zero;
            placeRot = Quaternion.identity;
            if (cam == null || !_isHeld || _isBroken) return false;

            Ray ray = new Ray(cam.position, cam.forward);
            float placeRange = Mathf.Clamp(MaxPlaceDistance, 1.0f, 1.95f);
            var hits = Physics.RaycastAll(ray, placeRange, ~0, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;

            // Sort nearest hit first
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                Transform ht = h.transform;
                if (ht == null) continue;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (playerRoot != null && (ht == playerRoot || ht.IsChildOf(playerRoot))) continue;

                // Stop at the first solid surface encountered along the gaze ray
                // Do not place onto moving cabinet doors/drawers or vertical walls
                if (h.normal.y < 0.70f) return false;
                if (h.collider.GetComponentInParent<MansionCabinetPart>() != null) return false;
                if (h.collider.GetComponentInParent<MansionDoor>() != null) return false;

                // Ensure enough headroom above the surface (at least 6cm) so it won't embed into a low ceiling/shelf
                if (Physics.Raycast(h.point + Vector3.up * 0.02f, Vector3.up, out RaycastHit headHit, 0.08f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (headHit.transform != transform && !headHit.transform.IsChildOf(transform))
                        return false;
                }

                float camYaw = cam.eulerAngles.y;
                placeRot = h.normal.y >= 0.94f
                    ? Quaternion.Euler(0f, camYaw + 180f, 0f)
                    : Quaternion.FromToRotation(Vector3.up, h.normal) * Quaternion.Euler(0f, camYaw + 180f, 0f);
                placePos = h.point + Vector3.up * 0.002f;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gently places the held porcelain prop upright onto a surface (table, shelf, floor) intact and stable.
        /// </summary>
        public void PlaceOnSurface(Vector3 targetPos, Quaternion targetRot)
        {
            if (!_isHeld || _isBroken) return;

            MansionTestPlayer prevHolder = _holder;
            if (ActiveHeldProp == this)
                ActiveHeldProp = null;

            _isHeld = false;
            _holder = null;
            _armedForBreak = false;

            // Restore player collision ignore if previously set
            if (prevHolder != null)
            {
                var cc = prevHolder.GetComponent<CharacterController>();
                if (cc != null && _colliders != null)
                {
                    for (int i = 0; i < _colliders.Length; i++)
                    {
                        if (_colliders[i] != null)
                            Physics.IgnoreCollision(_colliders[i], cc, false);
                    }
                }
            }

            if (_rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = true;
                _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }

            // Smooth tactile 0.11s glide onto the target surface
            _isPlacingGlide = true;
            _placeGlideT = 0f;
            _placeStartPos = transform.position;
            _placeStartRot = transform.rotation;
            _placeTargetPos = targetPos;
            _placeTargetRot = targetRot;

            SetCollidersEnabled(true);
            PlaySoundAt(UseMetallicSound ? GetOrCreateMetalClangClip() : GetOrCreateClinkClip(), targetPos, UseMetallicSound ? 0.40f : 0.55f);
        }

        private void LateUpdate()
        {
            if (_isPlacingGlide)
            {
                _placeGlideT += Time.deltaTime / PlaceGlideDuration;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_placeGlideT));
                transform.SetPositionAndRotation(
                    Vector3.Lerp(_placeStartPos, _placeTargetPos, s),
                    Quaternion.Slerp(_placeStartRot, _placeTargetRot, s));
                if (_placeGlideT >= 1f)
                    _isPlacingGlide = false;
                return;
            }

            if (!_isHeld || _isBroken) return;

            Transform cam = _holder != null && _holder.CameraTransform != null
                ? _holder.CameraTransform
                : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;

            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            float camYaw = cam.eulerAngles.y;
            float camPitch = Mathf.DeltaAngle(0f, cam.eulerAngles.x);

            if (!_hasHoldSample)
            {
                _lastCamYaw = camYaw;
                _lastCamPitch = camPitch;
                _lastCamPos = cam.position;
                _hasHoldSample = true;
            }

            // Compute natural wrist sway from mouse turn speed & player walking movement
            float yawRate = Mathf.DeltaAngle(_lastCamYaw, camYaw) / dt;
            float pitchRate = Mathf.DeltaAngle(_lastCamPitch, camPitch) / dt;
            Vector3 camVel = (cam.position - _lastCamPos) / dt;
            _lastCamYaw = camYaw;
            _lastCamPitch = camPitch;
            _lastCamPos = cam.position;

            float horizSpeed = new Vector2(camVel.x, camVel.z).magnitude;
            if (horizSpeed > 0.15f)
                _bobPhase += dt * (horizSpeed * 2.35f);

            float lateralSpeed = Vector3.Dot(camVel, cam.right);
            float forwardSpeed = Vector3.Dot(camVel, new Vector3(cam.forward.x, 0f, cam.forward.z).normalized);

            // Shake-to-detect hidden metal item inside hollow porcelain vessels (e.g., brass key inside a teapot!)
            if (HasHiddenItem && !_hiddenRevealed && PlayRattleHintWhenHidden)
            {
                float shakeEnergy = Mathf.Abs(yawRate) + Mathf.Abs(pitchRate) * 1.15f + Mathf.Abs(lateralSpeed) * 55f;
                if (shakeEnergy >= 90f && Time.time - _lastShakeRattleTime >= 0.34f)
                {
                    _lastShakeRattleTime = Time.time;
                    _rattleVisualJolt = Mathf.Clamp01(Mathf.InverseLerp(90f, 320f, shakeEnergy) * 0.7f + 0.35f);
                    float vol = Mathf.Lerp(0.62f, 0.94f, Mathf.InverseLerp(90f, 320f, shakeEnergy));
                    PlayHeldSound(GetOrCreateRattleClip(), vol, Random.Range(0.95f, 1.08f));

                    if (!_shownShakeToast && _holder != null && !string.IsNullOrEmpty(RattleHintToast))
                    {
                        _shownShakeToast = true;
                        _holder.ShowToast(RattleHintToast, 3.4f);
                    }
                }
            }
            if (_rattleVisualJolt > 0f)
                _rattleVisualJolt = Mathf.MoveTowards(_rattleVisualJolt, 0f, dt * 5.5f);

            float joltRoll = _rattleVisualJolt > 0.001f ? Mathf.Sin(Time.time * 58f) * 4.5f * _rattleVisualJolt : 0f;
            float targetRoll = Mathf.Clamp(-yawRate * 0.09f - lateralSpeed * 2.4f + Mathf.Sin(_bobPhase) * Mathf.Clamp01(horizSpeed * 0.25f) * 2.6f, -15f, 15f) + joltRoll;
            float targetPitch = Mathf.Clamp(forwardSpeed * 1.4f + Mathf.Cos(_bobPhase * 2f) * Mathf.Clamp01(horizSpeed * 0.25f) * 1.6f, -10f, 10f);
            _swayRoll = Mathf.Lerp(_swayRoll, targetRoll, 1f - Mathf.Exp(-9f * dt));
            _swayPitch = Mathf.Lerp(_swayPitch, targetPitch, 1f - Mathf.Exp(-9f * dt));

            Vector3 bobOffset = new Vector3(
                Mathf.Sin(_bobPhase) * 0.007f * Mathf.Clamp01(horizSpeed * 0.35f),
                Mathf.Abs(Mathf.Cos(_bobPhase)) * -0.009f * Mathf.Clamp01(horizSpeed * 0.35f),
                0f);

            Vector3 desiredPos = cam.TransformPoint(HoldLocalOffset + bobOffset);
            Vector3 fromEye = desiredPos - cam.position;
            float dist = fromEye.magnitude;
            if (dist > 0.05f)
            {
                Vector3 dir = fromEye / dist;
                // SphereCast (radius 8.5cm) skipping player capsule & self so wide held items (bottles, teapots, brass weight)
                // pull back cleanly BEFORE clipping into the Grandfather Clock, cabinets, or walls!
                var hits = Physics.SphereCastAll(cam.position, 0.085f, dir, dist + 0.12f, ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.PositiveInfinity;
                Transform playerRoot = _holder != null ? _holder.transform : null;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null) continue;
                    Transform ct = c.transform;
                    if (ct == transform || ct.IsChildOf(transform)) continue;
                    if (playerRoot != null && (ct == playerRoot || ct.IsChildOf(playerRoot))) continue;
                    if (hits[i].distance < nearest) nearest = hits[i].distance;
                }
                if (!float.IsInfinity(nearest))
                    desiredPos = cam.position + dir * Mathf.Max(0.18f, nearest - 0.11f);
            }

            // Keep held vessels naturally upright with gravity (only gentle 22% camera pitch + realistic hand sway!)
            Quaternion uprightHold = Quaternion.Euler(
                Mathf.Clamp(camPitch * 0.22f, -14f, 14f) + HoldLocalEuler.x + _swayPitch,
                camYaw + HoldLocalEuler.y,
                HoldLocalEuler.z + _swayRoll);

            float t = 1f - Mathf.Exp(-HoldFollowSpeed * dt);
            transform.position = Vector3.Lerp(transform.position, desiredPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, uprightHold, t);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_isHeld || _isBroken || !_armedForBreak) return;
            if (collision == null || collision.collider == null) return;

            // Never shatter against the player capsule itself
            if (collision.collider.GetComponentInParent<MansionTestPlayer>() != null)
                return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            Vector3 contactPos = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 contactNormal = collision.contactCount > 0 ? collision.GetContact(0).normal : Vector3.up;

            if (CanBreak && impactSpeed >= BreakImpactSpeed)
            {
                Shatter(contactPos, contactNormal);
            }
            else if (impactSpeed >= 0.45f && Time.time - _lastClinkTime > 0.22f)
            {
                _lastClinkTime = Time.time;
                if (UseMetallicSound)
                {
                    float vol = Mathf.Clamp(impactSpeed / 3.5f, 0.25f, 0.92f);
                    PlaySoundAt(GetOrCreateMetalClangClip(), contactPos, vol);
                    if (impactSpeed >= 1.5f)
                    {
                        MansionNoiseBus.ObjectDrop(contactPos, gameObject, BreakNoiseRadius);
                        if (MansionGameState.Instance != null)
                            MansionGameState.Instance.EmitNoise(contactPos, BreakNoiseRadius);
                    }
                }
                else
                {
                    PlaySoundAt(GetOrCreateClinkClip(), contactPos, Mathf.Clamp01(impactSpeed / BreakImpactSpeed) * 0.65f);
                }
            }
        }

        public void Shatter(Vector3 impactPos, Vector3 impactNormal)
        {
            if (_isBroken) return;
            _isBroken = true;
            _isHeld = false;
            _armedForBreak = false;
            if (ActiveHeldProp == this) ActiveHeldProp = null;

            // 1. Spawn realistic flying porcelain shards matching this object's material
            SpawnPorcelainShards(impactPos, impactNormal);

            // 2. Crisp porcelain shatter audio
            PlaySoundAt(GetOrCreateShatterClip(), impactPos, 0.95f);

            // 3. Emit loud ObjectDrop noise so Doctor AI hears and rushes to investigate!
            MansionNoiseBus.ObjectDrop(impactPos, gameObject, BreakNoiseRadius);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.EmitNoise(impactPos, BreakNoiseRadius);

            // 4. Reveal any secret item hidden inside!
            bool revealedSomething = false;
            if (HasHiddenItem && !_hiddenRevealed)
            {
                revealedSomething = RevealHiddenItem(impactPos);
            }

            if (!revealedSomething)
            {
                var player = FindAnyObjectByType<MansionTestPlayer>();
                if (player != null)
                    player.ShowToast($"{PropName} đã vỡ tan! Tiếng động lớn có thể thu hút Giáo sư...", 2.8f);
            }

            // 5. Hide the intact mesh & colliders cleanly
            SetCollidersEnabled(false);
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.detectCollisions = false;
            }
            gameObject.SetActive(false);
        }

        private bool RevealHiddenItem(Vector3 nearPos)
        {
            _hiddenRevealed = true;
            Vector3 safePos = FindSafeSurfacePosition(nearPos);
            bool any = false;

            if (HiddenSceneObject != null)
            {
                // Detach if user parented it under this breakable prop so disabling the prop won't hide the revealed item!
                if (HiddenSceneObject.transform.IsChildOf(transform))
                    HiddenSceneObject.transform.SetParent(null, worldPositionStays: true);

                HiddenSceneObject.transform.position = safePos;
                HiddenSceneObject.SetActive(true);
                NudgeRevealedObject(HiddenSceneObject);
                any = true;
            }

            if (HiddenPrefabToSpawn != null)
            {
                Vector3 spawnOffset = any ? new Vector3(0.08f, 0.02f, 0.05f) : Vector3.zero;
                GameObject spawned = Instantiate(HiddenPrefabToSpawn, safePos + spawnOffset, Quaternion.identity);
                NudgeRevealedObject(spawned);
                any = true;
            }

            if (any)
            {
                var player = FindAnyObjectByType<MansionTestPlayer>();
                if (player != null && !string.IsNullOrEmpty(HiddenRevealToast))
                    player.ShowToast(HiddenRevealToast, 4.0f);
            }

            return any;
        }

        private Vector3 FindSafeSurfacePosition(Vector3 nearPos)
        {
            // Raycast downward from slightly above the break point so revealed items rest cleanly on the floor/table
            Vector3 start = nearPos + Vector3.up * 0.25f;
            var hits = Physics.RaycastAll(start, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform h = hits[i].transform;
                if (h == null || h == transform || h.IsChildOf(transform)) continue;
                if (h.GetComponentInParent<MansionTestPlayer>() != null) continue;
                if (hits[i].point.y > bestY)
                    bestY = hits[i].point.y;
            }

            if (!float.IsNegativeInfinity(bestY))
                return new Vector3(nearPos.x, bestY + 0.05f, nearPos.z);

            return nearPos + Vector3.up * 0.06f;
        }

        private static void NudgeRevealedObject(GameObject go)
        {
            if (go == null) return;
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = new Vector3(Random.Range(-0.5f, 0.5f), 1.4f, Random.Range(-0.5f, 0.5f));
                rb.angularVelocity = Random.insideUnitSphere * 3f;
            }
        }

        private void SpawnPorcelainShards(Vector3 impactPos, Vector3 impactNormal)
        {
            Material shardMat = GetPrimaryMaterial();
            GameObject shardRoot = new GameObject($"PorcelainShards_{name}");
            shardRoot.transform.position = impactPos;

            Vector3 burstDir = impactNormal.sqrMagnitude > 0.01f ? impactNormal.normalized : Vector3.up;
            int count = Mathf.Clamp(ShardCount, 4, 18);

            for (int i = 0; i < count; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "Shard_" + i;
                shard.transform.SetParent(shardRoot.transform, false);

                // Jagged thin curved-like ceramic sliver proportions
                float sx = Random.Range(0.022f, 0.068f);
                float sy = Random.Range(0.005f, 0.012f);
                float sz = Random.Range(0.020f, 0.060f);
                shard.transform.localScale = new Vector3(sx, sy, sz);
                shard.transform.position = impactPos + burstDir * 0.03f + Random.insideUnitSphere * 0.055f;
                shard.transform.rotation = Random.rotation;

                var mr = shard.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    if (shardMat != null)
                    {
                        mr.sharedMaterial = shardMat;
                    }
                    else
                    {
                        mr.material.color = FallbackShardColor;
                    }
                }

                var srb = shard.AddComponent<Rigidbody>();
                srb.mass = 0.04f;
                srb.linearDamping = 0.35f;
                srb.angularDamping = 0.4f;
                Vector3 scatter = (burstDir * Random.Range(0.8f, 1.9f) + Random.insideUnitSphere * 1.45f);
                if (scatter.y < 0.25f) scatter.y = Random.Range(0.3f, 1.1f);
                srb.linearVelocity = scatter;
                srb.angularVelocity = Random.insideUnitSphere * 14f;
            }

            Destroy(shardRoot, Mathf.Max(2f, ShardLifetime));
        }

        private Material GetPrimaryMaterial()
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null && _renderers[i].sharedMaterial != null)
                        return _renderers[i].sharedMaterial;
                }
            }
            return null;
        }

        private void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                    _colliders[i].enabled = enabled;
            }
        }

        private static void PlaySoundAt(AudioClip clip, Vector3 pos, float volume)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, pos, Mathf.Clamp01(volume));
        }

        private void PlayHeldSound(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            if (_heldAudioSource == null)
            {
                _heldAudioSource = gameObject.AddComponent<AudioSource>();
                _heldAudioSource.playOnAwake = false;
                _heldAudioSource.loop = false;
                _heldAudioSource.spatialBlend = 0.25f; // Crisp & immediate right in the player's hands!
                _heldAudioSource.dopplerLevel = 0f;
            }
            _heldAudioSource.pitch = pitch;
            _heldAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        /// <summary>
        /// Synthesizes a crisp, realistic porcelain/ceramic shatter clip once and caches it statically.
        /// </summary>
        private static AudioClip GetOrCreateShatterClip()
        {
            if (_sharedShatterClip != null) return _sharedShatterClip;

            const int sampleRate = 22050;
            const float duration = 0.62f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(1957);

            // Ceramic resonant high modal frequencies (Hz)
            float[] modalFreqs = { 2180f, 3140f, 4390f, 5620f, 6840f };
            float[] modalDecays = { 16f, 20f, 25f, 30f, 36f };

            // Secondary shard bounce tinkle timestamps (seconds)
            float[] tinkles = { 0.055f, 0.115f, 0.185f, 0.265f, 0.355f, 0.455f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Sharp initial crack burst
                float crackEnv = Mathf.Exp(-t * 32f);
                float sig = white * crackEnv * 0.72f;

                // Ceramic high-pitched ring harmonics
                for (int m = 0; m < modalFreqs.Length; m++)
                {
                    sig += Mathf.Sin(2f * Mathf.PI * modalFreqs[m] * t) * Mathf.Exp(-t * modalDecays[m]) * 0.16f;
                }

                // Scattered porcelain shard tinkles bouncing on hardwood floor
                for (int k = 0; k < tinkles.Length; k++)
                {
                    float dt = t - tinkles[k];
                    if (dt > 0f && dt < 0.09f)
                    {
                        float f = 2700f + k * 480f;
                        float env = Mathf.Exp(-dt * 48f) * (1f - k * 0.12f);
                        sig += (Mathf.Sin(2f * Mathf.PI * f * dt) * 0.28f + white * 0.18f) * env;
                    }
                }

                data[i] = Mathf.Clamp(sig * 0.78f, -1f, 1f);
            }

            _sharedShatterClip = AudioClip.Create("ProceduralPorcelainShatter", samples, 1, sampleRate, false);
            _sharedShatterClip.SetData(data, 0);
            return _sharedShatterClip;
        }

        private static AudioClip GetOrCreateClinkClip()
        {
            if (_sharedClinkClip != null) return _sharedClinkClip;

            const int sampleRate = 22050;
            const float duration = 0.16f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 38f);
                float sig = (Mathf.Sin(2f * Mathf.PI * 2650f * t) * 0.55f +
                             Mathf.Sin(2f * Mathf.PI * 4120f * t) * 0.35f) * env;
                data[i] = Mathf.Clamp(sig * 0.65f, -1f, 1f);
            }

            _sharedClinkClip = AudioClip.Create("ProceduralPorcelainClink", samples, 1, sampleRate, false);
            _sharedClinkClip.SetData(data, 0);
            return _sharedClinkClip;
        }

        private static AudioClip GetOrCreateRattleClip()
        {
            if (_sharedRattleClips == null || _sharedRattleClips.Length == 0)
            {
                _sharedRattleClips = new AudioClip[3];
                // 3 organic micro-bounce rhythm variations of a small lightweight brass key tapping inside thin hollow porcelain (44.1 kHz!)
                _sharedRattleClips[0] = SynthesizeKeyInPorcelainClip("KeyInPorcelain_A", 0x4A1954u,
                    new[] { 0.008f, 0.044f, 0.079f, 0.132f },
                    new[] { 1.00f,  0.62f,  0.42f,  0.22f  });
                _sharedRattleClips[1] = SynthesizeKeyInPorcelainClip("KeyInPorcelain_B", 0x7B2198u,
                    new[] { 0.006f, 0.036f, 0.088f, 0.121f },
                    new[] { 0.88f,  0.74f,  0.45f,  0.24f  });
                _sharedRattleClips[2] = SynthesizeKeyInPorcelainClip("KeyInPorcelain_C", 0x9C4311u,
                    new[] { 0.010f, 0.056f, 0.095f },
                    new[] { 0.95f,  0.58f,  0.30f  });
            }
            return _sharedRattleClips[Random.Range(0, _sharedRattleClips.Length)];
        }

        private static AudioClip SynthesizeKeyInPorcelainClip(string clipName, uint seed, float[] hitTimes, float[] hitAmps)
        {
            // 44.1 kHz preserves crisp thin 6–14 kHz metallic-key & glazed-porcelain micro-transients (zero thick/muddy low-mid!)
            const int sr = 44100;
            const float dur = 0.24f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];

            // High-pass state to keep the sound razor-thin, delicate, and glassy (no thick hollow boom!)
            float prevIn = 0f;
            float hpState = 0f;
            const float hpAlpha = 0.72f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed & 0xFFFF) / 32768f) - 1f;

                float sig = 0f;
                for (int k = 0; k < hitTimes.Length; k++)
                {
                    float dt = t - hitTimes[k];
                    if (dt < 0f || dt > 0.055f) continue;

                    float amp = hitAmps[k];
                    // Slight per-bounce pitch shift as different edges of the brass key strike the thin curved ceramic wall
                    float detune = 1.0f + (k * 0.045f) - 0.03f;

                    // 1. Crisp 1.8ms contact click (key edge hitting glazed porcelain)
                    float clickEnv = Mathf.Exp(-dt * 520f);
                    float click = white * 0.42f * clickEnv;

                    // 2. Thin glazed ceramic shell ping (~4.6 kHz & ~7.1 kHz, very short decay ~12ms)
                    float ceramicEnv = Mathf.Exp(-dt * 155f);
                    float ceramic = (Mathf.Sin(2f * Mathf.PI * (4620f * detune) * dt) * 0.24f +
                                     Mathf.Sin(2f * Mathf.PI * (7180f * detune) * dt) * 0.16f) * ceramicEnv;

                    // 3. Delicate small brass key high metallic partials (~6.3 kHz, 9.8 kHz, 12.9 kHz — thin & sparkling!)
                    float brassEnv = Mathf.Exp(-dt * 115f);
                    float brass = (Mathf.Sin(2f * Mathf.PI * (6340f * detune) * dt) * 0.28f +
                                   Mathf.Sin(2f * Mathf.PI * (9850f * detune) * dt) * 0.26f +
                                   Mathf.Sin(2f * Mathf.PI * (12920f * detune) * dt) * 0.18f) * brassEnv;

                    sig += (click + ceramic + brass) * amp;
                }

                // 1st-order high-pass filter removes any residual low/mid thickness
                hpState = hpAlpha * (hpState + sig - prevIn);
                prevIn = sig;

                data[i] = Mathf.Clamp(hpState * 0.82f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GetOrCreateMetalClangClip()
        {
            if (_sharedMetalClangClip != null) return _sharedMetalClangClip;

            const int sampleRate = 22050;
            const float duration = 0.42f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            float[] freqs = { 1840f, 3290f, 4870f, 6420f };
            float[] decays = { 10f, 14f, 19f, 26f };
            float[] bounces = { 0f, 0.085f, 0.165f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float sig = 0f;
                for (int b = 0; b < bounces.Length; b++)
                {
                    float dt = t - bounces[b];
                    if (dt < 0f) continue;
                    float amp = b == 0 ? 1.0f : (b == 1 ? 0.52f : 0.24f);
                    for (int m = 0; m < freqs.Length; m++)
                        sig += Mathf.Sin(2f * Mathf.PI * freqs[m] * dt) * Mathf.Exp(-dt * decays[m]) * (0.24f * amp);
                }
                data[i] = Mathf.Clamp(sig * 0.85f, -1f, 1f);
            }

            _sharedMetalClangClip = AudioClip.Create("ProceduralSilverwareClatter", samples, 1, sampleRate, false);
            _sharedMetalClangClip.SetData(data, 0);
            return _sharedMetalClangClip;
        }
    }
}
