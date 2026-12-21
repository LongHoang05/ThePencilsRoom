using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Renders a crisp white world-space silhouette outline around whichever interactive item
    /// (porcelain prop, key pickup, document, etc.) the player is currently aiming at,
    /// plus a translucent placement preview ghost when aiming at a valid surface to set an item down.
    /// Zero permanent scene modifications; cleans up all dynamic materials/clones on destroy.
    /// </summary>
    public class MansionInteractHighlighter : MonoBehaviour
    {
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private GameObject _currentTarget;
        private GameObject _outlineRoot;
        private readonly List<(Transform src, Transform dst)> _outlineMirrors = new List<(Transform, Transform)>();

        private GameObject _ghostSource;
        private GameObject _ghostRoot;

        private Material _outlineMat;
        private Material _ghostValidMat;
        private Material _ghostFallbackMat;

        private void Awake()
        {
            EnsureMaterials();
        }

        private void OnDestroy()
        {
            ClearHighlight();
            ClearPlacementGhost();
            if (_outlineMat != null) Destroy(_outlineMat);
            if (_ghostValidMat != null) Destroy(_ghostValidMat);
            if (_ghostFallbackMat != null) Destroy(_ghostFallbackMat);
        }

        private void EnsureMaterials()
        {
            if (_outlineMat == null)
            {
                Shader outlineShader = Shader.Find("Mansion/HighlightOutline");
                if (outlineShader != null)
                {
                    _outlineMat = new Material(outlineShader);
                    _outlineMat.SetColor(OutlineColorId, new Color(1f, 1f, 1f, 1f));
                    _outlineMat.SetFloat(OutlineWidthId, 0.0065f);
                }
                else
                {
                    // Safe fallback if custom shader was stripped: URP Unlit Cull Front
                    Shader fallback = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    _outlineMat = new Material(fallback);
                    _outlineMat.SetColor(BaseColorId, Color.white);
                    _outlineMat.SetColor(ColorId, Color.white);
                    if (_outlineMat.HasProperty("_Cull")) _outlineMat.SetFloat("_Cull", 1f);
                }
            }

            if (_ghostValidMat == null)
            {
                Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                _ghostValidMat = new Material(urpUnlit);
                ConfigureTransparentUnlit(_ghostValidMat, new Color(0.92f, 0.98f, 1.0f, 0.34f));
            }
        }

        private static void ConfigureTransparentUnlit(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 5;
            mat.SetColor(BaseColorId, col);
            mat.SetColor(ColorId, col);
        }

        /// <summary>
        /// Sets or clears the white hover outline on a target GameObject (pass null to hide).
        /// </summary>
        public void SetHighlightedTarget(GameObject target)
        {
            if (target == _currentTarget)
            {
                if (_currentTarget != null && (!_currentTarget.activeInHierarchy))
                    ClearHighlight();
                return;
            }

            ClearHighlight();
            if (target == null || !target.activeInHierarchy) return;

            EnsureMaterials();
            _currentTarget = target;
            _outlineRoot = new GameObject("__HoverOutlineProxy");
            _outlineRoot.hideFlags = HideFlags.HideAndDontSave;
            _outlineMirrors.Clear();

            bool usingFallbackScale = _outlineMat.shader != null && _outlineMat.shader.name != "Mansion/HighlightOutline";
            var filters = target.GetComponentsInChildren<MeshFilter>(false);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter srcMf = filters[i];
                if (srcMf == null || srcMf.sharedMesh == null) continue;
                if (srcMf.GetComponent<MansionLiquidWobble>() != null) continue;
                var srcMr = srcMf.GetComponent<MeshRenderer>();
                if (srcMr == null || !srcMr.enabled) continue;

                GameObject clone = new GameObject("OutlinePart_" + i);
                clone.hideFlags = HideFlags.HideAndDontSave;
                clone.transform.SetParent(_outlineRoot.transform, false);

                var mf = clone.AddComponent<MeshFilter>();
                mf.sharedMesh = srcMf.sharedMesh;

                var mr = clone.AddComponent<MeshRenderer>();
                int subCount = Mathf.Max(1, srcMf.sharedMesh.subMeshCount);
                var mats = new Material[subCount];
                for (int m = 0; m < subCount; m++) mats[m] = _outlineMat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                SyncMirrorTransform(srcMf.transform, clone.transform, usingFallbackScale ? 1.045f : 1f);
                _outlineMirrors.Add((srcMf.transform, clone.transform));
            }
        }

        public void ClearHighlight()
        {
            _currentTarget = null;
            _outlineMirrors.Clear();
            if (_outlineRoot != null)
            {
                Destroy(_outlineRoot);
                _outlineRoot = null;
            }
        }

        /// <summary>
        /// Shows or hides a clean translucent white ghost preview of the held porcelain prop at a valid placement surface.
        /// </summary>
        public void UpdatePlacementGhost(MansionBreakableProp heldProp, bool validSurface, Vector3 placePos, Quaternion placeRot)
        {
            if (heldProp == null || !validSurface)
            {
                if (_ghostRoot != null && _ghostRoot.activeSelf)
                    _ghostRoot.SetActive(false);
                return;
            }

            if (_ghostSource != heldProp.gameObject || _ghostRoot == null)
            {
                BuildPlacementGhost(heldProp.gameObject);
            }

            if (_ghostRoot != null)
            {
                if (!_ghostRoot.activeSelf) _ghostRoot.SetActive(true);
                _ghostRoot.transform.SetPositionAndRotation(placePos, placeRot);
            }
        }

        public void ClearPlacementGhost()
        {
            _ghostSource = null;
            if (_ghostRoot != null)
            {
                Destroy(_ghostRoot);
                _ghostRoot = null;
            }
        }

        private void BuildPlacementGhost(GameObject sourceProp)
        {
            ClearPlacementGhost();
            if (sourceProp == null) return;

            EnsureMaterials();
            _ghostSource = sourceProp;
            _ghostRoot = new GameObject("__PlacementGhostPreview");
            _ghostRoot.hideFlags = HideFlags.HideAndDontSave;

            Transform srcRoot = sourceProp.transform;
            var filters = sourceProp.GetComponentsInChildren<MeshFilter>(false);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter srcMf = filters[i];
                if (srcMf == null || srcMf.sharedMesh == null) continue;
                if (srcMf.GetComponent<MansionLiquidWobble>() != null) continue;
                var srcMr = srcMf.GetComponent<MeshRenderer>();
                if (srcMr == null || !srcMr.enabled) continue;

                GameObject part = new GameObject("GhostPart_" + i);
                part.hideFlags = HideFlags.HideAndDontSave;
                part.transform.SetParent(_ghostRoot.transform, false);

                // Compute exact transform relative to sourceProp root
                Matrix4x4 rel = srcRoot.worldToLocalMatrix * srcMf.transform.localToWorldMatrix;
                part.transform.localPosition = rel.MultiplyPoint3x4(Vector3.zero);
                part.transform.localRotation = rel.rotation;
                part.transform.localScale = rel.lossyScale;

                var mf = part.AddComponent<MeshFilter>();
                mf.sharedMesh = srcMf.sharedMesh;

                var mr = part.AddComponent<MeshRenderer>();
                int subCount = Mathf.Max(1, srcMf.sharedMesh.subMeshCount);
                var mats = new Material[subCount];
                for (int m = 0; m < subCount; m++) mats[m] = _ghostValidMat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private void LateUpdate()
        {
            if (_currentTarget == null || _outlineRoot == null) return;
            if (!_currentTarget.activeInHierarchy)
            {
                ClearHighlight();
                return;
            }

            bool usingFallbackScale = _outlineMat != null && _outlineMat.shader != null && _outlineMat.shader.name != "Mansion/HighlightOutline";
            float scaleMul = usingFallbackScale ? 1.045f : 1f;
            for (int i = 0; i < _outlineMirrors.Count; i++)
            {
                var pair = _outlineMirrors[i];
                if (pair.src == null || pair.dst == null) continue;
                SyncMirrorTransform(pair.src, pair.dst, scaleMul);
            }
        }

        private static void SyncMirrorTransform(Transform src, Transform dst, float scaleMul)
        {
            dst.position = src.position;
            dst.rotation = src.rotation;
            Vector3 s = src.lossyScale;
            dst.localScale = new Vector3(s.x * scaleMul, s.y * scaleMul, s.z * scaleMul);
        }
    }
}
