using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// 8-state Finite State Machine for the Mansion Doctor AI.
    /// </summary>
    public enum DoctorAIState
    {
        Idle = 0,
        Patrol = 1,
        Investigate = 2,
        Suspicious = 3,
        Chase = 4,
        Search = 5,
        CheckHiding = 6,
        Return = 7
    }

    /// <summary>
    /// Complete 5-System + 8-State Finite State Machine controller for the Doctor AI in MansionMap.unity:
    /// 1. Patrol System (NavMeshAgent, multi-route, 2-3s pause + head/body look-around, multi-room/hallway)
    /// 2. Vision Detection (DoctorVisionSensor: 100 deg FOV, 12m, Vector3.Angle + Physics.Raycast, timer)
    /// 3. Chase System (speed boost, NavMesh pursuit only while seen, 1-1.5m capture event, no wall-hack)
    /// 4. Hearing Detection (DoctorHearingSensor: walk/run/door open/slam/object drop/pocket watch)
    /// 5. Search & Last Known Position (moves to LKP, searches suspicious points + MansionHidingSpot, returns)
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(DoctorVisionSensor))]
    [RequireComponent(typeof(DoctorHearingSensor))]
    [RequireComponent(typeof(DoctorAnimationDriver))]
    public class DoctorAIController : MonoBehaviour
    {
        [Header("FSM State (Read Only at Runtime)")]
        [SerializeField] private DoctorAIState _currentState = DoctorAIState.Patrol;
        public DoctorAIState CurrentState => _currentState;

        [Header("System 1: Patrol Settings")]
        public List<MansionPatrolRoute> PatrolRoutes = new List<MansionPatrolRoute>();
        public int ActiveRouteIndex = 0;
        [Tooltip("Automatically switch to the next patrol route after completing a full loop.")]
        public bool AutoCycleRoutes = true;
        public float PatrolSpeed = 1.95f;
        public float ReturnSpeed = 2.25f;
        [Range(0.2f, 1.5f)] public float WaypointArrivalDistance = 0.55f;
        [Range(0f, 5f)] public float IdleDurationBetweenLoops = 1.5f;

        [Header("System 3: Chase & Capture Settings")]
        public float ChaseSpeed = 4.65f;
        [Range(1.0f, 1.5f)] public float CaptureDistance = 1.35f;
        [Tooltip("Grace time after losing sight while chasing before switching to Search at Last Known Position.")]
        [Range(0.2f, 3.0f)] public float ChaseLoseSightDelay = 1.15f;
        public float ChaseDestinationRefreshInterval = 0.12f;
        public UnityEvent OnPlayerCaptured;
        public event Action<DoctorAIController, GameObject> PlayerCaptured;

        [Header("System 4: Investigate Sound Settings")]
        public float InvestigateSpeed = 2.65f;
        public float SoundTurnReactionTime = 0.45f;
        public float InvestigateInspectDuration = 2.8f;

        [Header("System 5: Search & CheckHiding Settings")]
        public float SearchSpeed = 2.35f;
        [Range(4f, 30f)] public float TotalSearchDuration = 12.0f;
        [Range(2f, 12f)] public float SearchSampleRadius = 5.5f;
        [Range(1, 6)] public int SuspiciousPointsPerSearch = 3;
        public float SuspiciousPointLookDuration = 1.85f;
        [Range(3f, 15f)] public float HidingSpotSearchRadius = 8.5f;
        [Range(0, 4)] public int MaxHidingSpotsPerSearch = 2;

        [Header("Door Interaction & Turning")]
        public float BodyTurnSpeed = 6.5f;
        public float AutoOpenDoorDistance = 1.65f;
        public LayerMask DoorCheckMask = ~0;

        [Header("Debug")]
        public bool DrawStateGizmos = true;

        // Components
        public NavMeshAgent Agent { get; private set; }
        public DoctorVisionSensor Vision { get; private set; }
        public DoctorHearingSensor Hearing { get; private set; }
        public DoctorAnimationDriver AnimDriver { get; private set; }

        // Public read-only status for HUD / external inspection
        public Vector3 LastKnownPosition => _lastKnownPosition;
        public bool HasLastKnownPosition => _hasLastKnownPosition;
        public bool HasCapturedPlayer => _hasCapturedPlayer;
        public string StateDetailText => _stateDetailText;
        public float SearchTimeRemaining => Mathf.Max(0f, _searchTimer);

        // Internal state variables
        private int _waypointIndex;
        private int _waypointDir = 1;
        private float _stateTimer;
        private float _subTimer;
        private bool _patrolWaiting;
        private float _patrolWaitDuration;
        private float _patrolBaseYaw;
        private float _patrolLookAngle = 65f;

        private Vector3 _lastKnownPosition;
        private bool _hasLastKnownPosition;

        private Vector3 _investigateTarget;
        private int _investigatePriority;
        private MansionSoundType _investigateSoundType;
        private int _investigatePhase; // 0 = turning toward sound, 1 = moving to sound, 2 = inspecting area

        private float _chaseRepathTimer;
        private float _chaseOutOfSightTimer;
        private bool _hasCapturedPlayer;

        // Search queue & hiding spot checking
        private float _searchTimer;
        private bool _searchInitialized;
        private bool _searchArrivedAtPoint;
        private float _searchPointLookTimer;
        private Vector3 _currentSearchPoint;
        private readonly Queue<Vector3> _searchPointsQueue = new Queue<Vector3>();
        private readonly Queue<MansionHidingSpot> _hidingSpotsQueue = new Queue<MansionHidingSpot>();
        private MansionHidingSpot _activeHidingSpot;
        private bool _arrivedAtHidingSpot;
        private float _hidingCheckTimer;

        private float _doorCheckTimer;
        private string _stateDetailText = "";
        private Vector3 _initialSpawnPosition;
        private Quaternion _initialSpawnRotation;
        private GameObject _capturedPlayerObj;
        private AudioSource _sfxSource;
        private AudioClip _whooshClip;
        private AudioClip _stabImpactClip;
        private AudioClip _stabPulloutClip;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<DoctorVisionSensor>();
            Hearing = GetComponent<DoctorHearingSensor>();
            AnimDriver = GetComponent<DoctorAnimationDriver>();

            _initialSpawnPosition = transform.position;
            _initialSpawnRotation = transform.rotation;

            _sfxSource = GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.spatialBlend = 0.25f;
            _sfxSource.playOnAwake = false;
            _whooshClip = CreateBladeWhooshClip();
            _stabImpactClip = CreateStabImpactClip();
            _stabPulloutClip = CreateStabPulloutClip();

            if (Agent != null)
            {
                Agent.autoBraking = true;
                Agent.angularSpeed = 360f;
                Agent.acceleration = 14f;
                Agent.stoppingDistance = 0.25f;
            }
        }

        private void OnEnable()
        {
            if (Hearing != null)
                Hearing.OnSoundHeard += HandleSoundHeard;
            if (AnimDriver != null)
            {
                AnimDriver.OnStabImpact += HandleStabImpact;
                AnimDriver.OnStabPullout += HandleStabPullout;
            }
        }

        private void OnDisable()
        {
            if (Hearing != null)
                Hearing.OnSoundHeard -= HandleSoundHeard;
            if (AnimDriver != null)
            {
                AnimDriver.OnStabImpact -= HandleStabImpact;
                AnimDriver.OnStabPullout -= HandleStabPullout;
            }
        }

        private void Start()
        {
            EnsureRoutesDiscovered();
            SnapToNavMeshIfNeeded();

            if (GetActiveRoute() != null && GetActiveRoute().Count > 0)
            {
                _waypointIndex = GetActiveRoute().FindNearestWaypointIndex(transform.position);
                ChangeState(DoctorAIState.Patrol);
            }
            else
            {
                ChangeState(DoctorAIState.Idle);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_hasCapturedPlayer)
            {
                if (Agent != null && Agent.isOnNavMesh)
                {
                    Agent.isStopped = true;
                    Agent.velocity = Vector3.zero;
                }
                if (Vision != null && Vision.TargetPlayer != null)
                    SmoothTurnToward(Vision.TargetPlayer.position, dt * 1.5f);
                AnimDriver.UpdateLocomotion(0f, _currentState);
                return;
            }

            // Tick Vision Sensor every frame
            Vision.TickVision(dt, _currentState == DoctorAIState.Chase);

            // Auto-open unlocked MansionDoors directly in front of the Doctor while moving
            _doorCheckTimer -= dt;
            if (_doorCheckTimer <= 0f)
            {
                _doorCheckTimer = 0.2f;
                TryAutoOpenDoorAhead();
            }

            // Global high-priority vision transitions (conflict-free priority order)
            if (EvaluateGlobalVisionTransitions())
            {
                // State changed to Chase or Suspicious; tick new state immediately below
            }

            // Tick active FSM state
            switch (_currentState)
            {
                case DoctorAIState.Idle:        UpdateIdle(dt); break;
                case DoctorAIState.Patrol:      UpdatePatrol(dt); break;
                case DoctorAIState.Investigate: UpdateInvestigate(dt); break;
                case DoctorAIState.Suspicious:  UpdateSuspicious(dt); break;
                case DoctorAIState.Chase:       UpdateChase(dt); break;
                case DoctorAIState.Search:      UpdateSearch(dt); break;
                case DoctorAIState.CheckHiding: UpdateCheckHiding(dt); break;
                case DoctorAIState.Return:      UpdateReturn(dt); break;
            }

            // Drive Animator & procedural bones
            float speed = (Agent != null && Agent.isOnNavMesh && !Agent.isStopped) ? Agent.velocity.magnitude : 0f;
            AnimDriver.UpdateLocomotion(speed, _currentState);
        }

        /// <summary>
        /// Resets Doctor back to initial Patrol state (useful when player presses [R] to restart in test mode).
        /// </summary>
        public void ResetAI()
        {
            _hasCapturedPlayer = false;
            _hasLastKnownPosition = false;
            _searchInitialized = false;
            _searchPointsQueue.Clear();
            _hidingSpotsQueue.Clear();
            _activeHidingSpot = null;

            Vision.ResetDetection();
            AnimDriver.ResetCatchAnimation();
            AnimDriver.ClearLookTarget();

            if (Agent != null)
            {
                if (Agent.isOnNavMesh)
                {
                    Agent.isStopped = true;
                    Agent.ResetPath();
                    Agent.Warp(_initialSpawnPosition);
                }
                else
                {
                    transform.position = _initialSpawnPosition;
                }
            }
            transform.rotation = _initialSpawnRotation;

            var route = GetActiveRoute();
            if (route != null && route.Count > 0)
            {
                _waypointIndex = route.FindNearestWaypointIndex(transform.position);
                ChangeState(DoctorAIState.Patrol);
            }
            else
            {
                ChangeState(DoctorAIState.Idle);
            }
        }

        public void SetPatrolRoute(int routeIndex)
        {
            if (PatrolRoutes == null || PatrolRoutes.Count == 0) return;
            ActiveRouteIndex = ((routeIndex % PatrolRoutes.Count) + PatrolRoutes.Count) % PatrolRoutes.Count;
            _waypointIndex = 0;
            _waypointDir = 1;
            if (_currentState == DoctorAIState.Patrol || _currentState == DoctorAIState.Idle)
                ChangeState(DoctorAIState.Patrol);
        }

        // =========================================================================
        // GLOBAL TRANSITIONS (VISION & HEARING)
        // =========================================================================
        private bool EvaluateGlobalVisionTransitions()
        {
            if (Vision.IsFullyDetected && _currentState != DoctorAIState.Chase)
            {
                _lastKnownPosition = Vision.LastSeenPosition;
                _hasLastKnownPosition = true;
                ChangeState(DoctorAIState.Chase);
                return true;
            }

            if (Vision.CanSeePlayer && Vision.IsSuspiciousLevel &&
                _currentState != DoctorAIState.Chase && _currentState != DoctorAIState.Suspicious)
            {
                _lastKnownPosition = Vision.LastSeenPosition;
                _hasLastKnownPosition = true;
                ChangeState(DoctorAIState.Suspicious);
                return true;
            }

            return false;
        }

        private void HandleSoundHeard(MansionSoundEvent soundEvent)
        {
            if (_hasCapturedPlayer) return;

            // If actively chasing and STILL seeing player directly, visual takes priority
            if (_currentState == DoctorAIState.Chase && Vision.CanSeePlayer)
                return;

            // If chasing blind (lost LOS), update LKP to the heard sound (realistic, not wall-hacking)
            if (_currentState == DoctorAIState.Chase && !Vision.CanSeePlayer)
            {
                _lastKnownPosition = soundEvent.Position;
                _hasLastKnownPosition = true;
                _chaseOutOfSightTimer = 0f;
                SetNavDestination(_lastKnownPosition);
                _stateDetailText = $"Nghe thấy {soundEvent.GetDisplayName()} khi đang đuổi";
                return;
            }

            // If Suspicious and currently seeing player, don't interrupt visual buildup
            if (_currentState == DoctorAIState.Suspicious && Vision.CanSeePlayer)
                return;

            // If already Investigating, only redirect if higher/equal priority or recent enough
            if (_currentState == DoctorAIState.Investigate)
            {
                if (soundEvent.Priority < _investigatePriority && _investigatePhase == 1 && _stateTimer < 2.0f)
                    return;
            }

            _investigateTarget = soundEvent.Position;
            _investigatePriority = soundEvent.Priority;
            _investigateSoundType = soundEvent.Type;
            _lastKnownPosition = soundEvent.Position;
            _hasLastKnownPosition = true;
            _searchInitialized = false;

            ChangeState(DoctorAIState.Investigate);
        }

        // =========================================================================
        // FSM STATE TRANSITION LIFECYCLE
        // =========================================================================
        public void ChangeState(DoctorAIState nextState)
        {
            if (_currentState == nextState && Application.isPlaying && _stateTimer > 0f && nextState != DoctorAIState.Investigate)
                return;

            OnExitState(_currentState);
            _currentState = nextState;
            _stateTimer = 0f;
            _subTimer = 0f;
            OnEnterState(nextState);
        }

        private void OnExitState(DoctorAIState oldState)
        {
            AnimDriver.ClearLookTarget();
            if (oldState == DoctorAIState.CheckHiding)
                _activeHidingSpot = null;
        }

        private void OnEnterState(DoctorAIState state)
        {
            switch (state)
            {
                case DoctorAIState.Idle:
                    StopAgent();
                    _stateDetailText = "Đang đứng quan sát";
                    break;

                case DoctorAIState.Patrol:
                    _patrolWaiting = false;
                    _searchInitialized = false;
                    ConfigureAgent(PatrolSpeed, 0.35f);
                    MoveToCurrentWaypoint();
                    break;

                case DoctorAIState.Investigate:
                    _investigatePhase = 0; // Turn toward sound first
                    _subTimer = SoundTurnReactionTime;
                    StopAgent();
                    _stateDetailText = $"Nghe thấy: {new MansionSoundEvent { Type = _investigateSoundType }.GetDisplayName()}";
                    break;

                case DoctorAIState.Suspicious:
                    StopAgent();
                    _stateDetailText = "Nghi ngờ phát hiện chuyển động";
                    break;

                case DoctorAIState.Chase:
                    _searchInitialized = false;
                    _chaseOutOfSightTimer = 0f;
                    _chaseRepathTimer = 0f;
                    ConfigureAgent(ChaseSpeed, 0.25f);
                    if (_hasLastKnownPosition)
                        SetNavDestination(_lastKnownPosition);
                    _stateDetailText = "Đang truy đuổi người chơi!";
                    break;

                case DoctorAIState.Search:
                    ConfigureAgent(SearchSpeed, 0.35f);
                    if (!_searchInitialized)
                        InitializeSearchSession(_hasLastKnownPosition ? _lastKnownPosition : transform.position);
                    AdvanceNextSearchTask();
                    break;

                case DoctorAIState.CheckHiding:
                    ConfigureAgent(SearchSpeed, 0.35f);
                    _arrivedAtHidingSpot = false;
                    _hidingCheckTimer = _activeHidingSpot != null ? _activeHidingSpot.CheckDuration : 2.2f;
                    if (_activeHidingSpot != null)
                    {
                        SetNavDestination(_activeHidingSpot.GetStandPosition());
                        _stateDetailText = $"Kiểm tra chỗ trốn: {_activeHidingSpot.SpotLabel}";
                    }
                    else
                    {
                        ChangeState(DoctorAIState.Search);
                    }
                    break;

                case DoctorAIState.Return:
                    _searchInitialized = false;
                    ConfigureAgent(ReturnSpeed, 0.4f);
                    var route = GetActiveRoute();
                    if (route != null && route.Count > 0)
                    {
                        _waypointIndex = route.FindNearestWaypointIndex(transform.position);
                        var pt = route.GetWaypoint(_waypointIndex);
                        if (pt != null)
                        {
                            SetNavDestination(pt.transform.position);
                            _stateDetailText = $"Quay về tuyến tuần tra ({pt.PointLabel})";
                        }
                    }
                    else
                    {
                        ChangeState(DoctorAIState.Idle);
                    }
                    break;
            }
        }

        // =========================================================================
        // STATE UPDATES
        // =========================================================================
        private void UpdateIdle(float dt)
        {
            _stateTimer += dt;
            // Gentle look around while idling
            float sweep = Mathf.Sin(_stateTimer * 1.1f) * 38f;
            AnimDriver.SetLookYawTarget(sweep);

            var route = GetActiveRoute();
            if (route != null && route.Count > 0 && _stateTimer >= IdleDurationBetweenLoops)
                ChangeState(DoctorAIState.Patrol);
        }

        private void UpdatePatrol(float dt)
        {
            var route = GetActiveRoute();
            if (route == null || route.Count == 0)
            {
                ChangeState(DoctorAIState.Idle);
                return;
            }

            if (!_patrolWaiting)
            {
                if (HasReachedDestination(WaypointArrivalDistance))
                {
                    _patrolWaiting = true;
                    _subTimer = 0f;
                    StopAgent();

                    var pt = route.GetWaypoint(_waypointIndex);
                    _patrolWaitDuration = pt != null ? pt.GetRandomWaitDuration() : UnityEngine.Random.Range(2f, 3f);
                    _patrolLookAngle = pt != null ? pt.LookAroundAngle : 65f;
                    _patrolBaseYaw = transform.eulerAngles.y;
                    _stateDetailText = $"Quan sát tại {(pt != null ? pt.PointLabel : "Patrol Point")}";
                }
            }
            else
            {
                _subTimer += dt;
                // Turn head and slight body sweep left-then-right while paused 2-3s
                float phase = (_subTimer / Mathf.Max(0.5f, _patrolWaitDuration)) * Mathf.PI * 2f;
                float yawSweep = Mathf.Sin(phase) * _patrolLookAngle;
                AnimDriver.SetLookYawTarget(yawSweep * 0.72f);

                Quaternion targetBodyRot = Quaternion.Euler(0f, _patrolBaseYaw + yawSweep * 0.42f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetBodyRot, dt * 2.5f);

                if (_subTimer >= _patrolWaitDuration)
                {
                    _patrolWaiting = false;
                    AnimDriver.ClearLookTarget();
                    bool finishedFullLoop = AdvanceWaypointIndex(route);
                    if (finishedFullLoop && IdleDurationBetweenLoops > 0.05f)
                    {
                        if (AutoCycleRoutes && PatrolRoutes.Count > 1)
                        {
                            ActiveRouteIndex = (ActiveRouteIndex + 1) % PatrolRoutes.Count;
                            _waypointIndex = 0;
                            _waypointDir = 1;
                        }
                        ChangeState(DoctorAIState.Idle);
                    }
                    else
                    {
                        MoveToCurrentWaypoint();
                    }
                }
            }
        }

        private void UpdateSuspicious(float dt)
        {
            _stateTimer += dt;
            StopAgent();

            if (Vision.CanSeePlayer)
            {
                _lastKnownPosition = Vision.LastSeenPosition;
                _hasLastKnownPosition = true;
            }

            if (_hasLastKnownPosition)
            {
                SmoothTurnToward(_lastKnownPosition, dt * 1.2f);
                AnimDriver.SetLookAtWorldPoint(_lastKnownPosition + Vector3.up * 0.5f);
            }

            if (Vision.IsFullyDetected)
            {
                ChangeState(DoctorAIState.Chase);
                return;
            }

            // If player ducked behind cover and suspicion meter decayed below threshold, go Investigate LKP
            if (!Vision.CanSeePlayer && !Vision.IsSuspiciousLevel)
            {
                _investigateTarget = _hasLastKnownPosition ? _lastKnownPosition : transform.position;
                _investigatePriority = 2;
                _investigateSoundType = MansionSoundType.PlayerWalk;
                ChangeState(DoctorAIState.Investigate);
            }
        }

        private void UpdateInvestigate(float dt)
        {
            _stateTimer += dt;

            if (_investigatePhase == 0)
            {
                // Phase 0: Stop & turn toward sound direction
                SmoothTurnToward(_investigateTarget, dt * 1.35f);
                AnimDriver.SetLookAtWorldPoint(_investigateTarget + Vector3.up * 0.5f);
                _subTimer -= dt;
                if (_subTimer <= 0f)
                {
                    _investigatePhase = 1;
                    ConfigureAgent(InvestigateSpeed, 0.4f);
                    SetNavDestination(_investigateTarget);
                    AnimDriver.ClearLookTarget();
                    _stateDetailText = "Di chuyển tới vị trí âm thanh";
                }
            }
            else if (_investigatePhase == 1)
            {
                // Phase 1: Move to sound location
                if (HasReachedDestination(0.75f) || _stateTimer > 14f)
                {
                    _investigatePhase = 2;
                    _subTimer = InvestigateInspectDuration;
                    StopAgent();
                    _patrolBaseYaw = transform.eulerAngles.y;
                    _stateDetailText = "Kiểm tra khu vực phát ra âm thanh";
                }
            }
            else
            {
                // Phase 2: Look around sound location
                _subTimer -= dt;
                float elapsed = InvestigateInspectDuration - _subTimer;
                float sweep = Mathf.Sin(elapsed * 2.1f) * 65f;
                AnimDriver.SetLookYawTarget(sweep * 0.75f);
                Quaternion targetRot = Quaternion.Euler(0f, _patrolBaseYaw + sweep * 0.45f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 3f);

                if (_subTimer <= 0f)
                {
                    // Nothing found right at the sound origin -> transition to Search (System 4 & 5)
                    _lastKnownPosition = _investigateTarget;
                    _hasLastKnownPosition = true;
                    _searchInitialized = false;
                    ChangeState(DoctorAIState.Search);
                }
            }
        }

        private void UpdateChase(float dt)
        {
            _stateTimer += dt;
            _chaseRepathTimer -= dt;

            if (Vision.CanSeePlayer && Vision.TargetPlayer != null)
            {
                // ONLY update player position while actually seeing the player!
                _lastKnownPosition = Vision.LastSeenPosition;
                _hasLastKnownPosition = true;
                _chaseOutOfSightTimer = 0f;

                AnimDriver.SetLookAtWorldPoint(Vision.TargetPlayer.position + Vector3.up * 0.6f);

                if (_chaseRepathTimer <= 0f)
                {
                    _chaseRepathTimer = ChaseDestinationRefreshInterval;
                    SetNavDestination(_lastKnownPosition);
                }

                // Check capture distance (1.0 - 1.5m) with clear LOS so Doctor never catches through walls
                float flatDist = FlatDistance(transform.position, Vision.TargetPlayer.position);
                float vertDist = Mathf.Abs(transform.position.y - Vision.TargetPlayer.position.y);
                if (flatDist <= CaptureDistance && vertDist <= 1.8f &&
                    Vision.HasClearLineOfSightTo(Vision.TargetPlayer, CaptureDistance + 0.45f))
                {
                    TriggerPlayerCapture(Vision.TargetPlayer.gameObject);
                    return;
                }
            }
            else
            {
                // Lost visual! NEVER read TargetPlayer.position here — only head to LastKnownPosition!
                _chaseOutOfSightTimer += dt;
                AnimDriver.ClearLookTarget();
                _stateDetailText = "Mất dấu! Đang tới vị trí nhìn thấy cuối";

                if (HasReachedDestination(0.8f) || _chaseOutOfSightTimer >= ChaseLoseSightDelay + 2.5f)
                {
                    _searchInitialized = false;
                    ChangeState(DoctorAIState.Search);
                }
            }
        }

        private void UpdateSearch(float dt)
        {
            _stateTimer += dt;
            _searchTimer -= dt;

            if (_searchTimer <= 0f)
            {
                ChangeState(DoctorAIState.Return);
                return;
            }

            if (!_searchArrivedAtPoint)
            {
                if (HasReachedDestination(0.75f))
                {
                    _searchArrivedAtPoint = true;
                    _searchPointLookTimer = SuspiciousPointLookDuration;
                    StopAgent();
                    _patrolBaseYaw = transform.eulerAngles.y;
                    _stateDetailText = $"Đang lục soát khu vực ({_searchTimer:F0}s)";
                }
            }
            else
            {
                _searchPointLookTimer -= dt;
                float elapsed = SuspiciousPointLookDuration - _searchPointLookTimer;
                float sweep = Mathf.Sin(elapsed * 2.5f) * 70f;
                AnimDriver.SetLookYawTarget(sweep * 0.78f);
                Quaternion rot = Quaternion.Euler(0f, _patrolBaseYaw + sweep * 0.45f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, dt * 3.2f);

                if (_searchPointLookTimer <= 0f)
                {
                    AnimDriver.ClearLookTarget();
                    AdvanceNextSearchTask();
                }
            }
        }

        private void UpdateCheckHiding(float dt)
        {
            _stateTimer += dt;
            _searchTimer -= dt;

            if (_activeHidingSpot == null)
            {
                ChangeState(DoctorAIState.Search);
                return;
            }

            if (!_arrivedAtHidingSpot)
            {
                if (HasReachedDestination(0.75f) || _stateTimer > 10f)
                {
                    _arrivedAtHidingSpot = true;
                    StopAgent();
                    _stateDetailText = $"Đang soi chỗ trốn: {_activeHidingSpot.SpotLabel}";
                }
            }
            else
            {
                _hidingCheckTimer -= dt;
                Vector3 lookPos = _activeHidingSpot.GetLookPosition();
                SmoothTurnToward(lookPos, dt * 1.4f);
                AnimDriver.SetLookAtWorldPoint(lookPos);

                // Check if player is actually hiding inside this inspected hiding spot!
                // If spot.IsOccupied is true, the Doctor just opened/checked the closet directly in front of them.
                bool playerInSpot = Vision.TargetPlayer != null && _activeHidingSpot.IsTargetInsideSpot(Vision.TargetPlayer);
                bool discoveredInside = playerInSpot &&
                    (_activeHidingSpot.IsOccupied || Vision.HasClearLineOfSightTo(Vision.TargetPlayer, _activeHidingSpot.RevealRadius + 2.2f));
                if (discoveredInside)
                {
                    Vision.ForceFullDetection(Vision.TargetPlayer.position);
                    _lastKnownPosition = Vision.TargetPlayer.position;
                    _hasLastKnownPosition = true;

                    if (_activeHidingSpot.IsOccupied || FlatDistance(transform.position, Vision.TargetPlayer.position) <= CaptureDistance + 0.35f)
                        TriggerPlayerCapture(Vision.TargetPlayer.gameObject);
                    else
                        ChangeState(DoctorAIState.Chase);
                    return;
                }

                if (_hidingCheckTimer <= 0f)
                {
                    if (_searchTimer <= 0f)
                        ChangeState(DoctorAIState.Return);
                    else
                        ChangeState(DoctorAIState.Search);
                }
            }
        }

        private void UpdateReturn(float dt)
        {
            _stateTimer += dt;
            if (HasReachedDestination(WaypointArrivalDistance + 0.25f) || _stateTimer > 20f)
                ChangeState(DoctorAIState.Patrol);
        }

        // =========================================================================
        // SEARCH & CAPTURE HELPERS
        // =========================================================================
        private void InitializeSearchSession(Vector3 centerLkp)
        {
            _searchInitialized = true;
            _searchTimer = TotalSearchDuration;
            _searchPointsQueue.Clear();
            _hidingSpotsQueue.Clear();

            // 1) Always check the exact Last Known Position first if we're not already standing on it
            if (FlatDistance(transform.position, centerLkp) > 1.1f)
                _searchPointsQueue.Enqueue(centerLkp);

            // 2) Gather nearby MansionHidingSpot markers around Last Known Position (no cheating!)
            var allSpots = FindObjectsByType<MansionHidingSpot>();
            var nearbySpots = new List<MansionHidingSpot>();
            for (int i = 0; i < allSpots.Length; i++)
            {
                var spot = allSpots[i];
                if (spot == null) continue;
                float vert = Mathf.Abs(spot.transform.position.y - centerLkp.y);
                float dist = FlatDistance(spot.transform.position, centerLkp);
                if (vert <= 2.2f && dist <= HidingSpotSearchRadius)
                    nearbySpots.Add(spot);
            }
            nearbySpots.Sort((a, b) =>
                FlatDistance(a.transform.position, centerLkp).CompareTo(FlatDistance(b.transform.position, centerLkp)));

            int spotCount = Mathf.Min(MaxHidingSpotsPerSearch, nearbySpots.Count);
            for (int i = 0; i < spotCount; i++)
                _hidingSpotsQueue.Enqueue(nearbySpots[i]);

            // 3) Sample suspicious reachable NavMesh points around Last Known Position
            for (int i = 0; i < SuspiciousPointsPerSearch; i++)
            {
                if (TrySampleSearchPoint(centerLkp, SearchSampleRadius, out Vector3 sampled))
                    _searchPointsQueue.Enqueue(sampled);
            }
        }

        private void AdvanceNextSearchTask()
        {
            // Interleave checking a nearby hiding spot with suspicious NavMesh points
            if (_searchPointsQueue.Count > 0)
            {
                _currentSearchPoint = _searchPointsQueue.Dequeue();
                _searchArrivedAtPoint = false;
                ConfigureAgent(SearchSpeed, 0.35f);
                SetNavDestination(_currentSearchPoint);
                _stateDetailText = $"Tìm quanh vị trí cuối ({_searchTimer:F0}s)";
                return;
            }

            if (_hidingSpotsQueue.Count > 0)
            {
                _activeHidingSpot = _hidingSpotsQueue.Dequeue();
                ChangeState(DoctorAIState.CheckHiding);
                return;
            }

            // Still have search time left -> sample one more point near LKP, otherwise Return
            if (_searchTimer > 2.5f && TrySampleSearchPoint(_lastKnownPosition, SearchSampleRadius, out Vector3 extra))
            {
                _currentSearchPoint = extra;
                _searchArrivedAtPoint = false;
                ConfigureAgent(SearchSpeed, 0.35f);
                SetNavDestination(_currentSearchPoint);
                return;
            }

            ChangeState(DoctorAIState.Return);
        }

        private void TriggerPlayerCapture(GameObject playerObj)
        {
            if (_hasCapturedPlayer) return;
            _hasCapturedPlayer = true;
            _capturedPlayerObj = playerObj;
            StopAgent();

            // Position Doctor squarely facing player at ~1.18m so the wind-up + 0.44m lunge + 0.96m blade plunges cleanly THROUGH the player's chest
            if (playerObj != null)
            {
                Vector3 toDoc = transform.position - playerObj.transform.position;
                toDoc.y = 0f;
                if (toDoc.sqrMagnitude > 0.001f)
                {
                    Vector3 dir = toDoc.normalized;
                    Vector3 idealPos = playerObj.transform.position + dir * 1.18f;
                    idealPos.y = transform.position.y;
                    if (NavMesh.SamplePosition(idealPos, out NavMeshHit hit, 0.8f, NavMesh.AllAreas))
                    {
                        if (Agent != null && Agent.isOnNavMesh) Agent.Warp(hit.position);
                        else transform.position = hit.position;
                    }
                    transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                }
            }

            if (_sfxSource != null && _whooshClip != null)
                _sfxSource.PlayOneShot(_whooshClip, 0.85f);

            AnimDriver.TriggerCatchAnimation(playerObj != null ? playerObj.transform : null);
            _stateDetailText = "ĐANG ĐÂM XUYÊN NGƯỜI CHƠI!";

            var testPlayer = playerObj != null ? playerObj.GetComponent<MansionTestPlayer>() : null;
            if (testPlayer != null)
                testPlayer.OnCaughtByDoctor(this);

            PlayerCaptured?.Invoke(this, playerObj);
            OnPlayerCaptured?.Invoke();
        }

        private void HandleStabImpact()
        {
            if (!_hasCapturedPlayer) return;
            _stateDetailText = "ĐÃ ĐÂM XUYÊN NGƯỜI CHƠI!";

            if (_sfxSource != null && _stabImpactClip != null)
                _sfxSource.PlayOneShot(_stabImpactClip, 1.0f);

            if (_capturedPlayerObj != null)
            {
                var testPlayer = _capturedPlayerObj.GetComponent<MansionTestPlayer>();
                if (testPlayer != null)
                    testPlayer.OnDoctorStabImpact(this);
            }
        }

        private void HandleStabPullout()
        {
            if (!_hasCapturedPlayer) return;
            _stateDetailText = "RÚT KIẾM RA!";

            if (_sfxSource != null && _stabPulloutClip != null)
                _sfxSource.PlayOneShot(_stabPulloutClip, 0.9f);

            if (_capturedPlayerObj != null)
            {
                var testPlayer = _capturedPlayerObj.GetComponent<MansionTestPlayer>();
                if (testPlayer != null)
                    testPlayer.OnDoctorStabPullout(this);
            }
        }

        private static AudioClip CreateStabPulloutClip()
        {
            int sr = 22050;
            int samples = (int)(sr * 0.34f);
            float[] data = new float[samples];
            var rng = new System.Random(7777);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float sec = i / (float)sr;
                float t = (float)i / samples;
                float env = Mathf.Sin(t * Mathf.PI);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.25f);
                float bladeScrape = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(480f, 1350f, t) * sec) * 0.22f;
                float wetPull = lp * 0.75f;
                data[i] = Mathf.Clamp((wetPull + bladeScrape) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("DoctorStabPullout", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBladeWhooshClip()
        {
            int sr = 22050;
            int samples = (int)(sr * 0.28f);
            float[] data = new float[samples];
            var rng = new System.Random(1337);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - 0.35f * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.14f + 0.35f * t);
                float metallic = Mathf.Sin(2f * Mathf.PI * (920f + 650f * t) * (i / (float)sr)) * 0.18f;
                data[i] = Mathf.Clamp((lp * 0.7f + metallic) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("DoctorBladeWhoosh", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateStabImpactClip()
        {
            int sr = 22050;
            int samples = (int)(sr * 0.65f);
            float[] data = new float[samples];
            var rng = new System.Random(4242);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float sec = i / (float)sr;
                float t = (float)i / samples;
                // Heavy low horror thud + sharp stab crunch + eerie low ring
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 38f, Mathf.Clamp01(sec * 5f)) * sec) * Mathf.Exp(-sec * 7.5f) * 0.95f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.35f);
                float stabCrunch = lp * Mathf.Exp(-sec * 18f) * 0.85f;
                float sting = (Mathf.Sin(2f * Mathf.PI * 142f * sec) + 0.5f * Mathf.Sin(2f * Mathf.PI * 151f * sec)) * Mathf.Exp(-sec * 3.2f) * 0.25f;
                data[i] = Mathf.Clamp((thud + stabCrunch + sting) * (1f - t * 0.2f), -1f, 1f);
            }
            var clip = AudioClip.Create("DoctorStabImpact", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // =========================================================================
        // PATROL, NAVMESH & DOOR HELPERS
        // =========================================================================
        private MansionPatrolRoute GetActiveRoute()
        {
            if (PatrolRoutes == null || PatrolRoutes.Count == 0) return null;
            int idx = ((ActiveRouteIndex % PatrolRoutes.Count) + PatrolRoutes.Count) % PatrolRoutes.Count;
            return PatrolRoutes[idx];
        }

        private void MoveToCurrentWaypoint()
        {
            var route = GetActiveRoute();
            if (route == null || route.Count == 0) return;
            var pt = route.GetWaypoint(_waypointIndex);
            if (pt == null) return;

            ConfigureAgent(PatrolSpeed, 0.35f);
            SetNavDestination(pt.transform.position);
            _stateDetailText = $"Tuần tra [{route.RouteName}] → {pt.PointLabel}";
        }

        private bool AdvanceWaypointIndex(MansionPatrolRoute route)
        {
            if (route.Count <= 1) return true;

            if (route.PingPong)
            {
                _waypointIndex += _waypointDir;
                if (_waypointIndex >= route.Count)
                {
                    _waypointIndex = route.Count - 2;
                    _waypointDir = -1;
                    return true;
                }
                if (_waypointIndex < 0)
                {
                    _waypointIndex = 1;
                    _waypointDir = 1;
                    return true;
                }
                return false;
            }
            else
            {
                _waypointIndex = (_waypointIndex + 1) % route.Count;
                return _waypointIndex == 0;
            }
        }

        private void ConfigureAgent(float speed, float stoppingDist)
        {
            if (Agent == null || !Agent.isOnNavMesh) return;
            Agent.speed = speed;
            Agent.stoppingDistance = stoppingDist;
            Agent.isStopped = false;
        }

        private void StopAgent()
        {
            if (Agent == null || !Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.ResetPath();
        }

        private bool SetNavDestination(Vector3 worldPos)
        {
            if (Agent == null || !Agent.isOnNavMesh) return false;
            if (NavMesh.SamplePosition(worldPos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                Agent.isStopped = false;
                return Agent.SetDestination(hit.position);
            }
            Agent.isStopped = false;
            return Agent.SetDestination(worldPos);
        }

        private bool HasReachedDestination(float threshold)
        {
            if (Agent == null || !Agent.isOnNavMesh) return true;
            if (Agent.pathPending) return false;
            if (!Agent.hasPath) return true;
            return Agent.remainingDistance <= Mathf.Max(threshold, Agent.stoppingDistance + 0.1f);
        }

        private bool TrySampleSearchPoint(Vector3 center, float radius, out Vector3 result)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 rnd = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.8f, radius);
                Vector3 candidate = center + new Vector3(rnd.x, 0f, rnd.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
                {
                    if (Mathf.Abs(hit.position.y - center.y) <= 1.8f)
                    {
                        var path = new NavMeshPath();
                        if (Agent != null && Agent.isOnNavMesh && Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                        {
                            result = hit.position;
                            return true;
                        }
                    }
                }
            }
            result = center;
            return false;
        }

        private void TryAutoOpenDoorAhead()
        {
            if (Agent == null || !Agent.isOnNavMesh || Agent.isStopped) return;
            Vector3 origin = transform.position + Vector3.up * 1.15f;
            Vector3 dir = Agent.desiredVelocity.sqrMagnitude > 0.05f
                ? new Vector3(Agent.desiredVelocity.x, 0f, Agent.desiredVelocity.z).normalized
                : transform.forward;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, AutoOpenDoorDistance, DoorCheckMask, QueryTriggerInteraction.Ignore))
            {
                var door = hit.collider.GetComponentInParent<MansionDoor>();
                if (door != null && !door.IsLocked && !door.IsOpen)
                    door.OpenByAI(gameObject);
            }
        }

        private void SmoothTurnToward(Vector3 worldPos, float dt)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * BodyTurnSpeed);
        }

        private void SnapToNavMeshIfNeeded()
        {
            if (Agent == null) return;
            if (!Agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                Agent.Warp(hit.position);
        }

        private void EnsureRoutesDiscovered()
        {
            if (PatrolRoutes == null) PatrolRoutes = new List<MansionPatrolRoute>();
            PatrolRoutes.RemoveAll(r => r == null);
            if (PatrolRoutes.Count == 0)
            {
                var found = FindObjectsByType<MansionPatrolRoute>();
                PatrolRoutes.AddRange(found);
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void OnDrawGizmos()
        {
            if (!DrawStateGizmos) return;
            if (_hasLastKnownPosition)
            {
                Gizmos.color = new Color(1f, 0.2f, 0.85f, 0.85f);
                Gizmos.DrawWireSphere(_lastKnownPosition + Vector3.up * 0.25f, 0.35f);
                Gizmos.DrawLine(_lastKnownPosition, _lastKnownPosition + Vector3.up * 1.4f);
            }
        }
    }
}
