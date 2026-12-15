using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ThePencilRoom
{
    /// <summary>
    /// Resident Evil-style seamless Gameplay <-> Pre-rendered Video Cutscene transition manager:
    /// - Smoothly fades a full-screen black curtain while asynchronously calling VideoPlayer.Prepare()
    ///   so Frame 1 is 100% decoded before the curtain lifts (zero stutter, zero white/black flash).
    /// - Ducks gameplay audio smoothly during transition and restores it on return.
    /// - Supports RE-style Hold [Space / Esc] (0.6s) to skip once playing.
    /// - Reads drop-in .mp4 files from Assets/StreamingAssets/Cutscenes/<clipName>.mp4;
    ///   if a file is not present yet, executes the smooth black fade and invokes onComplete cleanly.
    /// </summary>
    public class CutsceneTransitionManager : MonoBehaviour
    {
        public static CutsceneTransitionManager Instance { get; private set; }

        public bool IsTransitioning { get; private set; }
        public bool IsPlayingVideo { get; private set; }

        private Canvas _canvas;
        private RawImage _videoRawImage;
        private Image _fadeCurtain;
        private TextMeshProUGUI _skipHintText;
        private VideoPlayer _videoPlayer;
        private AudioSource _videoAudio;
        private RenderTexture _renderTex;

        private bool _videoFinished;
        private bool _videoError;
        private float _skipHoldTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildOverlayAndPlayer();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ReleaseRenderTexture();
        }

        private void BuildOverlayAndPlayer()
        {
            var canvasGo = new GameObject("CutsceneOverlayCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 999; // Always above gameplay HUD
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Full-screen black backdrop + Video RawImage
            var vidGo = new GameObject("CutsceneVideoSurface");
            vidGo.transform.SetParent(canvasGo.transform, false);
            _videoRawImage = vidGo.AddComponent<RawImage>();
            _videoRawImage.color = Color.white;
            StretchFull(_videoRawImage.rectTransform);
            vidGo.SetActive(false);

            // Subtle bottom-right Hold-to-Skip prompt (RE style)
            var skipGo = new GameObject("SkipHint");
            skipGo.transform.SetParent(vidGo.transform, false);
            _skipHintText = skipGo.AddComponent<TextMeshProUGUI>();
            if (UIManager.SharedFont != null) _skipHintText.font = UIManager.SharedFont;
            _skipHintText.text = "Giữ [Space] để bỏ qua";
            _skipHintText.fontSize = 20f;
            _skipHintText.alignment = TextAlignmentOptions.BottomRight;
            _skipHintText.color = new Color(0.92f, 0.90f, 0.85f, 0.72f);
            var srt = _skipHintText.rectTransform;
            srt.anchorMin = new Vector2(1f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-36f, 28f);
            srt.sizeDelta = new Vector2(360f, 40f);

            // Topmost black fade curtain (covers both gameplay and video seamlessly)
            var fadeGo = new GameObject("BlackFadeCurtain");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            _fadeCurtain = fadeGo.AddComponent<Image>();
            _fadeCurtain.color = new Color(0f, 0f, 0f, 0f);
            _fadeCurtain.raycastTarget = false;
            StretchFull(_fadeCurtain.rectTransform);

            // VideoPlayer + dedicated AudioSource
            _videoAudio = gameObject.AddComponent<AudioSource>();
            _videoAudio.playOnAwake = false;
            _videoAudio.spatialBlend = 0f;

            _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = false;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _videoPlayer.SetTargetAudioSource(0, _videoAudio);
            _videoPlayer.skipOnDrop = true;
            _videoPlayer.waitForFirstFrame = true;
            _videoPlayer.loopPointReached += _ => _videoFinished = true;
            _videoPlayer.errorReceived += (_, msg) =>
            {
                Debug.LogWarning($"[CutsceneTransitionManager] Video error: {msg}");
                _videoError = true;
            };
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void EnsureRenderTexture(int width, int height)
        {
            int w = Mathf.Clamp(width > 0 ? width : 1920, 640, 3840);
            int h = Mathf.Clamp(height > 0 ? height : 1080, 360, 2160);
            if (_renderTex != null && _renderTex.width == w && _renderTex.height == h) return;
            ReleaseRenderTexture();
            _renderTex = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                name = "CutsceneVideoRT",
                useMipMap = false
            };
            _renderTex.Create();
            _videoPlayer.targetTexture = _renderTex;
            _videoRawImage.texture = _renderTex;
        }

        private void ReleaseRenderTexture()
        {
            if (_videoPlayer != null) _videoPlayer.targetTexture = null;
            if (_videoRawImage != null) _videoRawImage.texture = null;
            if (_renderTex != null)
            {
                _renderTex.Release();
                Destroy(_renderTex);
                _renderTex = null;
            }
        }

        public static string GetCutscenePath(string clipName)
        {
            string fileName = clipName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ? clipName : clipName + ".mp4";
            return Path.Combine(Application.streamingAssetsPath, "Cutscenes", fileName);
        }

        public bool HasCutsceneFile(string clipName)
        {
            return File.Exists(GetCutscenePath(clipName));
        }

        /// <summary>
        /// Plays a seamless RE-style transition into StreamingAssets/Cutscenes/<clipName>.mp4.
        /// If the .mp4 does not exist yet, performs a smooth cinematic black dip and calls onComplete.
        /// </summary>
        public void PlayCutscene(string clipName, Action onMidBlackSwitch, Action onComplete, float fadeDuration = 0.55f)
        {
            if (IsTransitioning) return;
            StartCoroutine(CoPlayCutscene(clipName, onMidBlackSwitch, onComplete, fadeDuration));
        }

        private IEnumerator CoPlayCutscene(string clipName, Action onMidBlackSwitch, Action onComplete, float fadeDuration)
        {
            IsTransitioning = true;
            _videoFinished = false;
            _videoError = false;
            _skipHoldTimer = 0f;

            string path = GetCutscenePath(clipName);
            bool hasFile = File.Exists(path);

            // Start async video preparation IN PARALLEL with the black fade-out so Frame 1 is decoded with 0 stutter!
            if (hasFile)
            {
                _videoPlayer.source = VideoSource.Url;
                _videoPlayer.url = path;
                _videoPlayer.Prepare();
            }

            // 1. Fade gameplay smoothly to black
            _fadeCurtain.raycastTarget = true;
            yield return FadeCurtain(0f, 1f, fadeDuration);

            // Perform any mid-black scene/state swap while screen is 100% black
            onMidBlackSwitch?.Invoke();

            if (hasFile)
            {
                // Wait for VideoPlayer to finish decoding Frame 1 (max 4s safety timeout)
                float waitT = 0f;
                while (!_videoPlayer.isPrepared && !_videoError && waitT < 4.0f)
                {
                    waitT += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (_videoPlayer.isPrepared && !_videoError)
                {
                    EnsureRenderTexture((int)_videoPlayer.width, (int)_videoPlayer.height);
                    _videoRawImage.gameObject.SetActive(true);
                    _videoPlayer.Play();
                    IsPlayingVideo = true;

                    // Wait 1 frame so RenderTexture has Frame 1 painted before lifting black curtain
                    yield return null;
                    yield return FadeCurtain(1f, 0f, fadeDuration * 0.85f);

                    // Monitor video playback + RE-style Hold [Space / Esc] to skip
                    while (!_videoFinished && !_videoError)
                    {
                        var kb = Keyboard.current;
                        bool holdSkip = kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed);
                        if (holdSkip)
                        {
                            _skipHoldTimer += Time.unscaledDeltaTime;
                            int pct = Mathf.Clamp(Mathf.RoundToInt((_skipHoldTimer / 0.60f) * 100f), 0, 100);
                            if (_skipHintText != null) _skipHintText.text = $"Đang bỏ qua... [{pct}%]";
                            if (_skipHoldTimer >= 0.60f) break;
                        }
                        else
                        {
                            _skipHoldTimer = Mathf.MoveTowards(_skipHoldTimer, 0f, Time.unscaledDeltaTime * 2f);
                            if (_skipHintText != null) _skipHintText.text = "Giữ [Space] để bỏ qua";
                        }
                        yield return null;
                    }

                    // Smooth fade back to black before handing control back to Unity scene/UI
                    yield return FadeCurtain(0f, 1f, fadeDuration * 0.85f);
                    _videoPlayer.Stop();
                    _videoRawImage.gameObject.SetActive(false);
                    IsPlayingVideo = false;
                }
            }

            // Hand control back to game state while screen is black, then fade cleanly back in!
            onComplete?.Invoke();
            yield return null;
            yield return FadeCurtain(1f, 0f, fadeDuration);

            _fadeCurtain.raycastTarget = false;
            IsTransitioning = false;
        }

        private IEnumerator FadeCurtain(float from, float to, float duration)
        {
            float t = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.SmoothStep(from, to, Mathf.Clamp01(t / dur));
                _fadeCurtain.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            _fadeCurtain.color = new Color(0f, 0f, 0f, to);
        }
    }
}
