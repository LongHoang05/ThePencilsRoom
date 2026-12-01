using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TangleUntangler
{
    public enum CableStatus
    {
        Unknown,
        Inactive,   // Safe to untangle & cut
        Active,     // Live power line — hazard if cut
        Cut         // Already removed & spooled
    }

    public enum CableMaterialType
    {
        Copper,
        Plastic,
        Fiber
    }

    /// <summary>
    /// Procedural 3D cable mesh built from spline control points + multi-loop knots.
    /// Supports layered puzzle locks (BlockingCables), breaker power-down, pull-tension vibration, and spool collection.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class CableStrand : MonoBehaviour
    {
        [Header("Cable Spec (GDD 3.3)")]
        public string CableId = "CBL-001";
        public int ClusterId = 1;
        public CableMaterialType MaterialType = CableMaterialType.Copper;
        public bool IsLiveHazard = false;
        public bool CanDisableViaBreaker = false;
        public bool StartsScanned = false;
        public int KnotLevel = 1;
        public int CoinValue = 25;
        public int MaterialAmount = 3;

        [Header("Puzzle Links")]
        public List<CableStrand> BlockingCables = new List<CableStrand>();

        [Header("Geometry")]
        public Vector3 StartLocal = new Vector3(-1.5f, 0f, 0f);
        public Vector3 EndLocal = new Vector3(1.5f, 0f, 0f);
        public float Sag = 0.55f;
        public float KnotRadius = 0.24f;
        public float KnotCenterU = 0.5f;
        public float ChaoticWaveAmp = 0.10f;
        public float Radius = 0.032f;
        public int LengthSegments = 44;
        public int RadialSegments = 8;

        public CableStatus CurrentStatus { get; private set; } = CableStatus.Unknown;
        public bool IsHighlighted { get; private set; }
        public bool IsPermanentHazard => IsLiveHazard && !CanDisableViaBreaker;

        private MeshFilter _mf;
        private MeshRenderer _mr;
        private MeshCollider _mc;
        private Material _mat;
        private Mesh _mesh;
        private Vector3[] _baseVerts;
        private Vector3[] _workVerts;
        private float _swaySeed;
        private float _pullTension;
        private bool _isSpooling;

        private void Awake()
        {
            _mf = GetComponent<MeshFilter>();
            _mr = GetComponent<MeshRenderer>();
            _mc = GetComponent<MeshCollider>();
            _swaySeed = (Mathf.Abs(CableId != null ? CableId.GetHashCode() : 17) % 97) * 0.17f;

            CurrentStatus = StartsScanned
                ? (IsLiveHazard ? CableStatus.Active : CableStatus.Inactive)
                : CableStatus.Unknown;

            RebuildMesh();
            EnsureMaterial();
            RefreshVisualColor();
        }

        private void Update()
        {
            if (_isSpooling || CurrentStatus == CableStatus.Cut || _baseVerts == null)
                return;

            float speed = _pullTension > 0.01f ? 28f : 1.9f;
            float amp = _pullTension > 0.01f ? Mathf.Lerp(0.02f, 0.055f, _pullTension) : 0.018f;
            float t = Time.time * speed + _swaySeed;

            int ringVerts = RadialSegments + 1;
            int totalRings = LengthSegments + 1;
            for (int i = 0; i < totalRings; i++)
            {
                float u = (float)i / LengthSegments;
                float weight = Mathf.Sin(u * Mathf.PI);
                float dx = Mathf.Sin(t + u * 3.2f) * amp * weight;
                float dy = Mathf.Cos(t * 0.8f + u * 2.5f) * (amp * 0.65f) * weight;
                int offset = i * ringVerts;
                for (int j = 0; j < ringVerts; j++)
                {
                    int idx = offset + j;
                    if (idx < _workVerts.Length)
                    {
                        _workVerts[idx].x = _baseVerts[idx].x + dx;
                        _workVerts[idx].y = _baseVerts[idx].y + dy;
                        _workVerts[idx].z = _baseVerts[idx].z;
                    }
                }
            }
            _mesh.vertices = _workVerts;

            if (CurrentStatus == CableStatus.Active && _mat != null)
            {
                float pulse = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 4.5f + _swaySeed));
                _mat.EnableKeyword("_EMISSION");
                _mat.SetColor("_EmissionColor", Palette.WireActive * pulse);
            }
        }

        public bool IsBlocked()
        {
            return GetFirstBlocker() != null;
        }

        public CableStrand GetFirstBlocker()
        {
            if (BlockingCables == null) return null;
            for (int i = 0; i < BlockingCables.Count; i++)
            {
                var b = BlockingCables[i];
                if (b != null && b.CurrentStatus != CableStatus.Cut)
                    return b;
            }
            return null;
        }

        public void SetPullTension(float tension)
        {
            _pullTension = Mathf.Clamp01(tension);
        }

        public bool PowerDownFromBreaker()
        {
            if (!IsLiveHazard || !CanDisableViaBreaker || CurrentStatus == CableStatus.Cut)
                return false;

            IsLiveHazard = false;
            if (CurrentStatus == CableStatus.Active)
                CurrentStatus = CableStatus.Inactive;

            RefreshVisualColor();
            StartCoroutine(Ease.Tween(0.22f, t =>
            {
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.2f;
                transform.localScale = new Vector3(1f, s, s);
            }, Ease.OutBack, false));
            return true;
        }

        public void RebuildMesh()
        {
            if (_mf == null) _mf = GetComponent<MeshFilter>();
            if (_mc == null) _mc = GetComponent<MeshCollider>();

            float seed = (Mathf.Abs(CableId != null ? CableId.GetHashCode() : 17) % 100) * 0.37f;
            var points = new List<Vector3>(LengthSegments + 1);
            for (int i = 0; i <= LengthSegments; i++)
            {
                float u = (float)i / LengthSegments;
                Vector3 p = Vector3.Lerp(StartLocal, EndLocal, u);
                float arc = 4f * u * (1f - u);
                p.y -= Sag * arc;

                if (ChaoticWaveAmp > 0.001f)
                {
                    p.x += Mathf.Sin(u * 11f + seed) * ChaoticWaveAmp * arc;
                    p.z += Mathf.Cos(u * 9.5f + seed * 1.3f) * ChaoticWaveAmp * arc;
                    p.y += Mathf.Sin(u * 14f + seed * 0.7f) * (ChaoticWaveAmp * 0.55f) * arc;
                }

                if (KnotLevel >= 1)
                {
                    float knotEnv = Mathf.Exp(-Mathf.Pow((u - KnotCenterU) * 4.2f, 2f));
                    float loops = (KnotLevel + 0.5f) * Mathf.PI * 2f;
                    p.x += Mathf.Sin(u * loops + seed) * KnotRadius * knotEnv;
                    p.z += Mathf.Cos(u * loops + seed) * KnotRadius * knotEnv;
                    p.y += Mathf.Sin(u * loops * 1.5f + seed) * (KnotRadius * 0.55f) * knotEnv;
                }
                points.Add(p);
            }

            int ringVerts = RadialSegments + 1;
            int vertCount = (LengthSegments + 1) * ringVerts;
            var verts = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new List<int>(LengthSegments * RadialSegments * 6);

            for (int i = 0; i <= LengthSegments; i++)
            {
                Vector3 center = points[i];
                Vector3 tangent = i == 0
                    ? (points[1] - points[0]).normalized
                    : i == LengthSegments
                        ? (points[i] - points[i - 1]).normalized
                        : (points[i + 1] - points[i - 1]).normalized;

                if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.right;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;
                Vector3 right = Vector3.Cross(tangent, upRef).normalized;
                Vector3 up = Vector3.Cross(right, tangent).normalized;

                float vCoord = (float)i / LengthSegments;
                for (int j = 0; j <= RadialSegments; j++)
                {
                    float ang = ((float)j / RadialSegments) * Mathf.PI * 2f;
                    Vector3 nrm = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    int idx = i * ringVerts + j;
                    verts[idx] = center + nrm * Radius;
                    normals[idx] = nrm;
                    uvs[idx] = new Vector2((float)j / RadialSegments, vCoord * 4f);
                }
            }

            for (int i = 0; i < LengthSegments; i++)
            {
                for (int j = 0; j < RadialSegments; j++)
                {
                    int a = i * ringVerts + j;
                    int b = (i + 1) * ringVerts + j;
                    int c = (i + 1) * ringVerts + j + 1;
                    int d = i * ringVerts + j + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            if (_mesh == null)
                _mesh = new Mesh { name = $"CableMesh_{CableId}" };
            else
                _mesh.Clear();

            _mesh.vertices = verts;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = tris.ToArray();
            _mesh.RecalculateBounds();

            _baseVerts = (Vector3[])verts.Clone();
            _workVerts = (Vector3[])verts.Clone();

            _mf.sharedMesh = _mesh;
            _mc.sharedMesh = null;
            _mc.sharedMesh = _mesh;
        }

        private void EnsureMaterial()
        {
            if (_mr == null) _mr = GetComponent<MeshRenderer>();
            if (_mat == null)
            {
                _mat = Palette.CreateLitMaterial($"Mat_Cable_{CableId}", Palette.WireUnknown, 0.45f, 0.1f);
                _mr.sharedMaterial = _mat;
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (IsHighlighted == highlighted) return;
            IsHighlighted = highlighted;
            RefreshVisualColor();
        }

        public bool ScanReveal()
        {
            if (CurrentStatus != CableStatus.Unknown)
                return false;

            CurrentStatus = IsLiveHazard ? CableStatus.Active : CableStatus.Inactive;
            RefreshVisualColor();
            StartCoroutine(Ease.Tween(0.18f, t =>
            {
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f;
                transform.localScale = new Vector3(1f, s, s);
            }, Ease.OutBack, false));
            return true;
        }

        public void RefreshVisualColor()
        {
            EnsureMaterial();
            if (_mat == null) return;

            Color c = Palette.WireUnknown;
            Color em = Color.black;

            switch (CurrentStatus)
            {
                case CableStatus.Unknown:
                    c = Palette.WireUnknown;
                    break;
                case CableStatus.Active:
                    c = Palette.WireActive;
                    em = Palette.WireActive * 0.35f;
                    break;
                case CableStatus.Inactive:
                    c = MaterialType switch
                    {
                        CableMaterialType.Copper => Palette.WireCopper,
                        CableMaterialType.Fiber => Palette.WireFiber,
                        _ => Palette.WirePlastic
                    };
                    break;
            }

            if (IsHighlighted)
            {
                Color hl = IsBlocked() ? Palette.AccentAmber : (CurrentStatus == CableStatus.Active ? Palette.AccentRed : Palette.WireHighlight);
                em = hl * 0.55f;
            }

            _mat.SetColor("_BaseColor", c);
            if (em.maxColorComponent > 0.01f)
            {
                _mat.EnableKeyword("_EMISSION");
                _mat.SetColor("_EmissionColor", em);
            }
            else
            {
                _mat.DisableKeyword("_EMISSION");
                _mat.SetColor("_EmissionColor", Color.black);
            }
        }

        public Vector3 GetWorldMidpoint()
        {
            Vector3 localMid = Vector3.Lerp(StartLocal, EndLocal, 0.5f) - Vector3.up * Sag;
            return transform.TransformPoint(localMid);
        }

        public void TriggerCutAndSpool(Transform spoolTarget, Action onFinished)
        {
            if (_isSpooling || CurrentStatus == CableStatus.Cut)
                return;

            CurrentStatus = CableStatus.Cut;
            _pullTension = 0f;
            _isSpooling = true;
            IsHighlighted = false;
            if (_mc != null) _mc.enabled = false;
            StartCoroutine(SpoolRoutine(spoolTarget, onFinished));
        }

        private IEnumerator SpoolRoutine(Transform spoolTarget, Action onFinished)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 startScale = transform.localScale;
            Vector3 endWorld = spoolTarget != null ? spoolTarget.position : startPos;

            yield return Ease.Tween(0.28f, t =>
            {
                Vector3 target = spoolTarget != null ? spoolTarget.position : endWorld;
                transform.position = Vector3.Lerp(startPos, target, t);
                transform.localScale = Vector3.Lerp(startScale, Vector3.one * 0.06f, t);
                transform.rotation = startRot * Quaternion.Euler(0f, t * 540f, t * 240f);
            }, Ease.OutCubic, false);

            onFinished?.Invoke();
            gameObject.SetActive(false);
        }

        public string GetStatusLabel()
        {
            if (CurrentStatus == CableStatus.Unknown)
                return "CHƯA QUÉT — Bấm [Chuột phải] hoặc [F] để quét";

            if (CurrentStatus == CableStatus.Active)
            {
                return CanDisableViaBreaker
                    ? $"ĐANG CÓ ĐIỆN! Gạt Cầu Dao Cụm {ClusterId} ([E]) để ngắt điện!"
                    : "ĐIỆN CAO THẾ NGUY HIỂM — Tuyệt đối không cắt!";
            }

            var blocker = GetFirstBlocker();
            if (blocker != null)
                return $"BỊ CHÈN BỞI {blocker.CableId} — Gỡ dây ngoài trước!";

            return $"[GIỮ CHUỘT TRÁI] Kéo cắt dây {GetMaterialName()} ({CableId})";
        }

        public string GetMaterialName()
        {
            return MaterialType switch
            {
                CableMaterialType.Copper => "Đồng",
                CableMaterialType.Fiber => "Cáp quang",
                _ => "Nhựa"
            };
        }
    }
}
