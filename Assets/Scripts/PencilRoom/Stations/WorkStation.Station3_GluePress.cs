using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void EnsureGlueStreamVisuals()
        {
            if (_glueStreamTr != null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Translucent golden-amber honey wood glue material (high gloss wet specular highlights!)
            _matGlossyGlue = new Material(shader);
            Color amberStreamCol = new Color(0.94f, 0.67f, 0.12f, 0.86f);
            if (_matGlossyGlue.HasProperty("_BaseColor")) _matGlossyGlue.SetColor("_BaseColor", amberStreamCol);
            if (_matGlossyGlue.HasProperty("_Color")) _matGlossyGlue.SetColor("_Color", amberStreamCol);
            if (_matGlossyGlue.HasProperty("_Smoothness")) _matGlossyGlue.SetFloat("_Smoothness", 0.96f);
            if (_matGlossyGlue.HasProperty("_Metallic")) _matGlossyGlue.SetFloat("_Metallic", 0.0f);
            if (_matGlossyGlue.HasProperty("_EmissionColor"))
            {
                _matGlossyGlue.EnableKeyword("_EMISSION");
                _matGlossyGlue.SetColor("_EmissionColor", new Color(0.28f, 0.16f, 0.01f));
            }
            if (_matGlossyGlue.HasProperty("_Surface")) _matGlossyGlue.SetFloat("_Surface", 1f);
            if (_matGlossyGlue.HasProperty("_Blend")) _matGlossyGlue.SetFloat("_Blend", 0f);
            if (_matGlossyGlue.HasProperty("_SrcBlend")) _matGlossyGlue.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_matGlossyGlue.HasProperty("_DstBlend")) _matGlossyGlue.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_matGlossyGlue.HasProperty("_ZWrite")) _matGlossyGlue.SetFloat("_ZWrite", 0f);
            _matGlossyGlue.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _matGlossyGlue.renderQueue = 3000;

            // Procedural curved viscous hourglass stream mesh (clings to nozzle mouth -> slender waist -> flares onto puddle!)
            var streamGo = new GameObject("GlueStreamVisual");
            streamGo.transform.SetParent(transform, false);
            var smf = streamGo.AddComponent<MeshFilter>();
            var smr = streamGo.AddComponent<MeshRenderer>();
            smr.sharedMaterial = _matGlossyGlue;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _glueStreamMesh = new Mesh { name = "ViscousAmberGlueStream" };
            _glueStreamMesh.MarkDynamic();
            int vCount = GlueStreamRings * GlueStreamRad;
            _glueStreamVerts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            for (int r = 0; r < GlueStreamRings; r++)
            {
                float v = r / (float)(GlueStreamRings - 1);
                for (int c = 0; c < GlueStreamRad; c++)
                    uvs[r * GlueStreamRad + c] = new Vector2(c / (float)GlueStreamRad, v);
            }
            var tris = new int[(GlueStreamRings - 1) * GlueStreamRad * 6];
            int ti = 0;
            for (int r = 0; r < GlueStreamRings - 1; r++)
            {
                for (int c = 0; c < GlueStreamRad; c++)
                {
                    int cn = (c + 1) % GlueStreamRad;
                    int a = r * GlueStreamRad + c;
                    int b = r * GlueStreamRad + cn;
                    int d = (r + 1) * GlueStreamRad + c;
                    int e = (r + 1) * GlueStreamRad + cn;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                    tris[ti++] = b; tris[ti++] = e; tris[ti++] = d;
                }
            }
            _glueStreamMesh.vertices = _glueStreamVerts;
            _glueStreamMesh.uv = uvs;
            _glueStreamMesh.triangles = tris;
            smf.sharedMesh = _glueStreamMesh;
            streamGo.SetActive(false);
            _glueStreamTr = streamGo.transform;

            var beadGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beadGo.name = "GlueTipBeadVisual";
            Destroy(beadGo.GetComponent<Collider>());
            beadGo.transform.SetParent(transform, false);
            beadGo.GetComponent<Renderer>().sharedMaterial = _matGlossyGlue;
            beadGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beadGo.SetActive(false);
            _glueTipBeadTr = beadGo.transform;

            // Glossy pooling mound right where the honey-amber stream hits the wood
            var moundGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moundGo.name = "GlueImpactMoundVisual";
            Destroy(moundGo.GetComponent<Collider>());
            moundGo.transform.SetParent(transform, false);
            moundGo.GetComponent<Renderer>().sharedMaterial = _matGlossyGlue;
            moundGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            moundGo.SetActive(false);
            _glueImpactMoundTr = moundGo.transform;

            // Rich deep golden-amber PVA wood glue inside the translucent glass bottle cavity (Opaque so URP sorts behind glass cleanly!)
            if (SecondaryAnimatedPart != null && _glueInteriorTr == null)
            {
                var matInside = new Material(shader);
                Color innerCol = new Color(0.84f, 0.55f, 0.08f, 1f);
                if (matInside.HasProperty("_BaseColor")) matInside.SetColor("_BaseColor", innerCol);
                if (matInside.HasProperty("_Color")) matInside.SetColor("_Color", innerCol);
                if (matInside.HasProperty("_Smoothness")) matInside.SetFloat("_Smoothness", 0.92f);
                if (matInside.HasProperty("_Metallic")) matInside.SetFloat("_Metallic", 0.0f);
                if (matInside.HasProperty("_EmissionColor"))
                {
                    matInside.EnableKeyword("_EMISSION");
                    matInside.SetColor("_EmissionColor", new Color(0.26f, 0.14f, 0.01f));
                }

                var innerGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                innerGo.name = "GlueLiquidInside";
                Destroy(innerGo.GetComponent<Collider>());
                innerGo.transform.SetParent(SecondaryAnimatedPart, false);
                innerGo.GetComponent<Renderer>().sharedMaterial = matInside;
                _glueInteriorTr = innerGo.transform;

                var capGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                capGo.name = "GlueLiquidMeniscus";
                Destroy(capGo.GetComponent<Collider>());
                capGo.transform.SetParent(SecondaryAnimatedPart, false);
                capGo.GetComponent<Renderer>().sharedMaterial = matInside;
                _glueInteriorCapTr = capGo.transform;

                UpdateGlueInteriorLiquid(false);
                ApplyAgedCloudyGlassLook();
            }
        }

        private void ApplyAgedCloudyGlassLook()
        {
            if (SecondaryAnimatedPart == null) return;
            // Slightly yellowed, dusty, frosted cloudy glass/plastic (Art Bible Pillar #1: "Cũ kỹ")
            Color cloudyTint = new Color(0.84f, 0.79f, 0.68f, 0.72f);
            foreach (var r in SecondaryAnimatedPart.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.materials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.name.Contains("GlueBottle_Glass") || m.name.Contains("Glass"))
                    {
                        // glTFast PBR shader properties
                        if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", cloudyTint);
                        if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 0.78f);
                        // URP/Lit fallback properties
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cloudyTint);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", cloudyTint);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.24f);
                        changed = true;
                    }
                }
                if (changed) r.materials = mats;
            }
        }

        private void UpdateGlueInteriorLiquid(bool activelySqueezing)
        {
            if (_glueInteriorTr == null) return;

            var gm = PencilRoomGameManager.Instance;
            int stock = gm != null && gm.Profile != null ? gm.Profile.GlueStock : 10;
            float baseStockFill = Mathf.Clamp(0.28f + (Mathf.Clamp(stock, 1, 14) / 14f) * 0.56f, 0.28f, 0.84f);
            float targetFill = Mathf.Clamp(baseStockFill - _glueLevel * 0.24f, 0.16f, 0.86f);
            _glueBottleFillVisual = Mathf.MoveTowards(_glueBottleFillVisual, targetFill, Time.deltaTime * 0.65f);

            // Thick PVA glue slowly settles toward the base when upright (0) or toward the nozzle shoulder when inverted (1)
            float targetGrav = _isHoldingGlueBottle ? 1f : 0f;
            _glueGravityShift = Mathf.MoveTowards(_glueGravityShift, targetGrav, Time.deltaTime * 2.4f);
            float gravT = Mathf.SmoothStep(0f, 1f, _glueGravityShift);

            // Exact inner glass cavity of SM_Tool_GlueBottle.glb (scaled 0.0595, flipped nozzle-down):
            // Shoulder = Y 0.0655, Flat base = Y 0.1375, safe inner diameter = 0.0410 (inside 0.0451 glass wall)
            const float cavMinY = 0.0655f;
            const float cavMaxY = 0.1375f;
            const float cavH = cavMaxY - cavMinY;
            const float innerDiam = 0.0405f;

            float squeezeSlosh = activelySqueezing ? Mathf.Sin(Time.time * 20f) * 0.0014f : 0f;
            float liqH = Mathf.Clamp(cavH * _glueBottleFillVisual + squeezeSlosh, 0.010f, cavH - 0.002f);

            float centerUpright = cavMaxY - liqH * 0.5f;
            float centerInverted = cavMinY + liqH * 0.5f;
            float centerY = Mathf.Lerp(centerUpright, centerInverted, gravT);

            _glueInteriorTr.localPosition = new Vector3(0f, centerY, 0f);
            _glueInteriorTr.localRotation = Quaternion.identity;
            _glueInteriorTr.localScale = new Vector3(innerDiam, liqH * 0.5f, innerDiam);

            if (_glueInteriorCapTr != null)
            {
                // Rounded glossy meniscus on the free air-facing surface of the liquid
                float surfUpright = cavMaxY - liqH;
                float surfInverted = cavMinY + liqH;
                float surfY = Mathf.Lerp(surfUpright, surfInverted, gravT);
                _glueInteriorCapTr.localPosition = new Vector3(0f, surfY, 0f);
                _glueInteriorCapTr.localRotation = Quaternion.identity;
                _glueInteriorCapTr.localScale = new Vector3(innerDiam * 0.99f, 0.0075f + Mathf.Abs(squeezeSlosh), innerDiam * 0.99f);
            }
        }

        private void UpdateGlueStreamVisuals(bool activelySqueezing, bool hittingGroove)
        {
            UpdateGlueInteriorLiquid(activelySqueezing);
            if (_glueStreamTr == null || _glueStreamMesh == null || SecondaryAnimatedPart == null) return;

            Vector3 tipLocal = SecondaryAnimatedPart.localPosition;
            if (!_glueLagInitialized || !_isHoldingGlueBottle)
            {
                _glueStreamLagX = tipLocal.x;
                _glueStreamLagZ = tipLocal.z;
                _glueLagInitialized = _isHoldingGlueBottle;
            }
            else
            {
                // Viscous liquid trailing lag: landing point trails gently behind moving nozzle like thick honey!
                _glueStreamLagX = Mathf.Lerp(_glueStreamLagX, tipLocal.x, Time.deltaTime * 11f);
                _glueStreamLagZ = Mathf.Lerp(_glueStreamLagZ, tipLocal.z, Time.deltaTime * 11f);
            }

            bool showStream = _glueStream01 > 0.02f && _isHoldingGlueBottle;
            _glueStreamTr.gameObject.SetActive(showStream);

            float woodTopLocalY = (SlotAnchor != null ? SlotAnchor.localPosition.y : 0.05f) + 0.0148f;
            float targetEndY = hittingGroove ? woodTopLocalY : (tipLocal.y - 0.046f);
            float startY = tipLocal.y + 0.003f; // Clings slightly up into nozzle mouth
            float curEndY = Mathf.Lerp(startY - 0.006f, targetEndY, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_glueStream01 * 1.25f)));

            if (showStream)
            {
                Vector3 p0 = new Vector3(tipLocal.x, startY, tipLocal.z);
                Vector3 p2 = new Vector3(_glueStreamLagX, curEndY, _glueStreamLagZ);
                Vector3 p1 = new Vector3(
                    Mathf.Lerp(p0.x, p2.x, 0.35f),
                    Mathf.Lerp(p0.y, p2.y, 0.55f),
                    Mathf.Lerp(p0.z, p2.z, 0.35f));

                float pressureScale = Mathf.Lerp(0.80f, 1.25f, _pressure);
                // When stopping, the middle waist pinches thin like real viscous honey before snapping cleanly!
                float pinchFactor = Mathf.Pow(_glueStream01, 1.35f);

                for (int r = 0; r < GlueStreamRings; r++)
                {
                    float t = r / (float)(GlueStreamRings - 1);
                    float omt = 1f - t;
                    // Quadratic Bezier center curve
                    Vector3 center = omt * omt * p0 + 2f * omt * t * p1 + t * t * p2;

                    // Hourglass viscous honey profile: wide at nozzle mouth (t=0) -> slender glossy waist (t~0.5) -> wide wet pool flare (t=1)
                    float topFlare = Mathf.Exp(-t * 6.5f) * 0.0034f;
                    float botFlare = (hittingGroove ? Mathf.Exp(-(1f - t) * 7.0f) * 0.0046f : 0f) * _glueStream01;
                    float waist = 0.0024f * pressureScale * pinchFactor;
                    float wave = 1f + Mathf.Sin(t * 9.5f - Time.time * 12f) * 0.11f;
                    float rad = Mathf.Max(0.0005f, (waist + topFlare + botFlare) * wave);

                    for (int c = 0; c < GlueStreamRad; c++)
                    {
                        float ang = (c / (float)GlueStreamRad) * Mathf.PI * 2f;
                        float cx = Mathf.Cos(ang) * rad;
                        float cz = Mathf.Sin(ang) * rad;
                        _glueStreamVerts[r * GlueStreamRad + c] = new Vector3(center.x + cx, center.y, center.z + cz);
                    }
                }
                _glueStreamMesh.vertices = _glueStreamVerts;
                _glueStreamMesh.RecalculateNormals();
                _glueStreamMesh.RecalculateBounds();
            }

            if (_glueTipBeadTr != null)
            {
                bool showBead = _isHoldingGlueBottle;
                _glueTipBeadTr.gameObject.SetActive(showBead);
                if (showBead)
                {
                    float bSz = Mathf.Lerp(0.0068f, 0.0108f, _glueStream01);
                    _glueTipBeadTr.localPosition = new Vector3(tipLocal.x, tipLocal.y - bSz * 0.22f, tipLocal.z);
                    _glueTipBeadTr.localScale = new Vector3(bSz, bSz * 1.18f, bSz);
                }
            }

            if (_glueImpactMoundTr != null)
            {
                bool showMound = showStream && hittingGroove && _glueStream01 > 0.25f;
                _glueImpactMoundTr.gameObject.SetActive(showMound);
                if (showMound)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 16f) * 0.10f;
                    float mw = 0.0175f * Mathf.Lerp(0.85f, 1.25f, _pressure) * _glueStream01 * pulse;
                    float mh = 0.0068f * _glueStream01;
                    _glueImpactMoundTr.localPosition = new Vector3(_glueStreamLagX, woodTopLocalY + mh * 0.28f, _glueStreamLagZ);
                    _glueImpactMoundTr.localScale = new Vector3(mw * 1.25f, mh, mw);
                }
            }
        }

        private void StepGlueAndPress(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            // Phase 3: Lid Drop + Diegetic Heavy-Resistance Screw-Press Handle Crank (No Progress Bar!)
            if (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                if (_lidDropT < 1f) return;

                // Must stand on the front working side of the bench to operate the press handle!
                if (player != null && !IsPlayerOnFrontWorkSide(player))
                {
                    if (lmbDown || spaceDown)
                        gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để quay tay cầm ép!", new Color(0.95f, 0.72f, 0.25f));
                    return;
                }

                // If player pressed [Esc] earlier or walked around from the back side, clicking Station 3 enters Focus Mode cleanly!
                if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
                {
                    if (lmbDown)
                        player.EnterFocusMode(this);
                    return;
                }

                // Dry/brittle cedar breaks slightly sooner (0.90 vs 0.94) for authentic woodworking depth!
                float breakLimit = (SlottedItem != null && SlottedItem.WoodMoisture < 0.28f) ? 0.90f : 0.94f;

                // 5-stage physical torque feel:
                // 0..48%: light free spin -> 48..66%: touching wood -> 66..82%: HEAVY sweet spot
                // -> 82..breakLimit: CRACKING DANGER (glue ooze + crack sounds + scar!) -> >=breakLimit: CRUSHED & RUINED!
                float speedMult;
                if (_pressClampProgress < 0.48f)
                    speedMult = 1.45f;
                else if (_pressClampProgress < 0.66f)
                    speedMult = Mathf.Lerp(1.00f, 0.45f, Mathf.InverseLerp(0.48f, 0.66f, _pressClampProgress));
                else if (_pressClampProgress <= 0.82f)
                    speedMult = 0.18f;
                else
                    speedMult = 0.11f;

                float crankDelta = 0f;

                var cam = Camera.main;
                Vector2 mousePos = UnityEngine.InputSystem.Mouse.current != null
                    ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Vector3 handleScreen3 = cam != null
                    ? cam.WorldToScreenPoint(GetPressHandleWorldPos())
                    : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 1f);
                Vector2 handleScreen = new Vector2(handleScreen3.x, handleScreen3.y);
                Vector2 rel = mousePos - handleScreen;

                if (lmbDown)
                {
                    float grabRadiusPx = Mathf.Max(230f, Screen.height * 0.38f);
                    if (handleScreen3.z > 0f && rel.magnitude <= grabRadiusPx)
                    {
                        _isGrabbingPressHandle = true;
                        _pressWasHeld = true;
                        _lastHandleMouseAngleDeg = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
                        PencilRoomAudio.Instance?.PlayScrollTick(1.18f);
                    }
                    else
                    {
                        SetWarning("Hãy đưa con trỏ chuột lên TAY CẦM TRỤC VÍT (vòng tròn) rồi giữ [Chuột trái] xoay theo chiều kim đồng hồ!", 1.1f);
                    }
                }

                bool isUnclampOrCure = _pressState == PressCycleState.CuringGlue || _pressState == PressCycleState.Unclamping;

                if (lmbHeld && _isGrabbingPressHandle)
                {
                    if (rel.magnitude >= 16f)
                    {
                        float curAngle = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
                        float deltaAngle = Mathf.DeltaAngle(_lastHandleMouseAngleDeg, curAngle);
                        _lastHandleMouseAngleDeg = curAngle;
                        // Screen space (+Y up): clockwise drag has negative deltaAngle -> positive cwDeg screws DOWN (+Y Unity)
                        float cwDeg = Mathf.Clamp(-deltaAngle, -36f, 36f);
                        if (Mathf.Abs(cwDeg) > 0.05f)
                        {
                            if (isUnclampOrCure)
                            {
                                // When locked/cured, block accidental clockwise crushing and make counter-clockwise unscrewing crisp & responsive!
                                if (cwDeg < 0f)
                                {
                                    float breakStatic = _pressClampProgress > (_pressLockedForce - 0.08f) ? 0.85f : 1.65f;
                                    crankDelta += (cwDeg / 900f) * breakStatic;
                                }
                                else
                                {
                                    SetWarning("Kẹp đã khóa! Hãy xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp ra!", 0.65f);
                                }
                            }
                            else
                            {
                                crankDelta += cwDeg > 0f
                                    ? (cwDeg / 900f) * speedMult
                                    : (cwDeg / 900f) * 0.95f;
                            }
                        }
                    }
                    else if (Mathf.Abs(rotateAxis) < 0.1f && Mathf.Abs(scrollSteps) < 0.1f)
                    {
                        SetWarning(isUnclampOrCure
                            ? "Kéo chuột rộng ra vòng ngoài tay cầm rồi xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp!"
                            : "Kéo chuột rộng ra vòng ngoài tay cầm rồi xoay theo chiều kim đồng hồ!", 0.45f);
                    }
                }

                if (lmbUp)
                    _isGrabbingPressHandle = false;

                // Keyboard [D]/[A] or Mouse [Scroll] also work cleanly
                if (rotateAxis > 0.1f && !isUnclampOrCure)
                {
                    _pressWasHeld = true;
                    crankDelta += 0.34f * speedMult * dt;
                }
                else if (rotateAxis < -0.1f)
                {
                    crankDelta -= (isUnclampOrCure ? 0.52f : 0.34f) * dt;
                }

                if (scrollSteps > 0.1f && !isUnclampOrCure)
                {
                    _pressWasHeld = true;
                    crankDelta += 0.042f * speedMult;
                }
                else if (scrollSteps < -0.1f)
                {
                    crankDelta -= isUnclampOrCure ? 0.055f : 0.036f;
                }

                if (Mathf.Abs(crankDelta) > 0.0001f)
                {
                    float prevPct = _pressClampProgress;
                    _pressClampProgress = Mathf.Clamp01(_pressClampProgress + crankDelta);
                    _pressVisualProgress = _pressClampProgress;
                    if (crankDelta > 0f)
                    {
                        float res = PressResistance01;
                        _pressRumbleAmp = res;

                        // Distinct tactile seat thump the instant the plate hits the heavy sweet-spot threshold (~66%)!
                        if (!_pressHeavyCuePlayed && _pressClampProgress >= 0.66f)
                        {
                            _pressHeavyCuePlayed = true;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.88f);
                            gm.Player?.AddCameraImpulse(0.014f);
                            EmitColoredParticles(new Color(0.86f, 0.78f, 0.62f), 5);
                        }

                        // Cracking danger warning (~82%): audible wood crack + visible crack scar + golden honey glue oozing!
                        if (!_pressCrackWarnPlayed && _pressClampProgress >= 0.82f)
                        {
                            _pressCrackWarnPlayed = true;
                            PencilRoomAudio.Instance?.PlayKnotTick();
                            PencilRoomAudio.Instance?.PlayWoodBump(0.95f);
                            gm.Player?.AddCameraImpulse(0.020f);
                            if (SlottedItem != null)
                            {
                                SlottedItem.ShowLiveCrackScar = true;
                                SlottedItem.RefreshVisuals();
                            }
                            EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 6);
                            SetWarning("RĂNG RẮC!! GỖ SẮP VỠ — XOAY NGƯỢC LẠI NGAY KẺO NÁT PHÔI!", 1.2f);
                        }

                        // Lower, heavier mechanical pitch as torque increases
                        if (Mathf.FloorToInt(_pressClampProgress * 22f) != Mathf.FloorToInt(prevPct * 22f))
                            PencilRoomAudio.Instance?.PlayScrollTick(Mathf.Lerp(1.18f, 0.54f, res));

                        if (_pressClampProgress >= 0.48f && Random.value < (0.18f + res * 0.28f))
                            PencilRoomAudio.Instance?.PlayWoodBump(0.32f + res * 0.62f);

                        if (gm.Player != null && res > 0.10f)
                            gm.Player.AddCameraImpulse(0.0046f * res);

                        // Rapid wood-creak ticks + golden amber glue squeezing out in the cracking zone (>82%)!
                        if (_pressClampProgress >= 0.82f)
                        {
                            if (Random.value < 0.36f)
                            {
                                EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 3);
                                PencilRoomAudio.Instance?.PlayPaintDrip();
                            }
                            if (Random.value < 0.24f)
                                PencilRoomAudio.Instance?.PlayKnotTick();
                        }
                    }
                    else
                    {
                        if (_pressClampProgress < 0.64f) _pressHeavyCuePlayed = false;
                        if (_pressClampProgress < 0.80f)
                        {
                            _pressCrackWarnPlayed = false;
                            if (SlottedItem != null && !SlottedItem.IsWoodRuined && SlottedItem.ShowLiveCrackScar)
                            {
                                SlottedItem.ShowLiveCrackScar = false;
                                SlottedItem.RefreshVisuals();
                            }
                        }
                        if (Mathf.FloorToInt(_pressClampProgress * 22f) != Mathf.FloorToInt(prevPct * 22f))
                            PencilRoomAudio.Instance?.PlayScrollTick(1.05f);
                    }
                }

                if (SlottedItem != null)
                {
                    // Compress the wood only after the descending PressPlate physically makes contact (~48% stroke)
                    float contactT = Mathf.InverseLerp(0.48f, 1.0f, _pressClampProgress);
                    float squash = 1f - contactT * 0.22f;
                    SlottedItem.transform.localScale = new Vector3(1f, squash, 1f + contactT * 0.08f);
                }

                // === CASE A: Unclamping (after glue dries OR player forces open early during CuringGlue) ===
                if (isUnclampOrCure)
                {
                    // Plate has been unscrewed cleanly off the pencil (<= 14% stroke) -> finish Phase 3 & evaluate!
                    if (_pressClampProgress <= 0.14f)
                    {
                        bool openedEarly = _pressCureProgress < 1f;
                        bool overPressed = _pressLockedForce >= 0.82f;
                        bool sweetSpot = _pressLockedForce >= 0.66f && _pressLockedForce < 0.82f;

                        _pressVisualProgress = _pressClampProgress;
                        _pressHoldImpactTimer = 0f;
                        _pressRumbleAmp = 0f;
                        _isGrabbingPressHandle = false;
                        _pressHeavyCuePlayed = false;
                        _pressCrackWarnPlayed = false;
                        _pressClampPending = false;
                        _pressState = PressCycleState.None;
                        _pressWasHeld = false;
                        _pressClampProgress = 0f;

                        if (SlottedItem != null)
                        {
                            SlottedItem.transform.localScale = Vector3.one;
                            SlottedItem.transform.localRotation = Quaternion.identity;
                            SlottedItem.LiveGlueFill = 0f;
                            SlottedItem.ResetGlueSegs();
                            SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                        }
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.Player?.AddCameraImpulse(0.018f);
                        EmitColoredParticles(overPressed ? new Color(0.92f, 0.65f, 0.14f) : new Color(0.92f, 0.88f, 0.78f), 10);
                        player?.ExitFocusMode();

                        if (openedEarly)
                        {
                            SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 4);
                            gm.TriggerImpactStamp("MỞ KẸP SỚM — KEO CHƯA KHÔ!", new Color(0.95f, 0.58f, 0.22f), false, true);
                            gm.NotifyToast("Mở kẹp khi keo chưa kịp khô khiến mép dính yếu! Bấm [E] lấy phôi qua Trạm 4.", new Color(0.95f, 0.65f, 0.25f));
                        }
                        else if (sweetSpot)
                        {
                            gm.Profile.Credits += 15;
                            SlottedItem.Quality.Intactness = Mathf.Min(10, SlottedItem.Quality.Intactness + 1);
                            gm.TriggerImpactStamp("ÉP KHÍT & KHÔ KEO HOÀN HẢO! +15 Cr", new Color(0.32f, 0.94f, 0.60f), true);
                            gm.NotifyToast("Ép chuẩn lực & chờ keo khô hoàn hảo! Bấm [E] lấy phôi qua Trạm 4 (Tiện tròn thân bút).", new Color(0.32f, 0.92f, 0.58f));
                        }
                        else if (overPressed)
                        {
                            SlottedItem.Quality.GlueOverflow = true;
                            SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(3, SlottedItem.Quality.SurfaceSmoothness - 3);
                            SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 3);
                            gm.TriggerImpactStamp("VẶN QUÁ TAY — NỨT MÉP & XÌ KEO!", new Color(0.95f, 0.45f, 0.25f), false, true);
                            gm.NotifyToast("Lúc khóa kẹp vặn hơi quá tay làm xì keo & rạn mép gỗ! Bấm [E] lấy qua Trạm 4 mài lại.", new Color(0.95f, 0.55f, 0.25f));
                        }
                        else
                        {
                            SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                            gm.TriggerImpactStamp("ÉP HƠI NON!", new Color(0.95f, 0.76f, 0.28f), false);
                            gm.NotifyToast("Lúc khóa kẹp lực hơi lỏng — nắp chưa ép sát hẳn. Bấm [E] mang qua Trạm 4.", new Color(0.95f, 0.76f, 0.28f));
                        }
                        SlottedItem.RefreshVisuals();
                    }
                    return;
                }

                // === CASE B: Tightening — releasing [LMB] NEVER auto-locks! Only [Space] locks & starts 5s glue cure,
                // while forcing past breakLimit CRUSHES & RUINS the pencil immediately! ===
                if (_pressClampProgress >= breakLimit)
                {
                    _pressVisualProgress = _pressClampProgress;
                    _pressHoldImpactTimer = 0.22f;
                    _pressRumbleAmp = 0f;
                    _isGrabbingPressHandle = false;
                    _pressHeavyCuePlayed = false;
                    _pressCrackWarnPlayed = false;
                    _pressClampPending = false;
                    _pressState = PressCycleState.None;
                    _pressWasHeld = false;
                    _pressClampProgress = 0f;

                    if (SlottedItem != null)
                    {
                        SlottedItem.IsWoodRuined = true;
                        SlottedItem.ShowLiveCrackScar = true;
                        SlottedItem.Quality.WoodCracked = true;
                        SlottedItem.Quality.LeadMisaligned = true;
                        SlottedItem.Quality.GlueOverflow = true;
                        SlottedItem.Quality.Intactness = 1;
                        SlottedItem.Quality.Straightness = 2;
                        SlottedItem.LiveGlueFill = 0f;
                        SlottedItem.ResetGlueSegs();
                        SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                        // Visibly crushed, flattened, and twisted wreck under the press!
                        SlottedItem.transform.localScale = new Vector3(1.04f, 0.56f, 1.24f);
                        SlottedItem.transform.localRotation = Quaternion.Euler(0f, 8f, -5f);
                        SlottedItem.RefreshVisuals();
                    }
                    PencilRoomAudio.Instance?.PlayCrackError();
                    PencilRoomAudio.Instance?.PlayGraphiteSnap();
                    gm.Player?.AddCameraImpulse(0.045f);
                    EmitColoredParticles(new Color(0.56f, 0.36f, 0.20f), 14); // Brown cedar splinters
                    EmitColoredParticles(new Color(0.14f, 0.14f, 0.16f), 10); // Snapped black graphite core
                    EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 10); // Burst golden honey glue
                    player?.ExitFocusMode();
                    gm.TriggerImpactStamp("RẮC!! ÉP QUÁ CHẶT — NÁT VỠ PHÔI BÚT!", new Color(0.96f, 0.20f, 0.16f), false, true);
                    gm.NotifyToast("Ép quá chặt làm gãy nát lõi chì & vỡ toác gỗ! Bấm [E] lấy phôi hỏng vứt vào Thùng Phế Liệu (màu xanh)!", new Color(0.98f, 0.32f, 0.24f));
                    return;
                }

                if (spaceDown)
                {
                    if (_pressClampProgress < 0.48f)
                    {
                        SetWarning("Tấm ép chưa chạm chặt nắp gỗ! Hãy nắm tay cầm xoay theo chiều kim đồng hồ cho đến khi NẶNG CHẮC TAY rồi bấm [Space]!", 1.2f);
                        return;
                    }
                    // Lock the screw clamp at current torque & start 5s background glue curing (player free to multitask!)
                    _pressLockedForce = _pressClampProgress;
                    _pressCureProgress = 0f;
                    _pressState = PressCycleState.CuringGlue;
                    _isGrabbingPressHandle = false;
                    _pressRumbleAmp = 0f;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.016f);
                    EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 5);
                    player?.ExitFocusMode();
                    gm.TriggerImpactStamp("ĐÃ KHÓA KẸP — CHỜ KEO KHÔ (5s)!", new Color(0.32f, 0.88f, 0.96f), true);
                    gm.NotifyToast("Đã khóa kẹp chờ keo khô (~5 giây)! Bạn có thể đi làm việc khác rồi quay lại xoay NGƯỢC tay cầm mở kẹp!", new Color(0.45f, 0.90f, 0.98f));
                }
                return;
            }

            if (SlottedItem.Stage == PencilStage.Grooved)
            {
                if (lmbHeld)
                    gm.NotifyToast("Chưa gắn ruột chì! Mang [Lõi Chì đã nung] lại bấm [E] gắn vào rãnh trước.", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (SlottedItem.Stage == PencilStage.Glued || SlottedItem.Stage == PencilStage.Assembled)
                return;

            if (SlottedItem.Stage != PencilStage.LeadFitted || _leadFitAnimActive) return;

            // Must stand on the front working side of the bench to apply glue!
            if (player != null && !IsPlayerOnFrontWorkSide(player))
            {
                if (lmbDown || spaceDown)
                    gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo!", new Color(0.95f, 0.72f, 0.25f));
                return;
            }
            if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
            {
                if (lmbDown)
                    player.EnterFocusMode(this);
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.08f, 0.30f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.8f + _pressure * 0.4f);
            }

            if (spaceDown && _glueCoverage >= 0.70f)
            {
                FinalizeGlueStep(gm, player);
                return;
            }

            var glueCam = Camera.main;
            Vector2 glueMousePos = UnityEngine.InputSystem.Mouse.current != null
                ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // Step A: Glue bottle rests upright on the workbench until the player clicks it with the mouse to pick it up!
            if (!_isHoldingGlueBottle)
            {
                if (lmbDown)
                {
                    Vector3 bottleWorld = GetGlueBottleWorldPos();
                    Vector3 bottleScreen = glueCam != null
                        ? glueCam.WorldToScreenPoint(bottleWorld)
                        : new Vector3(Screen.width * 0.35f, Screen.height * 0.5f, 1f);
                    float distPx = Vector2.Distance(glueMousePos, new Vector2(bottleScreen.x, bottleScreen.y));
                    float grabRadiusPx = Mathf.Max(150f, Screen.height * 0.24f);
                    if (bottleScreen.z > 0f && distPx <= grabRadiusPx)
                    {
                        _isHoldingGlueBottle = true;
                        PencilRoomAudio.Instance?.PlayWoodBump(0.42f);
                        PencilRoomAudio.Instance?.PlayScrollTick(1.18f);
                        gm.NotifyToast("Đã cầm lọ keo! Di chuột dọc các CHẤM VÀNG + Giữ [Chuột phải] (hoặc [F]) để bóp keo ra!", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        SetWarning("Hãy đưa chuột CLICK [Chuột trái] vào LỌ KEO đặt trên bàn bên trái để cầm lên!", 1.1f);
                    }
                }
                return;
            }

            // [Chuột trái] is ONLY for picking up / putting down the glue bottle
            if (lmbDown)
            {
                _isHoldingGlueBottle = false;
                _isSqueezingGlue = false;
                _isSqueezingInAir = false;
                PencilRoomAudio.Instance?.PlayWoodBump(0.35f);
                return;
            }

            // Step B: Move the held 3D glue bottle 1:1 with the mouse cursor projected onto the wood groove plane!
            if (glueCam != null && SlotAnchor != null)
            {
                Ray mRay = glueCam.ScreenPointToRay(glueMousePos);
                Plane workPlane = new Plane(Vector3.up, SlotAnchor.position + Vector3.up * 0.024f);
                if (workPlane.Raycast(mRay, out float enterDist))
                {
                    Vector3 hitWorld = mRay.GetPoint(enterDist);
                    Vector3 hitLocal = transform.InverseTransformPoint(hitWorld);
                    _glueNozzleX = Mathf.Clamp(hitLocal.x - _glueWorkBaseLocalPos.x, -0.25f, 0.19f);
                    _glueNozzleZ = Mathf.Clamp(hitLocal.z - _glueWorkBaseLocalPos.z, -0.11f, 0.11f);
                }
            }
            if (Mathf.Abs(rotateAxis) > 0.1f)
                _glueNozzleX = Mathf.Clamp(_glueNozzleX + rotateAxis * 0.24f * dt, -0.14f, 0.14f);

            // Dedicated squeeze button: hold [Chuột phải] (RMB) or [F] to squeeze glue out!
            bool squeezeHeld = rmbHeld || (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.isPressed);
            if (!squeezeHeld) return;

            bool overGroove = _glueNozzleX >= -0.148f && _glueNozzleX <= 0.148f && Mathf.Abs(_glueNozzleZ) <= 0.056f;
            if (!overGroove)
            {
                _isSqueezingInAir = true;
                PencilRoomAudio.Instance?.PlayGlueSquirt(0.35f);
                SetWarning("Đưa đầu vòi lọ keo vào sát các CHẤM VÀNG dọc rãnh gỗ rồi giữ [Chuột phải / F] bóp keo!", 0.45f);
                return;
            }

            _isSqueezingGlue = true;
            if (gm.Profile.GlueStock <= 0) gm.Profile.GlueStock = 99;

            int gSeg = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(-0.132f, 0.132f, _glueNozzleX) * 10f), 0, 9);
            float flowRate = Mathf.Lerp(3.2f, 4.8f, _pressure);
            SlottedItem.GlueSegFill[gSeg] = Mathf.Clamp(SlottedItem.GlueSegFill[gSeg] + flowRate * dt, 0f, 1.45f);
            if (SlottedItem.GlueSegFill[gSeg] >= 0.18f)
                _glueSegMask |= (1 << gSeg);
            // Soft brush feathering so a brisk continuous mouse sweep leaves no accidental gaps
            if (gSeg > 0 && SlottedItem.GlueSegFill[gSeg - 1] < 0.55f)
            {
                SlottedItem.GlueSegFill[gSeg - 1] = Mathf.Min(0.75f, SlottedItem.GlueSegFill[gSeg - 1] + flowRate * 0.45f * dt);
                if (SlottedItem.GlueSegFill[gSeg - 1] >= 0.18f) _glueSegMask |= (1 << (gSeg - 1));
            }
            if (gSeg < 9 && SlottedItem.GlueSegFill[gSeg + 1] < 0.55f)
            {
                SlottedItem.GlueSegFill[gSeg + 1] = Mathf.Min(0.75f, SlottedItem.GlueSegFill[gSeg + 1] + flowRate * 0.45f * dt);
                if (SlottedItem.GlueSegFill[gSeg + 1] >= 0.18f) _glueSegMask |= (1 << (gSeg + 1));
            }

            int covered = CountBits(_glueSegMask);
            _glueCoverage = covered / 10f;
            float sum = 0f;
            bool anyOver = false;
            for (int i = 0; i < 10; i++)
            {
                sum += Mathf.Min(1.2f, SlottedItem.GlueSegFill[i]);
                if (SlottedItem.GlueSegFill[i] > 1.22f) anyOver = true;
            }
            _glueLevel = Mathf.Clamp01(sum / 10f);
            SlottedItem.LiveGlueFill = _glueLevel;
            PencilRoomAudio.Instance?.PlayGlueSquirt(_glueLevel);
            if (Random.value < 0.18f)
                EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 1);

            if (anyOver)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SetWarning("ĐỌNG KEO Ở ĐỐT NÀY! Di chuột lướt sang đốt trống bên cạnh!", 0.45f);
            }
            else if (covered >= 7 && covered < 10)
            {
                SetWarning($"Đã rải đều {covered}/10 đốt — bôi nốt cho kín 10/10 hoặc bấm [Space]!", 0.4f);
            }

            SlottedItem.RefreshVisuals();

            if (covered >= 9)
                FinalizeGlueStep(gm, player);
        }

        private void FinalizeGlueStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.GlueStock <= 0) return;
            gm.Profile.GlueStock--;

            _isHoldingGlueBottle = false;
            _isSqueezingGlue = false;
            // Keep Stage = Glued & white glue beads visible so player brings the 2nd grooved wood half to cap it!
            SlottedItem.Stage = PencilStage.Glued;
            SlottedItem.LiveGlueFill = Mathf.Max(0.75f, _glueLevel);
            SlottedItem.RefreshVisuals();
            player?.ExitFocusMode();

            if (SlottedItem.Quality.GlueOverflow)
            {
                SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(4, SlottedItem.Quality.SurfaceSmoothness - 2);
                PencilRoomAudio.Instance?.PlayPaintDrip();
                gm.TriggerImpactStamp("KEO HƠI TRÀN MÉP!", new Color(0.95f, 0.48f, 0.25f), false, true);
                gm.NotifyToast("Đã bôi keo! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi mang sang Trạm 3 [E] úp nắp lên!", new Color(0.95f, 0.65f, 0.28f));
            }
            else if (_glueCoverage < 0.80f)
            {
                SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 2);
                PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                gm.TriggerImpactStamp("KEO HƠI THIẾU!", new Color(0.95f, 0.72f, 0.28f), false);
                gm.NotifyToast("Đã bôi keo! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi mang sang Trạm 3 [E] úp nắp lên!", new Color(0.95f, 0.72f, 0.28f));
            }
            else
            {
                gm.Profile.Credits += 10;
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.TriggerImpactStamp("RẢI KEO ĐỀU CHUẨN! +10 Cr", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast("Keo đã rải đều! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi đem về Trạm 3 [E] úp nắp!", new Color(0.32f, 0.92f, 0.58f));
            }
        }
    }
}
