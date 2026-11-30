using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TangleUntangler
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of run state, Wiretown shift goal/timer, resource rewards, 3-tier upgrades, and save persistence.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Shift Settings")]
        public float ShiftDurationSeconds = 180f;
        public Vector3 PlayerSpawnPos = new Vector3(0f, 1.1f, -16f);
        public float PlayerSpawnYaw = 0f;
        public Vector3 OrbitCenter = new Vector3(0f, 3.0f, 0f);

        public GameState State { get; private set; } = GameState.Title;
        public event Action<GameState> StateChanged;
        public event Action HudChanged;

        public TangleSaveProfile Profile { get; private set; }
        public int TotalSafeCables { get; private set; }
        public int ClearedSafeCables { get; private set; }
        public int ShiftCoinsEarned { get; private set; }
        public int ShiftMistakes { get; private set; }
        public int EarnedStars { get; private set; }
        public float TimeRemaining { get; private set; }

        [Header("Scene Refs")]
        public FirstPersonController Player;
        public GameHudAndShell UiShell;

        private ParticleSystem _cutBurstPs;
        private ParticleSystem _zapBurstPs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Profile = SaveData.Load();
            Time.timeScale = 1f;
        }

        private void Start()
        {
            CountCables();
            TimeRemaining = ShiftDurationSeconds;
            EnsureBurstParticles();

            if (Player != null)
                Player.ResetToSpawn(PlayerSpawnPos, PlayerSpawnYaw);

            SetState(GameState.Title);
        }

        private void Update()
        {
            var kb = Keyboard.current;

            if (State == GameState.Title)
            {
                OrbitTitleCamera();
                if (kb != null && kb.anyKey.wasPressedThisFrame)
                {
                    StartRun();
                }
                else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    StartRun();
                }
                return;
            }

            if (State == GameState.Playing)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    PauseRun();
                    return;
                }

                if (kb != null && kb.uKey.wasPressedThisFrame)
                {
                    PauseRun(openUpgrades: true);
                    return;
                }

                TimeRemaining -= Time.deltaTime;
                if (TimeRemaining <= 0f)
                {
                    TimeRemaining = 0f;
                    LoseRun();
                }
                HudChanged?.Invoke();
            }
            else if (State == GameState.Paused)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    ResumeRun();
                }
            }
        }

        private void CountCables()
        {
            TotalSafeCables = 0;
            ClearedSafeCables = 0;
            var all = FindObjectsByType<CableStrand>();
            foreach (var c in all)
            {
                if (!c.IsLiveHazard && c.CurrentStatus != CableStatus.Cut)
                    TotalSafeCables++;
            }
        }

        private void OrbitTitleCamera()
        {
            if (Camera.main == null) return;
            float t = Time.unscaledTime * 0.25f;
            float x = Mathf.Sin(t) * 2.2f;
            float z = -12.5f + Mathf.Cos(t * 0.7f) * 1.5f;
            Vector3 camPos = new Vector3(x, 4.4f, z);
            Camera.main.transform.position = camPos;
            Camera.main.transform.LookAt(new Vector3(0f, 3.2f, 0.5f));
        }

        public void StartRun()
        {
            if (State == GameState.Playing) return;

            if (Camera.main != null && Player != null && Player.CameraRig != null)
            {
                Player.CameraRig.localPosition = new Vector3(0f, 0.62f, 0f);
                Player.CameraRig.localRotation = Quaternion.Euler(4f, 0f, 0f);
            }

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            SetState(GameState.Playing);
            ShowToast("Leo thang gần cột điện ([W] leo / [E] nhấc thang), quét [Chuột phải], cắt [Chuột trái]!", Palette.AccentCyan);
        }

        public void PauseRun(bool openUpgrades = false)
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SynthAudio.Instance?.SetPausedDuck(true);
            SynthAudio.Instance?.PlayUiClick();
            SetState(GameState.Paused);
            UiShell?.ShowPauseUpgrades(openUpgrades);
        }

        public void ResumeRun()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            SetState(GameState.Playing);
        }

        public void WinRun()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SynthAudio.Instance?.SetPausedDuck(true);
            SynthAudio.Instance?.PlayVictory();

            EarnedStars = 1; // Main goal cleared
            if (ShiftMistakes == 0) EarnedStars++; // Zero live-wire mistakes
            if (TimeRemaining >= ShiftDurationSeconds * 0.35f) EarnedStars++; // Time bonus

            Profile.BestStars = Mathf.Max(Profile.BestStars, EarnedStars);
            Profile.ShiftsCompleted++;
            Profile.Coins += 100;
            ShiftCoinsEarned += 100;
            SaveData.Save(Profile);

            SetState(GameState.Won);
        }

        public void LoseRun()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SynthAudio.Instance?.SetPausedDuck(true);
            SynthAudio.Instance?.PlayFail();
            EarnedStars = 0;
            SaveData.Save(Profile);
            SetState(GameState.Lost);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            SynthAudio.Instance?.SetPausedDuck(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RegisterCableCollected(CableStrand cable, Vector3 worldPos)
        {
            if (State != GameState.Playing) return;

            ClearedSafeCables++;
            float recyclerMult = 1f + (Profile.RecyclerLevel - 1) * 0.35f;
            int coins = Mathf.RoundToInt(cable.CoinValue * recyclerMult);

            Profile.Coins += coins;
            ShiftCoinsEarned += coins;
            if (cable.MaterialType == CableMaterialType.Copper)
                Profile.Copper += cable.MaterialAmount;
            else
                Profile.Plastic += cable.MaterialAmount;

            Profile.XP += 15;
            if (Profile.XP >= Profile.PlayerLevel * 100)
                Profile.PlayerLevel++;

            SaveData.Save(Profile);
            SpawnBurst(_cutBurstPs, worldPos, cable.MaterialType == CableMaterialType.Copper ? Palette.WireCopper : Palette.WirePlastic);
            SynthAudio.Instance?.PlayCoin();
            ShowToast($"+{coins} Coins  +{cable.MaterialAmount} {cable.GetMaterialName()}", Palette.AccentGreen);

            HudChanged?.Invoke();

            if (ClearedSafeCables >= TotalSafeCables && TotalSafeCables > 0)
            {
                WinRun();
            }
        }

        public void RegisterHazardMistake(Vector3 worldPos)
        {
            ShiftMistakes++;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - 8f);
            SpawnBurst(_zapBurstPs, worldPos, Palette.WireActive);
            ShowToast("CẢNH BÁO: Dây đang có điện! (-8 giây an toàn)", Palette.AccentRed);
            HudChanged?.Invoke();
        }

        public int GetUpgradeCost(int currentLevel)
        {
            return currentLevel switch
            {
                1 => 80,
                2 => 160,
                _ => 0
            };
        }

        public bool TryUpgradeScanner()
        {
            if (Profile.ScannerLevel >= 3) return false;
            int cost = GetUpgradeCost(Profile.ScannerLevel);
            if (Profile.Coins < cost) return false;
            Profile.Coins -= cost;
            Profile.ScannerLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayCoin();
            HudChanged?.Invoke();
            return true;
        }

        public bool TryUpgradePliers()
        {
            if (Profile.PliersLevel >= 3) return false;
            int cost = GetUpgradeCost(Profile.PliersLevel);
            if (Profile.Coins < cost) return false;
            Profile.Coins -= cost;
            Profile.PliersLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayCoin();
            HudChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeRecycler()
        {
            if (Profile.RecyclerLevel >= 3) return false;
            int cost = GetUpgradeCost(Profile.RecyclerLevel);
            if (Profile.Coins < cost) return false;
            Profile.Coins -= cost;
            Profile.RecyclerLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayCoin();
            HudChanged?.Invoke();
            return true;
        }

        public void ShowToast(string msg, Color color)
        {
            UiShell?.ShowToast(msg, color);
        }

        public void NotifyHudChanged() => HudChanged?.Invoke();

        private void SetState(GameState next)
        {
            State = next;
            Player?.RefreshToolVisibility();
            StateChanged?.Invoke(next);
            HudChanged?.Invoke();
        }

        private void EnsureBurstParticles()
        {
            _cutBurstPs = CreateBurstSystem("PS_CutBurst", Palette.AccentGreen, 14);
            _zapBurstPs = CreateBurstSystem("PS_ZapBurst", Palette.WireActive, 18);
        }

        private ParticleSystem CreateBurstSystem(string goName, Color color, int count)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = 0.4f;
            main.startSpeed = 4.2f;
            main.startSize = 0.14f;
            main.startColor = color;
            main.gravityModifier = 0.8f;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = Palette.CreateLitMaterial($"Mat_{goName}", color, 0.2f, 0f, color * 0.7f);
            return ps;
        }

        private static void SpawnBurst(ParticleSystem ps, Vector3 pos, Color color)
        {
            if (ps == null) return;
            ps.transform.position = pos;
            var main = ps.main;
            main.startColor = color;
            ps.Play();
        }
    }
}
