using UnityEngine;
using UnityEngine.InputSystem;
using ThePencilRoom.UI;

namespace ThePencilRoom
{
    public partial class PlayerController : MonoBehaviour
    {
        public bool TryPickupFirewoodLog()
        {
            if (!IsHoldingTongs || IsHoldingFirewood || HeldItem != null) return false;
            if (HeldFirewoodVisual == null && CameraTransform != null)
            {
                var fwTr = CameraTransform.Find("HeldFirewoodLog");
                if (fwTr != null) HeldFirewoodVisual = fwTr.gameObject;
            }
            if (HeldFirewoodVisual == null) return false;

            HeldFirewoodVisual.SetActive(true);
            HeldTongsAnimator?.Clamp();
            TriggerHandAction(HandActionAnimType.ReachGrab, HandPoseType.GrabBlock);
            return true;
        }

        public void ConsumeHeldFirewood()
        {
            if (HeldFirewoodVisual != null)
                HeldFirewoodVisual.SetActive(false);
            HeldTongsAnimator?.Release();
            TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
        }

        public void DropHeldFirewood()
        {
            if (!IsHoldingFirewood) return;
            HeldFirewoodVisual.SetActive(false);
            HeldTongsAnimator?.Release();
            TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
            UIManager.GetOrCreate().ShowNotification("Đã nhả thanh củi khỏi kẹp sắt.", ToastType.Info, 2.0f);
        }

        public void SetHoldingTongs(bool equip, FurnaceTongsAnimator worldStand = null)
        {
            if (worldStand != null) _worldTongsStand = worldStand;
            if (HeldTongsVisual == null && CameraTransform != null)
            {
                var tTr = CameraTransform.Find("HeldFurnaceTongs");
                if (tTr != null)
                {
                    HeldTongsVisual = tTr.gameObject;
                    HeldTongsAnimator = tTr.GetComponent<FurnaceTongsAnimator>();
                }
            }
            if (!equip && IsHoldingFirewood)
                DropHeldFirewood();
            if (equip && IsHoldingWaterCan)
                SetHoldingWaterCan(false);
            if (HeldTongsVisual != null)
                HeldTongsVisual.SetActive(equip);
            if (_worldTongsStand != null)
                _worldTongsStand.SetWorldVisualVisible(!equip);
            if (equip)
                HeldTongsAnimator?.PlayDoubleClack();
            PencilRoomAudio.Instance?.PlayPressClank();
            TriggerHandAction(equip ? HandActionAnimType.ReachGrab : HandActionAnimType.PlaceItem, equip ? HandPoseType.GrabBlock : HandPoseType.OpenReach);
        }

        private void CaptureWaterCanRefs()
        {
            if (HeldWaterCanVisual == null) return;
            if (!_waterCanBaseRotCaptured)
            {
                _waterCanBasePos = HeldWaterCanVisual.transform.localPosition;
                _waterCanBaseRot = HeldWaterCanVisual.transform.localRotation;
                _waterCanBaseRotCaptured = true;
            }
            if (_heldWaterCanCapAnim == null)
            {
                _heldWaterCanCapAnim = HeldWaterCanVisual.GetComponent<WaterCanCapAnimator>();
                if (_heldWaterCanCapAnim == null)
                    _heldWaterCanCapAnim = HeldWaterCanVisual.AddComponent<WaterCanCapAnimator>();
                _heldWaterCanCapAnim.ConfigureForHeldCan();
            }
            if (_waterCanSpoutTransform == null)
            {
                foreach (Transform ch in HeldWaterCanVisual.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.017" || ch.name.IndexOf("cap", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Create a fixed spout marker at the neck of the can so water pours from the neck even after Mesh_0.017 flies off!
                        var neckMarker = HeldWaterCanVisual.transform.Find("WaterSpoutNeckMarker");
                        if (neckMarker == null)
                        {
                            var go = new GameObject("WaterSpoutNeckMarker");
                            go.transform.SetParent(ch.parent, false);
                            go.transform.localPosition = ch.localPosition;
                            go.transform.localRotation = ch.localRotation;
                            neckMarker = go.transform;
                        }
                        _waterCanSpoutTransform = neckMarker;
                        break;
                    }
                }
            }
        }

        private void UpdateWaterPourStreamVisual(bool active, Vector3 bowlWorldPos)
        {
            if (!active || HeldWaterCanVisual == null || !HeldWaterCanVisual.activeSelf || _waterPourTilt01 < 0.25f)
            {
                if (_waterPourStreamTr != null && _waterPourStreamTr.gameObject.activeSelf)
                    _waterPourStreamTr.gameObject.SetActive(false);
                return;
            }

            if (_waterPourStreamTr == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "WaterPourStreamVFX";
                Destroy(go.GetComponent<Collider>());
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _waterPourStreamMat = new Material(s);
                if (_waterPourStreamMat.HasProperty("_Surface")) _waterPourStreamMat.SetFloat("_Surface", 1f);
                if (_waterPourStreamMat.HasProperty("_SrcBlend")) _waterPourStreamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_waterPourStreamMat.HasProperty("_DstBlend")) _waterPourStreamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_waterPourStreamMat.HasProperty("_ZWrite")) _waterPourStreamMat.SetFloat("_ZWrite", 0f);
                _waterPourStreamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _waterPourStreamMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                Color wc = new Color(0.46f, 0.84f, 0.98f, 0.78f);
                if (_waterPourStreamMat.HasProperty("_BaseColor")) _waterPourStreamMat.SetColor("_BaseColor", wc);
                if (_waterPourStreamMat.HasProperty("_Color")) _waterPourStreamMat.SetColor("_Color", wc);
                go.GetComponent<Renderer>().sharedMaterial = _waterPourStreamMat;
                _waterPourStreamTr = go.transform;
            }

            if (!_waterPourStreamTr.gameObject.activeSelf)
                _waterPourStreamTr.gameObject.SetActive(true);

            Vector3 spoutPos = _waterCanSpoutTransform != null
                ? _waterCanSpoutTransform.position
                : HeldWaterCanVisual.transform.TransformPoint(new Vector3(-0.08f, 0.14f, 0.04f));

            Vector3 targetPos = bowlWorldPos + Vector3.up * 0.02f;
            Vector3 delta = targetPos - spoutPos;
            float dist = Mathf.Clamp(delta.magnitude, 0.08f, 1.40f);
            Vector3 dir = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.down;

            float pulse = 1f + Mathf.Sin(Time.time * 28f) * 0.16f;
            float radius = Mathf.Lerp(0.005f, 0.013f, _waterPourTilt01) * pulse;
            _waterPourStreamTr.position = spoutPos + dir * (dist * 0.5f);
            _waterPourStreamTr.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            _waterPourStreamTr.localScale = new Vector3(radius, dist * 0.5f, radius);
        }

        public void SetHoldingWaterCan(bool equip)
        {
            if (HeldWaterCanVisual == null && CameraTransform != null)
            {
                var wTr = CameraTransform.Find("HeldWaterCan");
                if (wTr != null)
                    HeldWaterCanVisual = wTr.gameObject;
            }
            if (equip && IsHoldingTongs)
                SetHoldingTongs(false);
            if (HeldWaterCanVisual != null)
            {
                CaptureWaterCanRefs();
                HeldWaterCanVisual.SetActive(equip);
                if (_waterCanBaseRotCaptured)
                {
                    HeldWaterCanVisual.transform.localPosition = _waterCanBasePos;
                    HeldWaterCanVisual.transform.localRotation = _waterCanBaseRot;
                }
                IsHeldWaterCanCapOpen = false;
                _heldWaterCanCapAnim?.CloseCapImmediate();
            }
            _waterPourTilt01 = 0f;
            _waterCanBlockedShake = 0f;
            if (!equip)
            {
                UpdateWaterPourStreamVisual(false, Vector3.zero);
                if (_wasShowingWaterHud)
                {
                    _wasShowingWaterHud = false;
                    ThePencilRoom.UI.WorkshopHUDManager.Instance?.HideProgress();
                }
            }
            TriggerHandAction(equip ? HandActionAnimType.ReachGrab : HandActionAnimType.PlaceItem, equip ? HandPoseType.GrabBlock : HandPoseType.OpenReach);
        }

        public void SetWearingHeatGloves(bool wearing)
        {
            IsWearingHeatGloves = wearing;
            Color gloveTint = wearing ? new Color(0.46f, 0.25f, 0.13f) : new Color(0.58f, 0.56f, 0.52f);
            void TintHand(Transform handTr)
            {
                if (handTr == null) return;
                foreach (var r in handTr.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.material != null)
                    {
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", gloveTint);
                        if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", gloveTint);
                    }
                }
            }
            TintHand(GloveHandTransform);
            TintHand(LeftGloveHandTransform);
        }
    }
}
