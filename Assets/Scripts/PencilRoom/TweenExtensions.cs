using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum TweenEase
    {
        Linear,
        OutCubic,
        InCubic,
        InOutQuad,
        OutBack,
        InOutSine
    }

    public sealed class TweenHandle
    {
        internal Transform Target;
        internal int PropKind; // 0 = LocalPos, 1 = LocalRot, 2 = LocalPosY, 3 = LocalScale, 4 = ShakePos
        internal Vector3 StartVec;
        internal Vector3 EndVec;
        internal Quaternion StartRot;
        internal Quaternion EndRot;
        internal float ShakeStrength;
        internal float Duration;
        internal float Delay;
        internal float Elapsed;
        internal TweenEase Ease = TweenEase.OutCubic;
        internal Action OnCompleteCb;
        internal bool Killed;

        public TweenHandle SetEase(TweenEase ease)
        {
            Ease = ease;
            return this;
        }

        public TweenHandle SetDelay(float delay)
        {
            Delay = Mathf.Max(0f, delay);
            return this;
        }

        public TweenHandle OnComplete(Action callback)
        {
            OnCompleteCb = callback;
            return this;
        }

        public void Kill() => Killed = true;
    }

    public static class TweenExtensions
    {
        public static TweenHandle DOLocalRotate(this Transform tr, Vector3 endEuler, float duration)
        {
            return TweenRunner.Add(new TweenHandle
            {
                Target = tr,
                PropKind = 1,
                StartRot = tr.localRotation,
                EndRot = Quaternion.Euler(endEuler),
                Duration = Mathf.Max(0.001f, duration)
            });
        }

        public static TweenHandle DOLocalMove(this Transform tr, Vector3 endLocalPos, float duration)
        {
            return TweenRunner.Add(new TweenHandle
            {
                Target = tr,
                PropKind = 0,
                StartVec = tr.localPosition,
                EndVec = endLocalPos,
                Duration = Mathf.Max(0.001f, duration)
            });
        }

        public static TweenHandle DOLocalMoveY(this Transform tr, float endY, float duration)
        {
            Vector3 cur = tr.localPosition;
            return TweenRunner.Add(new TweenHandle
            {
                Target = tr,
                PropKind = 2,
                StartVec = cur,
                EndVec = new Vector3(cur.x, endY, cur.z),
                Duration = Mathf.Max(0.001f, duration)
            });
        }

        public static TweenHandle DOScale(this Transform tr, Vector3 endScale, float duration)
        {
            return TweenRunner.Add(new TweenHandle
            {
                Target = tr,
                PropKind = 3,
                StartVec = tr.localScale,
                EndVec = endScale,
                Duration = Mathf.Max(0.001f, duration)
            });
        }

        public static TweenHandle DOShakePosition(this Transform tr, float duration, float strength = 0.005f)
        {
            return TweenRunner.Add(new TweenHandle
            {
                Target = tr,
                PropKind = 4,
                StartVec = tr.localPosition,
                ShakeStrength = strength,
                Duration = Mathf.Max(0.01f, duration)
            });
        }

        public static void DOKill(this Transform tr) => TweenRunner.KillAll(tr);
    }

    internal sealed class TweenRunner : MonoBehaviour
    {
        private static TweenRunner _instance;
        private static readonly List<TweenHandle> Active = new List<TweenHandle>(32);

        private static void EnsureInstance()
        {
            if (_instance != null) return;
            var go = new GameObject("_PencilRoomTweenRunner");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TweenRunner>();
        }

        public static TweenHandle Add(TweenHandle h)
        {
            if (h.Target == null) return h;
            EnsureInstance();
            // Cancel any conflicting active tween on the same transform & property
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var a = Active[i];
                if (a.Target == h.Target && (a.PropKind == h.PropKind || (a.PropKind == 0 && h.PropKind == 2) || (a.PropKind == 2 && h.PropKind == 0)))
                    a.Killed = true;
            }
            Active.Add(h);
            return h;
        }

        public static void KillAll(Transform tr)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i].Target == tr) Active[i].Killed = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var h = Active[i];
                if (h.Killed || h.Target == null)
                {
                    Active.RemoveAt(i);
                    continue;
                }
                if (h.Delay > 0f)
                {
                    h.Delay -= dt;
                    if (h.Delay > 0f) continue;
                    // Re-capture start values when delayed tween begins
                    if (h.PropKind == 1) h.StartRot = h.Target.localRotation;
                    else if (h.PropKind == 3) h.StartVec = h.Target.localScale;
                    else h.StartVec = h.Target.localPosition;
                }

                h.Elapsed += dt;
                float u = Mathf.Clamp01(h.Elapsed / h.Duration);
                float e = EvaluateEase(h.Ease, u);

                if (h.PropKind == 0)
                    h.Target.localPosition = Vector3.LerpUnclamped(h.StartVec, h.EndVec, e);
                else if (h.PropKind == 2)
                {
                    Vector3 p = h.Target.localPosition;
                    p.y = Mathf.LerpUnclamped(h.StartVec.y, h.EndVec.y, e);
                    h.Target.localPosition = p;
                }
                else if (h.PropKind == 1)
                    h.Target.localRotation = Quaternion.SlerpUnclamped(h.StartRot, h.EndRot, e);
                else if (h.PropKind == 3)
                    h.Target.localScale = Vector3.LerpUnclamped(h.StartVec, h.EndVec, e);
                else if (h.PropKind == 4)
                {
                    float decay = 1f - u;
                    Vector3 jitter = new Vector3(
                        UnityEngine.Random.Range(-1f, 1f),
                        UnityEngine.Random.Range(-1f, 1f),
                        0f) * (h.ShakeStrength * decay);
                    h.Target.localPosition = u >= 1f ? h.StartVec : (h.StartVec + jitter);
                }

                if (u >= 1f)
                {
                    var cb = h.OnCompleteCb;
                    Active.RemoveAt(i);
                    cb?.Invoke();
                }
            }
        }

        private static float EvaluateEase(TweenEase ease, float t)
        {
            switch (ease)
            {
                case TweenEase.OutCubic:
                    float inv = 1f - t;
                    return 1f - inv * inv * inv;
                case TweenEase.InCubic:
                    return t * t * t;
                case TweenEase.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case TweenEase.OutBack:
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                case TweenEase.InOutSine:
                    return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                default:
                    return t;
            }
        }
    }
}
