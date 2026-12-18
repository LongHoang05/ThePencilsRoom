using UnityEngine;
using UnityEngine.InputSystem;
using ThePencilRoom.UI;

namespace ThePencilRoom
{
    public partial class PlayerController : MonoBehaviour
    {
        public void GrabItem(PencilItem item, HandActionAnimType anim = HandActionAnimType.ReachGrab)
        {
            if (item == null) return;
            if (HoveredStation != null) HoveredStation.NotifyItemPickedUp(item);

            HeldItem = item;
            item.IsClamped = false;
            item.transform.SetParent(null, true);
            item.transform.localScale = Vector3.one;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            _inspectRotOffset = Quaternion.identity;

            // Render held item in the same FPS_Arms overlay depth buffer as the rigged hands ONLY when FPS arms are visible
            if (ShowFpsArms && RightArmPose != null && _fpsArmsLayer >= 0)
                SetLayerRecursive(item.gameObject, _fpsArmsLayer);

            bool twoHandTray = item.PartKind == RawPartKind.UnfiredLeadRod || item.PartKind == RawPartKind.GraphiteRod;
            if (LeftArmPose != null)
            {
                LeftArmPose.gameObject.SetActive(ShowFpsArms && twoHandTray && !IsFocusMode);
                if (ShowFpsArms && twoHandTray) LeftArmPose.SetPose(HandPoseType.CarryTray, 0.12f);
            }

            TriggerHandAction(anim, GetHoldHandPose(item));
            SyncHeldItemToHandSocket(snapImmediate: true);
            PencilRoomAudio.Instance?.PlayWoodBump(0.25f);
        }

        public void ReleaseHeldReference()
        {
            if (HeldItem != null)
                SetLayerRecursive(HeldItem.gameObject, 0);
            HeldItem = null;
        }

        public void DropHeldItem()
        {
            if (HeldItem == null) return;
            var item = HeldItem;
            HeldItem = null;
            SetLayerRecursive(item.gameObject, 0);
            item.IsClamped = false;
            item.transform.SetParent(null, true);
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);

            bool isCeramicTray = item.PartKind == RawPartKind.UnfiredLeadRod || item.PartKind == RawPartKind.GraphiteRod;
            if (isCeramicTray && CameraTransform != null)
            {
                // Place the ceramic lead tray neatly flat & upright on ANY aimed surface (workbench, floor, shelf, etc.)!
                Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, 2.8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    item.transform.position = hit.point + Vector3.up * 0.005f;
                    item.transform.rotation = Quaternion.Euler(0f, CameraTransform.eulerAngles.y, 0f);
                }
                else
                {
                    item.transform.position = CameraTransform.position + CameraTransform.forward * 0.75f - Vector3.up * 0.15f;
                    item.transform.rotation = Quaternion.Euler(0f, CameraTransform.eulerAngles.y, 0f);
                }
                item.Rb.isKinematic = false;
                item.Rb.useGravity = true;
                item.Rb.linearVelocity = Vector3.zero;
                item.Rb.angularVelocity = Vector3.zero;
                PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                return;
            }

            item.Rb.isKinematic = false;
            item.Rb.useGravity = true;
            item.Rb.AddForce(CameraTransform.forward * 1.4f, ForceMode.Impulse);
        }

        private static HandPoseType GetHoldHandPose(PencilItem item)
        {
            if (item == null) return HandPoseType.Relaxed;
            return item.PartKind switch
            {
                RawPartKind.UnfiredLeadRod or RawPartKind.GraphiteRod => HandPoseType.CarryTray,
                RawPartKind.PowderPouch => HandPoseType.GrabTool,
                RawPartKind.FerruleKit => HandPoseType.PinchPencil,
                RawPartKind.PencilWorkpiece when item.Stage >= PencilStage.Sanded => HandPoseType.PinchPencil,
                _ => HandPoseType.GrabBlock
            };
        }

        private static HandHoldPosture GetHoldPosture(PencilItem item)
        {
            if (item == null) return HandHoldPosture.Empty;
            return item.PartKind switch
            {
                RawPartKind.UnfiredLeadRod or RawPartKind.GraphiteRod => HandHoldPosture.CarryingTray,
                RawPartKind.FerruleKit => HandHoldPosture.HoldingSmall,
                RawPartKind.PencilWorkpiece when item.Stage >= PencilStage.Sanded => HandHoldPosture.HoldingSmall,
                _ => HandHoldPosture.HoldingBlock
            };
        }

        private bool IsButtonOrSwitchStation(WorkStation st)
        {
            if (st == null) return false;
            return st.Kind == StationKind.WallBreaker
                || st.Kind == StationKind.LeadKiln
                || st.Kind == StationKind.DeliveryHatch
                || st.Kind == StationKind.LockedCorridorDoor
                || st.Kind == StationKind.BasementHatch
                || st.Kind == StationKind.RedTapeDrawer
                || st.Kind == StationKind.GrooveMachine
                || st.Kind == StationKind.GraphiteMachine;
        }

        private bool IsSupplyOrPickupStation(WorkStation st)
        {
            if (st == null) return false;
            return st.Kind == StationKind.SupplyWood
                || st.Kind == StationKind.SupplyGraphite
                || st.Kind == StationKind.SupplyClay
                || st.Kind == StationKind.SupplyWater
                || st.Kind == StationKind.SupplyFerrule
                || st.SlottedItem != null;
        }

        private void UpdateHeldTransform()
        {
            bool twoHandTray = HeldItem != null && (HeldItem.PartKind == RawPartKind.UnfiredLeadRod || HeldItem.PartKind == RawPartKind.GraphiteRod);
            bool hasRiggedRightArm = RightArmPose != null;
            if (_releaseOpenHandTimer > 0f) _releaseOpenHandTimer -= Time.deltaTime;
            if (_pressPointTimer > 0f) _pressPointTimer -= Time.deltaTime;

            if (ArmsHolderTransform != null)
                ArmsHolderTransform.gameObject.SetActive(ShowFpsArms && !IsFocusMode);

            if (ArmsSway != null)
                ArmsSway.enabled = true;

            if (_wasViseCrankingHands)
            {
                _wasViseCrankingHands = false;
                if (LeftArmPose != null) LeftArmPose.ReleaseFromWorldAnchor(HandPoseType.Relaxed);
                if (RightArmPose != null) RightArmPose.ReleaseFromWorldAnchor(HandPoseType.Relaxed);
            }

            bool nearButton = HeldItem == null && !IsFocusMode && IsButtonOrSwitchStation(HoveredStation);
            bool nearGrabbable = HeldItem == null && !IsFocusMode && ((HoveredItem != null && !HoveredItem.IsClamped) || IsSupplyOrPickupStation(HoveredStation));

            if (ArmsSway != null)
            {
                ArmsSway.SetHoldPosture(GetHoldPosture(HeldItem));
                ArmsSway.SetInspecting(IsInspecting);
                ArmsSway.SetHoverAnticipation(nearGrabbable, nearButton);
            }

            if (hasRiggedRightArm)
            {
                HandPoseType desiredPose;
                if (_pressPointTimer > 0f)
                    desiredPose = HandPoseType.Point;
                else if (_releaseOpenHandTimer > 0f && HeldItem == null)
                    desiredPose = HandPoseType.OpenReach;
                else if (HeldItem != null)
                    desiredPose = GetHoldHandPose(HeldItem);
                else if (nearButton)
                    desiredPose = HandPoseType.Point;
                else if (nearGrabbable)
                    desiredPose = HandPoseType.OpenReach;
                else
                    desiredPose = HandPoseType.Relaxed;

                if (desiredPose != _lastAutoHandPose)
                {
                    _lastAutoHandPose = desiredPose;
                    RightArmPose.SetPose(desiredPose);
                }
            }

            if (LeftArmPose != null)
            {
                bool showLeftRigged = ShowFpsArms && !IsFocusMode && twoHandTray;
                if (LeftArmPose.gameObject.activeSelf != showLeftRigged)
                    LeftArmPose.gameObject.SetActive(showLeftRigged);
                if (showLeftRigged && LeftArmPose.CurrentPose != HandPoseType.CarryTray)
                    LeftArmPose.SetPose(HandPoseType.CarryTray);
            }

            if (GloveHandTransform != null)
            {
                GloveHandTransform.gameObject.SetActive(ShowFpsArms && !IsFocusMode && !hasRiggedRightArm);
                if (ShowFpsArms && !hasRiggedRightArm)
                {
                    Vector3 handTarget = twoHandTray
                        ? new Vector3(0.145f, -0.185f, 0.44f)
                        : (IsInspecting
                            ? new Vector3(0.05f, -0.18f, 0.36f)
                            : (HeldItem != null ? new Vector3(0.20f, -0.17f, 0.42f) : new Vector3(0.24f, -0.24f, 0.38f)));
                    GloveHandTransform.localPosition = Vector3.Lerp(GloveHandTransform.localPosition, handTarget, Time.deltaTime * 14f);
                }
            }
            if (LeftGloveHandTransform != null)
            {
                bool useLegacyLeftGlove = ShowFpsArms && !IsFocusMode && twoHandTray && LeftArmPose == null && !hasRiggedRightArm;
                LeftGloveHandTransform.gameObject.SetActive(useLegacyLeftGlove);
                if (useLegacyLeftGlove)
                {
                    Vector3 leftTarget = new Vector3(-0.145f, -0.185f, 0.44f);
                    LeftGloveHandTransform.localPosition = Vector3.Lerp(LeftGloveHandTransform.localPosition, leftTarget, Time.deltaTime * 14f);
                }
            }

            // Fallback positioning if FPS arms are hidden or no rigged arm is present
            if (!ShowFpsArms || ArmsSway == null)
                SyncHeldItemToHandSocket(false);
        }

        private void SyncHeldItemToHandSocket(bool snapImmediate = false)
        {
            if (HeldItem == null || CameraTransform == null) return;
            bool twoHandTray = HeldItem.PartKind == RawPartKind.UnfiredLeadRod || HeldItem.PartKind == RawPartKind.GraphiteRod;
            Transform rightSocket = ShowFpsArms && RightArmPose != null ? RightArmPose.RightHandSocket : null;
            Transform leftSocket = ShowFpsArms && LeftArmPose != null ? LeftArmPose.RightHandSocket : null;

            // 1. Two-handed Ceramic Lead Tray locked squarely between BOTH rigged Left & Right Hands!
            if (twoHandTray && !IsFocusMode && rightSocket != null && leftSocket != null)
            {
                Vector3 handsRight = (rightSocket.position - leftSocket.position).normalized;
                if (handsRight.sqrMagnitude < 0.01f) handsRight = CameraTransform.right;
                Vector3 trayUp = CameraTransform.up;
                Vector3 trayFwd = Vector3.Cross(handsRight, trayUp).normalized;
                if (trayFwd.sqrMagnitude < 0.01f) trayFwd = CameraTransform.forward;
                trayUp = Vector3.Cross(trayFwd, handsRight).normalized;

                Vector3 midpoint = (leftSocket.position + rightSocket.position) * 0.5f;
                Vector3 targetTrayPos = midpoint - trayUp * 0.018f + trayFwd * 0.018f;
                Quaternion targetTrayRot = IsInspecting
                    ? (CameraTransform.rotation * _inspectRotOffset)
                    : (Quaternion.LookRotation(trayFwd, trayUp) * Quaternion.Euler(14f, 0f, 0f));

                if (snapImmediate)
                {
                    HeldItem.transform.position = targetTrayPos;
                    HeldItem.transform.rotation = targetTrayRot;
                }
                else
                {
                    float follow = IsInspecting ? 18f : 32f;
                    HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetTrayPos, Time.deltaTime * follow);
                    HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, targetTrayRot, Time.deltaTime * follow);
                }
                return;
            }

            // 2. All 1-handed items locked directly to RightHandSocket!
            if (rightSocket != null && !IsFocusMode && !twoHandTray)
            {
                // Canonical RightHandSocket basis:
                // +Z = along fingers, +Y = toward thumb (up-left), +X = out back of hand, -X = into palm pocket.
                Vector3 localPosOffset;
                Quaternion localRotOffset;
                switch (HeldItem.PartKind)
                {
                    case RawPartKind.FerruleKit:
                        localPosOffset = new Vector3(-0.022f, 0.022f, 0.010f);
                        localRotOffset = Quaternion.Euler(32f, 0f, 84f);
                        break;
                    case RawPartKind.PowderPouch:
                        // Scoop & copper water ladle: wooden handle held inside the fist, scoop/copper pot upright & facing forward!
                        localPosOffset = new Vector3(-0.026f, -0.006f, 0.066f);
                        localRotOffset = Quaternion.Euler(-8f, 180f, 0f);
                        break;
                    case RawPartKind.PencilWorkpiece when HeldItem.Stage >= PencilStage.Sanded:
                        // Sleek forward-angled pencil grip: cradled snugly inside curled fingers & thumb with zero clipping!
                        localPosOffset = new Vector3(-0.025f, 0.022f, 0.004f);
                        localRotOffset = Quaternion.Euler(42f, -8f, 84f);
                        break;
                    default:
                        // Cedar wood block / top wood half gripped firmly in handshake fist: flush against palm & fingers!
                        localPosOffset = new Vector3(-0.032f, 0.024f, -0.004f);
                        localRotOffset = Quaternion.Euler(26f, 0f, 86f);
                        break;
                }

                Vector3 targetWorldPos = rightSocket.TransformPoint(localPosOffset);
                Quaternion targetWorldRot = IsInspecting
                    ? (CameraTransform.rotation * _inspectRotOffset)
                    : (rightSocket.rotation * localRotOffset);

                if (snapImmediate)
                {
                    HeldItem.transform.position = targetWorldPos;
                    HeldItem.transform.rotation = targetWorldRot;
                }
                else
                {
                    float follow = IsInspecting ? 18f : 32f;
                    HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetWorldPos, Time.deltaTime * follow);
                    HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, targetWorldRot, Time.deltaTime * follow);
                }
                return;
            }

            // Fallback without rigged sockets
            float targetDist = twoHandTray ? 0.44f : (IsInspecting ? 0.36f : _holdDistance);
            Vector3 targetPos = twoHandTray
                ? (CameraTransform.position + CameraTransform.forward * targetDist - CameraTransform.up * 0.165f)
                : (CameraTransform.position + CameraTransform.forward * targetDist + CameraTransform.right * (IsInspecting ? 0f : 0.16f) - CameraTransform.up * (IsInspecting ? 0.03f : 0.12f));
            HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetPos, Time.deltaTime * 18f);
            Quaternion baseRot = twoHandTray
                ? (CameraTransform.rotation * Quaternion.Euler(14f, 0f, 0f))
                : (CameraTransform.rotation * Quaternion.Euler(0f, 90f, 0f));
            HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, IsInspecting ? (CameraTransform.rotation * _inspectRotOffset) : baseRot, Time.deltaTime * 16f);
        }
    }
}
