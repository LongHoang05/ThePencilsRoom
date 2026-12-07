using System;
using UnityEngine;

namespace ThePencilRoom
{
    public enum Station1State
    {
        Empty = 0,          // Chưa có phôi gỗ trên ê-tô
        WoodPlaced = 1,     // Đã đặt phôi gỗ thô vào Workpiece_Socket, chưa siết chặt
        Clamped = 2,        // Đã siết chặt ê-tô (IsClamped == true), sẵn sàng đục
        Carving = 3,        // Đang bào rãnh (0% < tiến độ < 100%)
        Processed = 4,      // Đục xong 100%, chờ vặn nới lỏng ê-tô
        ReadyToCollect = 5  // Đã nới lỏng ê-tô, có thể lấy phôi vỏ gỗ có rãnh ra
    }

    /// <summary>
    /// State Machine managing Station 1 (Woodworking Groove Station):
    /// Empty -> WoodPlaced -> Clamped -> Carving -> Processed -> ReadyToCollect
    /// Enforces clamping before gouging, spawns shavings &amp; SFX on OnGougeStroke,
    /// and fires OnCarveCompleted at 100% to swap raw wood billet to grooved pencil slat.
    /// </summary>
    public class Station1_WoodworkingManager : MonoBehaviour
    {
        [Header("Station 1 Modules")]
        public BenchViseController BenchVise;
        public WoodGougeTool GougeTool;
        public WorkStation LinkedWorkStation;

        [Header("Carving Progress Settings")]
        [Tooltip("Số nhát đục chuẩn để hoàn thành rãnh 100%.")]
        public int StrokesToComplete = 5;
        public ParticleSystem ShavingsParticles;

        [Header("Live State (Read-Only)")]
        [SerializeField] private Station1State _currentState = Station1State.Empty;
        [SerializeField, Range(0f, 1f)] private float _carveProgress01;

        public Station1State CurrentState => _currentState;
        public float CarveProgress01 => _carveProgress01;
        public PencilItem CurrentWorkpiece { get; private set; }

        public event Action<Station1State> OnStateChanged;
        public event Action<PencilItem> OnCarveCompleted;

        private void Awake()
        {
            if (BenchVise == null) BenchVise = GetComponentInChildren<BenchViseController>(true);
            if (GougeTool == null) GougeTool = GetComponentInChildren<WoodGougeTool>(true);
            if (LinkedWorkStation == null) LinkedWorkStation = GetComponent<WorkStation>();
        }

        private void OnEnable()
        {
            if (BenchVise != null)
                BenchVise.OnClampStateChanged += HandleViseClampChanged;
            if (GougeTool != null)
                GougeTool.OnGougeStroke += HandleGougeStroke;
        }

        private void OnDisable()
        {
            if (BenchVise != null)
                BenchVise.OnClampStateChanged -= HandleViseClampChanged;
            if (GougeTool != null)
                GougeTool.OnGougeStroke -= HandleGougeStroke;
        }

        /// <summary>
        /// Empty -> WoodPlaced: Đặt phôi gỗ thô vào Workpiece_Socket giữa 2 má kẹp.
        /// </summary>
        public bool PlaceWoodBillet(PencilItem billet)
        {
            if (_currentState != Station1State.Empty || billet == null) return false;
            CurrentWorkpiece = billet;
            _carveProgress01 = 0f;

            if (BenchVise != null && BenchVise.WorkpieceSocket != null)
            {
                billet.transform.SetParent(BenchVise.WorkpieceSocket, false);
                billet.transform.localPosition = Vector3.zero;
                billet.transform.localRotation = Quaternion.identity;
            }

            bool alreadyClamped = BenchVise != null && BenchVise.IsClamped;
            SetState(alreadyClamped ? Station1State.Clamped : Station1State.WoodPlaced);
            return true;
        }

        /// <summary>
        /// Kiểm tra kẹp chặt trước khi cho phép đục; nếu chưa kẹp chặt thì báo nhắc người chơi.
        /// </summary>
        public bool TryCarveStroke()
        {
            if (_currentState == Station1State.Empty)
            {
                PencilRoomGameManager.Instance?.NotifyToast("Chưa có phôi gỗ trên ê-tô!", new Color(0.95f, 0.72f, 0.30f));
                return false;
            }

            if (_currentState == Station1State.WoodPlaced || (BenchVise != null && !BenchVise.IsClamped))
            {
                PencilRoomGameManager.Instance?.NotifyToast("Hãy vặn tay quay siết chặt ê-tô trước khi đục rãnh!", new Color(0.98f, 0.56f, 0.24f));
                PencilRoomAudio.Instance?.PlayCrackError();
                return false;
            }

            if (_currentState != Station1State.Clamped && _currentState != Station1State.Carving)
                return false;

            if (GougeTool == null) return false;
            bool started = GougeTool.PerformGougeStroke(BenchVise != null ? BenchVise.WorkpieceSocket : transform, _carveProgress01);
            if (started && _currentState == Station1State.Clamped)
                SetState(Station1State.Carving);
            return started;
        }

        /// <summary>
        /// ReadyToCollect -> Empty: Lấy phôi vỏ gỗ đã khoét rãnh ra khỏi Workpiece_Socket.
        /// </summary>
        public PencilItem CollectProcessedWood()
        {
            if (_currentState == Station1State.Processed)
            {
                PencilRoomGameManager.Instance?.NotifyToast("Hãy vặn nới lỏng ê-tô để lấy phôi gỗ ra!", new Color(0.95f, 0.78f, 0.32f));
                return null;
            }
            if (_currentState != Station1State.ReadyToCollect || CurrentWorkpiece == null)
                return null;

            var item = CurrentWorkpiece;
            CurrentWorkpiece = null;
            _carveProgress01 = 0f;
            SetState(Station1State.Empty);
            return item;
        }

        private void HandleViseClampChanged(bool isClamped)
        {
            if (isClamped)
            {
                if (_currentState == Station1State.WoodPlaced)
                {
                    if (CurrentWorkpiece != null) CurrentWorkpiece.IsClamped = true;
                    SetState(Station1State.Clamped);
                    PencilRoomGameManager.Instance?.NotifyToast("Đã siết chặt ê-tô! Cầm đục gỗ bào rãnh phôi.", new Color(0.35f, 0.90f, 0.58f));
                }
            }
            else
            {
                if (_currentState == Station1State.Processed)
                {
                    if (CurrentWorkpiece != null) CurrentWorkpiece.IsClamped = false;
                    SetState(Station1State.ReadyToCollect);
                    PencilRoomGameManager.Instance?.NotifyToast("Đã nới lỏng ê-tô — bấm [E] lấy phôi gỗ có rãnh!", new Color(0.35f, 0.90f, 0.58f));
                }
                else if (_currentState == Station1State.Clamped || _currentState == Station1State.Carving)
                {
                    if (CurrentWorkpiece != null) CurrentWorkpiece.IsClamped = false;
                    SetState(Station1State.WoodPlaced);
                }
            }
        }

        private void HandleGougeStroke(Vector3 bladeTipWorldPos)
        {
            if (ShavingsParticles != null)
            {
                ShavingsParticles.transform.position = bladeTipWorldPos;
                ShavingsParticles.Emit(14);
            }

            if (_currentState != Station1State.Clamped && _currentState != Station1State.Carving)
                return;

            float step = 1f / Mathf.Max(1, StrokesToComplete);
            _carveProgress01 = Mathf.Clamp01(_carveProgress01 + step);

            if (CurrentWorkpiece != null)
            {
                CurrentWorkpiece.LiveGrooveProgress = _carveProgress01;
                CurrentWorkpiece.RefreshVisuals();
            }

            if (_carveProgress01 >= 0.999f)
            {
                CompleteCarving();
            }
        }

        private void CompleteCarving()
        {
            if (CurrentWorkpiece != null)
            {
                CurrentWorkpiece.Stage = PencilStage.Grooved;
                CurrentWorkpiece.LiveGrooveProgress = 1f;
                CurrentWorkpiece.RefreshVisuals();
            }

            SetState(Station1State.Processed);
            OnCarveCompleted?.Invoke(CurrentWorkpiece);
            PencilRoomAudio.Instance?.PlayConfirmSpace();
            PencilRoomGameManager.Instance?.NotifyToast("Khoét rãnh 100%! Nới lỏng ê-tô để lấy vỏ gỗ ra.", new Color(0.30f, 0.92f, 0.62f));
        }

        private void SetState(Station1State next)
        {
            if (_currentState == next) return;
            _currentState = next;
            OnStateChanged?.Invoke(_currentState);
        }
    }
}
