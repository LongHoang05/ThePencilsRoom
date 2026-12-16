using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public partial class WorkStation : MonoBehaviour
    {
        private void EnsurePaintBrushSetup()
        {
            _paintBrushInitialized = true;
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 0 & 1. New metallic PaintTrayGroup + 6 individual PaintCan cans!
            // Reference layout (Image 2): angled left (-108 deg), 6 paint cans across top, Mixing Bay bottom-left, Rinse & Wipe bottom-right!
            var trayGroup = transform.Find("PaintTrayGroup");
            if (trayGroup != null)
            {
                trayGroup.localPosition = new Vector3(-0.20f, 0.008f, 0.02f);
                trayGroup.localRotation = Quaternion.Euler(0f, -108f, 0f);
                if (SlotAnchor != null)
                    SlotAnchor.localPosition = new Vector3(0.14f, 0.068f, 0.06f);
                SetupUsedMetallicPaintCans(trayGroup, litShader);
            }
            else
            {
                // Legacy scene fallback (before running "The Pencil Room -> Build Underground Workshop Scene")
                var trayTr = transform.Find("SM_Station_PaintTray");
                if (trayTr != null)
                {
                    trayTr.localPosition = new Vector3(-0.20f, 0.02f, 0.10f);
                    trayTr.localRotation = Quaternion.Euler(0f, -52f, 0f);
                    var trayRs = trayTr.GetComponentsInChildren<Renderer>(true);
                    if (trayRs.Length > 0)
                    {
                        Bounds tb = trayRs[0].bounds;
                        for (int i = 1; i < trayRs.Length; i++) tb.Encapsulate(trayRs[i].bounds);
                        float curMaxWorld = Mathf.Max(0.001f, tb.size.x, tb.size.y, tb.size.z);
                        float targetWorld = 0.35f * transform.lossyScale.x;
                        if (Mathf.Abs(curMaxWorld - targetWorld) > 0.02f)
                            trayTr.localScale *= (targetWorld / curMaxWorld);
                    }
                }
                if (SlotAnchor != null)
                    SlotAnchor.localPosition = new Vector3(0.06f, 0.062f, 0.04f);

                _paintPotLocalPos[0] = new Vector3(-0.26f, 0.085f, -0.01f);
                _paintPotLocalPos[1] = new Vector3(-0.22f, 0.085f, 0.06f);
                _paintPotLocalPos[2] = new Vector3(-0.17f, 0.085f, 0.13f);
                _paintPotLocalPos[3] = new Vector3(-0.12f, 0.085f, 0.20f);

                var mfs = GetComponentsInChildren<MeshFilter>(true);
                foreach (var mf in mfs)
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || mr.sharedMaterials == null) continue;
                    var mats = mr.sharedMaterials;
                    var mesh = mf.sharedMesh;
                    if (!mesh.isReadable) continue;

                    var verts = mesh.vertices;
                    for (int s = 0; s < mats.Length && s < mesh.subMeshCount; s++)
                    {
                        if (mats[s] == null) continue;
                        string mn = mats[s].name;
                        int potIdx = -1;
                        if (mn.Contains("PotYellow")) potIdx = 0;
                        else if (mn.Contains("PotRed")) potIdx = 1;
                        else if (mn.Contains("PotBlack")) potIdx = 2;
                        else if (mn.Contains("PotTeal")) potIdx = 3;
                        if (potIdx < 0) continue;

                        var tris = mesh.GetTriangles(s);
                        if (tris == null || tris.Length == 0) continue;
                        Vector3 minV = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                        Vector3 maxV = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                        for (int t = 0; t < tris.Length; t++)
                        {
                            Vector3 v = verts[tris[t]];
                            if (v.x < minV.x) minV.x = v.x;
                            if (v.y < minV.y) minV.y = v.y;
                            if (v.z < minV.z) minV.z = v.z;
                            if (v.x > maxV.x) maxV.x = v.x;
                            if (v.y > maxV.y) maxV.y = v.y;
                            if (v.z > maxV.z) maxV.z = v.z;
                        }
                        Vector3 topCenterMesh = new Vector3((minV.x + maxV.x) * 0.5f, maxV.y, (minV.z + maxV.z) * 0.5f);
                        Vector3 worldTop = mf.transform.TransformPoint(topCenterMesh);
                        _paintPotLocalPos[potIdx] = transform.InverseTransformPoint(worldTop);
                        _paintPotsInitialized = true;
                    }
                }
                if (!_paintPotsInitialized)
                    _paintPotsInitialized = true;
            }

            // 2. Normalize SM_Tool_PaintBrush inside AnimatedLeverOrHead so bristle tip sits at exact local (0,0,0)!
            if (AnimatedLeverOrHead == null) return;

            _paintBrushRestLocalPos = new Vector3(0.33f, 0.032f, 0.03f);
            _paintBrushRestLocalRot = Quaternion.Euler(0f, -12f, -82f);
            _baseToolLocalPos = _paintBrushRestLocalPos;
            _baseToolLocalRot = _paintBrushRestLocalRot;
            _capturedToolOrigin = true;

            // Reset pivot temporarily to identity so world-bounds normalization is exact
            AnimatedLeverOrHead.localPosition = Vector3.zero;
            AnimatedLeverOrHead.localRotation = Quaternion.identity;
            AnimatedLeverOrHead.localScale = Vector3.one;

            if (AnimatedLeverOrHead.childCount > 0)
            {
                Transform holder = AnimatedLeverOrHead.GetChild(0);
                holder.localPosition = Vector3.zero;
                holder.localRotation = Quaternion.identity;
                holder.localScale = Vector3.one;

                var rs = holder.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds wb = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) wb.Encapsulate(rs[i].bounds);
                    Vector3 localMin = AnimatedLeverOrHead.InverseTransformPoint(wb.min);
                    Vector3 localMax = AnimatedLeverOrHead.InverseTransformPoint(wb.max);
                    Vector3 localSize = new Vector3(
                        Mathf.Abs(localMax.x - localMin.x),
                        Mathf.Abs(localMax.y - localMin.y),
                        Mathf.Abs(localMax.z - localMin.z));
                    float maxDim = Mathf.Max(0.001f, localSize.x, localSize.y, localSize.z);
                    float targetLen = 0.165f;
                    float sc = targetLen / maxDim;
                    holder.localScale = Vector3.one * sc;

                    // Recompute after scaling and snap bristle tip (min.y) cleanly to local (0,0,0)
                    Bounds sb = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                    Vector3 cLoc = AnimatedLeverOrHead.InverseTransformPoint(sb.center);
                    float minYLoc = AnimatedLeverOrHead.InverseTransformPoint(new Vector3(sb.center.x, sb.min.y, sb.center.z)).y;
                    holder.localPosition += new Vector3(-cLoc.x, -minYLoc, -cLoc.z);

                    // Polish handle & replace flat stubby GLB bristle cylinder with a sculpted, bendable soft artist bristle tuft!
                    float ferruleBottomY = 0.0115f;
                    float ferruleRadius = 0.0062f;

                    foreach (var r in rs)
                    {
                        if (r == null) continue;
                        string rn = r.name;
                        if (rn.Contains("Bristle") || (r.sharedMaterial != null && r.sharedMaterial.name.Contains("BrushTip")))
                        {
                            // Measure exact ferrule junction from the original bristle mesh, then hide the rigid stubby cylinder
                            Bounds brb = r.bounds;
                            Vector3 bTopLoc = AnimatedLeverOrHead.InverseTransformPoint(new Vector3(brb.center.x, brb.max.y, brb.center.z));
                            Vector3 bMinLoc = AnimatedLeverOrHead.InverseTransformPoint(brb.min);
                            Vector3 bMaxLoc = AnimatedLeverOrHead.InverseTransformPoint(brb.max);
                            ferruleBottomY = Mathf.Max(0.008f, bTopLoc.y);
                            ferruleRadius = Mathf.Clamp(Mathf.Abs(bMaxLoc.x - bMinLoc.x) * 0.44f, 0.0045f, 0.0085f);
                            r.enabled = false;
                        }
                        else
                        {
                            var instMat = new Material(r.sharedMaterial);
                            r.sharedMaterial = instMat;
                            // Matte vintage workshop wood handle (not shiny plastic!)
                            SetGlbRoughness(instMat, 0.80f);
                            if (instMat.HasProperty("metallicFactor")) instMat.SetFloat("metallicFactor", 0f);
                            if (instMat.HasProperty("_Metallic")) instMat.SetFloat("_Metallic", 0f);
                        }
                    }

                    // Lift handle slightly so our sculpted soft bristles have natural artist-brush length (~2.3cm local)
                    // while keeping the very tip of the soft bristles anchored cleanly at local (0, 0, 0)!
                    _softBristleLen = 0.023f;
                    float liftDelta = _softBristleLen - ferruleBottomY;
                    holder.localPosition += new Vector3(0f, liftDelta, 0f);

                    BuildSoftBendableBristles(litShader, _softBristleLen, ferruleRadius);
                }
            }

            // 3. Create paint surface ripple ring for realistic dipping feedback on the 4 pots
            Shader ripShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var ripGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ripGo.name = "PaintPotRippleRing";
            Destroy(ripGo.GetComponent<Collider>());
            ripGo.transform.SetParent(transform, false);
            ripGo.transform.localScale = Vector3.zero;
            _paintRippleMat = new Material(ripShader);
            if (_paintRippleMat.HasProperty("_Surface")) _paintRippleMat.SetFloat("_Surface", 1f);
            if (_paintRippleMat.HasProperty("_Smoothness")) _paintRippleMat.SetFloat("_Smoothness", 0.95f);
            _paintRippleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _paintRippleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _paintRippleMat.SetInt("_ZWrite", 0);
            _paintRippleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _paintRippleMat.renderQueue = 3000;
            ripGo.GetComponent<Renderer>().sharedMaterial = _paintRippleMat;
            ripGo.SetActive(false);
            _paintRippleRing = ripGo.transform;

            // Place brush in resting pose on workbench
            AnimatedLeverOrHead.localPosition = _paintBrushRestLocalPos;
            AnimatedLeverOrHead.localRotation = _paintBrushRestLocalRot;
            UpdatePaintBrushTipVisuals();
        }

        private void SetupUsedMetallicPaintCans(Transform trayGroup, Shader litShader)
        {
            // 1. Upgrade metal PaintTray sheen (bright brushed steel workshop tray — metallic 0.58 avoids going black in dark room!)
            var trayMeshRoot = trayGroup.Find("SM_Station_PaintTray");
            if (trayMeshRoot != null)
            {
                foreach (var r in trayMeshRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    var tMat = new Material(r.sharedMaterial);
                    r.sharedMaterial = tMat;
                    SetGlbMetallicAndRoughness(tMat, 0.58f, 0.36f);
                }
            }

            string[] canNames =
            {
                "PaintCan_Yellow", "PaintCan_Red", "PaintCan_White",
                "PaintCan_Green",  "PaintCan_Teal", "PaintCan_Black"
            };
            int[] seeds = { 13, 37, 59, 71, 109, 149 };

            // Exact laser-measured inner bay slots for the 6 chunky cans inside SM_Station_PaintTray (X: 0.016..0.126, Z: -0.084..0.084, floor Y=0.005)
            Vector3[] exactCanSlots =
            {
                new Vector3(0.0435f, 0.006f,  0.0555f),
                new Vector3(0.0985f, 0.006f,  0.0555f),
                new Vector3(0.0435f, 0.006f,  0.0000f),
                new Vector3(0.0985f, 0.006f,  0.0000f),
                new Vector3(0.0435f, 0.006f, -0.0555f),
                new Vector3(0.0985f, 0.006f, -0.0555f)
            };

            for (int i = 0; i < canNames.Length; i++)
            {
                var canTr = trayGroup.Find(canNames[i]);
                if (canTr == null && i == 2) canTr = trayGroup.Find("PaintCan_Orange"); // Works immediately before scene rebuild!
                if (canTr == null) continue;

                // Enforce exact snug non-clipping position & target chunky radius (0.0244 = max safe fit inside 0.110 bay!)
                canTr.localPosition = exactCanSlots[i];

                Color paintCol = PencilItem.GetUnityColor(PaintPotOrder[i]);
                float canH = 0.056f;
                float canR = 0.0244f;

                // Measure EXACT unrotated cylinder height & radius from Mesh.bounds (NEVER rotated world AABB which inflates by sqrt(2)!)
                var canMf = canTr.GetComponentInChildren<MeshFilter>(true);
                if (canMf != null && canMf.sharedMesh != null)
                {
                    Bounds mb = canMf.sharedMesh.bounds;
                    float relScaleY = Mathf.Abs(canMf.transform.lossyScale.y) / Mathf.Max(0.0001f, Mathf.Abs(canTr.lossyScale.y));
                    float relScaleX = Mathf.Abs(canMf.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(canTr.lossyScale.x));
                    float rawR = mb.size.x * relScaleX * 0.5f;
                    if (rawR > 0.001f && Mathf.Abs(rawR - 0.0244f) > 0.0005f)
                    {
                        float factor = 0.0244f / rawR;
                        canTr.localScale *= factor;
                        relScaleX *= factor;
                        relScaleY *= factor;
                    }
                    canH = Mathf.Clamp(mb.size.y * relScaleY, 0.032f, 0.095f);
                    canR = Mathf.Clamp(mb.size.x * relScaleX * 0.5f, 0.015f, 0.026f);
                }

                // Bright silvery galvanized tin metal (metallic 0.64 + roughness 0.30 keeps crisp metallic highlights without turning black in underground lighting!)
                var canRs = canTr.GetComponentsInChildren<Renderer>(true);
                foreach (var r in canRs)
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    var m = new Material(r.sharedMaterial);
                    r.sharedMaterial = m;
                    SetGlbMetallicAndRoughness(m, 0.64f, 0.30f);
                    Color tinTint = new Color(0.96f, 0.97f, 0.99f, 1f);
                    if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", tinTint);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinTint);
                }

                float innerR = canR * 0.775f;
                float liquidY = canH * 0.855f;

                // 2. Rich glossy swirled liquid paint pool inside the tin can!
                var liqGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                liqGo.name = "PaintLiquidSurface";
                Destroy(liqGo.GetComponent<Collider>());
                liqGo.transform.SetParent(canTr, false);
                liqGo.transform.localPosition = new Vector3(0f, liquidY, 0f);
                liqGo.transform.localScale = new Vector3(innerR * 2.02f, 0.0018f, innerR * 2.02f);
                var liqMat = new Material(litShader);
                var liqTex = CreateLiquidPaintSwirlTex(paintCol, seeds[i]);
                if (liqMat.HasProperty("_BaseMap")) liqMat.SetTexture("_BaseMap", liqTex);
                if (liqMat.HasProperty("_MainTex")) liqMat.SetTexture("_MainTex", liqTex);
                if (liqMat.HasProperty("_BaseColor")) liqMat.SetColor("_BaseColor", Color.white);
                if (liqMat.HasProperty("_Metallic")) liqMat.SetFloat("_Metallic", 0.02f);
                if (liqMat.HasProperty("_Smoothness")) liqMat.SetFloat("_Smoothness", 0.78f);
                liqGo.GetComponent<Renderer>().sharedMaterial = liqMat;

                // 3. Used-can effects: exact-fit organic paint drips running down the tin wall + subtle wiped rim!
                BuildUsedPaintCanDrips(canTr, litShader, canH, canR, paintCol, seeds[i]);

                // 4. Subtle dried paint stain ring on the tray floor underneath each used can!
                var stainGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stainGo.name = $"TrayStain_{i}";
                Destroy(stainGo.GetComponent<Collider>());
                stainGo.transform.SetParent(trayGroup, false);
                float offX = Mathf.Sin(seeds[i] * 1.7f) * 0.004f;
                float offZ = Mathf.Cos(seeds[i] * 2.3f) * 0.004f;
                stainGo.transform.localPosition = new Vector3(canTr.localPosition.x + offX, canTr.localPosition.y + 0.0005f, canTr.localPosition.z + offZ);
                stainGo.transform.localScale = new Vector3(canR * 2.25f, 0.0005f, canR * 2.20f);
                var stainMat = CreateTransparentUrpLit(litShader, 0.36f);
                var stainTex = CreateTrayStainTex(paintCol, seeds[i]);
                if (stainMat.HasProperty("_BaseMap")) stainMat.SetTexture("_BaseMap", stainTex);
                if (stainMat.HasProperty("_MainTex")) stainMat.SetTexture("_MainTex", stainTex);
                if (stainMat.HasProperty("_BaseColor")) stainMat.SetColor("_BaseColor", Color.white);
                stainGo.GetComponent<Renderer>().sharedMaterial = stainMat;

                // Record exact brush dip coordinate at liquid surface center!
                Vector3 worldDip = canTr.TransformPoint(new Vector3(0f, liquidY, 0f));
                _paintPotLocalPos[i] = transform.InverseTransformPoint(worldDip);
            }
            _paintPotsInitialized = true;

            // 5. Build the 3 interactive LEFT-TRAY crafting compartments (#1 Color Mixing Bay, #2 Rinse Water Well & Wipe Sponge Pad)!
            SetupLeftTrayCraftingZones(trayGroup, litShader);
        }

        private void SetupLeftTrayCraftingZones(Transform trayGroup, Shader litShader)
        {
            // Exact laser-measured cavity centers of SM_Station_PaintTray.glb (in PaintTrayGroup local space):
            // - Upper-left big bay (Color Mixing):   X [-0.122..-0.008] (ctr -0.065), Z [-0.028..+0.076] (ctr +0.024), floor y=0.015
            // - Lower-left small bay 1 (Rinse Water): X [-0.118..-0.070] (ctr -0.094), Z [-0.078..-0.038] (ctr -0.058), floor y=0.015
            // - Lower-left small bay 2 (Wipe Sponge): X [-0.058..-0.008] (ctr -0.033), Z [-0.080..-0.036] (ctr -0.058), floor y=0.015
            Vector3 mixLocalInTray = new Vector3(-0.065f, 0.0168f, 0.024f);
            Vector3 rinseLocalInTray = new Vector3(-0.094f, 0.0268f, -0.058f);
            Vector3 wipeLocalInTray = new Vector3(-0.033f, 0.0218f, -0.058f);

            _mixBayLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(mixLocalInTray));
            _rinseWellLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(rinseLocalInTray));
            _wipePadLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(wipeLocalInTray));
            _paintZonesReady = true;

            // A. #1 Color Mixing Puddle (hidden until first color is deposited, grows & swirls live as colors mix!)
            var mixGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mixGo.name = "ColorMixPuddle";
            Destroy(mixGo.GetComponent<Collider>());
            mixGo.transform.SetParent(trayGroup, false);
            mixGo.transform.localPosition = mixLocalInTray;
            mixGo.transform.localScale = new Vector3(0.094f, 0.0020f, 0.084f);
            _mixPuddleTex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _mixPuddlePixels = new Color32[64 * 64];
            _mixPuddleMat = CreateTransparentUrpLit(litShader, 0.84f);
            if (_mixPuddleMat.HasProperty("_BaseMap")) _mixPuddleMat.SetTexture("_BaseMap", _mixPuddleTex);
            if (_mixPuddleMat.HasProperty("_MainTex")) _mixPuddleMat.SetTexture("_MainTex", _mixPuddleTex);
            if (_mixPuddleMat.HasProperty("_BaseColor")) _mixPuddleMat.SetColor("_BaseColor", Color.white);
            mixGo.GetComponent<Renderer>().sharedMaterial = _mixPuddleMat;
            mixGo.SetActive(false);
            _mixPuddleTr = mixGo.transform;

            // B. #2 Rinse Water Well — real animated URP water surface shader (ripples, Fresnel shine, interactive brush-dip rings & murkiness!)
            var waterGo = new GameObject("RinseWaterWell");
            waterGo.transform.SetParent(trayGroup, false);
            waterGo.transform.localPosition = rinseLocalInTray;
            waterGo.transform.localRotation = Quaternion.identity;
            waterGo.transform.localScale = Vector3.one;
            var waterMf = waterGo.AddComponent<MeshFilter>();
            waterMf.sharedMesh = CreateSubdividedWaterSurfaceMesh(0.050f, 0.042f, 18, 18);
            var waterMr = waterGo.AddComponent<MeshRenderer>();
            waterMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            waterMr.receiveShadows = true;

            var waterMatAsset = Resources.Load<Material>("Art/M_PaintRinseWater");
            Shader waterShader = Shader.Find("ThePencilRoom/URP_PaintRinseWater");
            if (waterMatAsset != null)
                _rinseWaterMat = new Material(waterMatAsset);
            else if (waterShader != null)
                _rinseWaterMat = new Material(waterShader);
            else
                _rinseWaterMat = CreateTransparentUrpLit(litShader, 0.94f);

            _rinseWaterColor = new Color(0.56f, 0.84f, 0.90f, 0.36f);
            if (_rinseWaterMat.HasProperty("_WaterColor")) _rinseWaterMat.SetColor("_WaterColor", _rinseWaterColor);
            if (_rinseWaterMat.HasProperty("_DeepColor")) _rinseWaterMat.SetColor("_DeepColor", new Color(0.20f, 0.36f, 0.40f, 0.84f));
            if (_rinseWaterMat.HasProperty("_Murkiness")) _rinseWaterMat.SetFloat("_Murkiness", 0f);
            if (_rinseWaterMat.HasProperty("_DipTime")) _rinseWaterMat.SetFloat("_DipTime", -20f);
            if (_rinseWaterMat.HasProperty("_DipStrength")) _rinseWaterMat.SetFloat("_DipStrength", 0f);
            if (_rinseWaterMat.HasProperty("_BaseColor")) _rinseWaterMat.SetColor("_BaseColor", _rinseWaterColor);
            waterMr.sharedMaterial = _rinseWaterMat;

            // C. #2 Wipe Sponge / Rag Pad — dead-center inside mid-left square well with clean margin on all 4 walls!
            var padGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            padGo.name = "WipeSpongePad";
            Destroy(padGo.GetComponent<Collider>());
            padGo.transform.SetParent(trayGroup, false);
            padGo.transform.localPosition = wipeLocalInTray;
            padGo.transform.localScale = new Vector3(0.045f, 0.013f, 0.039f);
            _wipePadTex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _wipePadPixels = new Color32[64 * 64];
            ResetWipePadTexture();
            var padMat = new Material(litShader);
            if (padMat.HasProperty("_BaseMap")) padMat.SetTexture("_BaseMap", _wipePadTex);
            if (padMat.HasProperty("_MainTex")) padMat.SetTexture("_MainTex", _wipePadTex);
            if (padMat.HasProperty("_BaseColor")) padMat.SetColor("_BaseColor", Color.white);
            if (padMat.HasProperty("_Smoothness")) padMat.SetFloat("_Smoothness", 0.14f);
            if (padMat.HasProperty("_Metallic")) padMat.SetFloat("_Metallic", 0f);
            padGo.GetComponent<Renderer>().sharedMaterial = padMat;
        }

        private static Mesh CreateSubdividedWaterSurfaceMesh(float widthX, float depthZ, int segX, int segZ)
        {
            int vx = segX + 1;
            int vz = segZ + 1;
            var verts = new Vector3[vx * vz];
            var norms = new Vector3[vx * vz];
            var uvs = new Vector2[vx * vz];
            var tris = new int[segX * segZ * 6];

            for (int iz = 0; iz < vz; iz++)
            {
                float v = iz / (float)segZ;
                float z = (v - 0.5f) * depthZ;
                for (int ix = 0; ix < vx; ix++)
                {
                    float u = ix / (float)segX;
                    float x = (u - 0.5f) * widthX;
                    int idx = iz * vx + ix;
                    verts[idx] = new Vector3(x, 0f, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(u, v);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int i00 = iz * vx + ix;
                    int i10 = i00 + 1;
                    int i01 = i00 + vx;
                    int i11 = i01 + 1;
                    tris[ti++] = i00; tris[ti++] = i01; tris[ti++] = i10;
                    tris[ti++] = i10; tris[ti++] = i01; tris[ti++] = i11;
                }
            }

            var mesh = new Mesh { name = "RinseWaterSurfaceMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void ResetWipePadTexture()
        {
            if (_wipePadTex == null || _wipePadPixels == null) return;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    // Aged linen/sponge weave texture
                    float weave = ((x + y) % 2 == 0 ? 0.025f : -0.025f) + Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.7f) * 0.03f;
                    float edge = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(y, 63 - y)) / 10f;
                    float ao = Mathf.Lerp(0.84f, 1.0f, Mathf.Clamp01(edge));
                    float r = Mathf.Clamp01((0.76f + weave) * ao);
                    float g = Mathf.Clamp01((0.71f + weave) * ao);
                    float b = Mathf.Clamp01((0.61f + weave) * ao);
                    _wipePadPixels[y * 64 + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        255);
                }
            }
            _wipePadTex.SetPixels32(_wipePadPixels);
            _wipePadTex.Apply(false, false);
        }

        private void SmearColorOnWipePad(Color col)
        {
            if (_wipePadTex == null || _wipePadPixels == null) return;
            int cx = Random.Range(14, 50);
            int cy = Random.Range(14, 50);
            int radX = Random.Range(7, 13);
            int radY = Random.Range(5, 10);
            for (int dy = -radY; dy <= radY; dy++)
            {
                int py = Mathf.Clamp(cy + dy, 0, 63);
                float ny = dy / (float)radY;
                for (int dx = -radX; dx <= radX; dx++)
                {
                    int px = Mathf.Clamp(cx + dx, 0, 63);
                    float nx = dx / (float)radX;
                    float d2 = nx * nx + ny * ny;
                    if (d2 > 1.05f) continue;
                    float a = Mathf.Clamp01((1.05f - d2) * 0.72f);
                    int idx = py * 64 + px;
                    Color32 cur = _wipePadPixels[idx];
                    _wipePadPixels[idx] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.r, col.r * 235f, a)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.g, col.g * 235f, a)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.b, col.b * 235f, a)),
                        255);
                }
            }
            _wipePadTex.SetPixels32(_wipePadPixels);
            _wipePadTex.Apply(false, false);
        }

        private void RefreshMixPuddleVisual()
        {
            if (_mixPuddleTr == null || _mixPuddleTex == null || _mixPuddlePixels == null) return;
            _mixPuddleTr.gameObject.SetActive(_hasMixedPaint);
            if (!_hasMixedPaint) return;

            const int sz = 64;
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float edgeR = 0.86f + 0.09f * Mathf.Sin(ang * 3f + 0.8f) + 0.05f * Mathf.Cos(ang * 5f - 1.1f);
                    float alpha = Mathf.Clamp01((edgeR - r) * 9.5f);
                    // Swirling ribbon between previous deposited color & newly blended color!
                    float swirl = 0.5f + 0.5f * Mathf.Sin(r * 10f - ang * 2f + _mixSwirlPhase);
                    Color c = Color.Lerp(_mixedPaintColor, _mixedPrevColor, swirl * 0.28f) * Mathf.Lerp(1.05f, 0.88f, r);
                    _mixPuddlePixels[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 242f), 0, 255));
                }
            }
            _mixPuddleTex.SetPixels32(_mixPuddlePixels);
            _mixPuddleTex.Apply(false, false);
        }

        private static void SetGlbMetallicAndRoughness(Material mat, float metallic, float roughness)
        {
            if (mat == null) return;
            if (mat.HasProperty("metallicFactor")) mat.SetFloat("metallicFactor", metallic);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            SetGlbRoughness(mat, roughness);
        }

        private static Material CreateTransparentUrpLit(Shader litShader, float smoothness)
        {
            var mat = new Material(litShader);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private static Texture2D CreateLiquidPaintSwirlTex(Color baseCol, int seed)
        {
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    // Gentle stirred paint swirl + darker meniscus shadow near tin wall
                    float swirl = Mathf.Sin(r * 13f - ang * 2f + seed * 0.7f) * 0.055f + Mathf.Cos(r * 21f + ang * 3f + seed) * 0.03f;
                    float wallAo = Mathf.Lerp(1.04f, 0.74f, Mathf.SmoothStep(0.55f, 1.0f, r));
                    float mul = Mathf.Clamp(wallAo + swirl, 0.55f, 1.15f);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.r * mul * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.g * mul * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.b * mul * 255f), 0, 255),
                        255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateTrayStainTex(Color paintCol, int seed)
        {
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            Color dried = paintCol * 0.78f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 0.82f + 0.14f * Mathf.Sin(ang * 3f + seed) + 0.07f * Mathf.Cos(ang * 7f - seed * 0.6f);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - wobble) * 5.5f) * 0.62f;
                    float blotch = (r < wobble && Mathf.Sin(ang * 5f + seed * 1.4f) > 0.35f) ? 0.32f : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(ring, blotch)) * (r < 0.98f ? 1f : 0f);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static void BuildUsedPaintCanDrips(Transform canTr, Shader litShader, float canH, float canR, Color paintCol, int seed)
        {
            // A. Outer metallic-wall used-paint sleeve: organic paint drips running down from the top rim + dried splatters + lower grime
            var sleeveGo = new GameObject("UsedPaintDripSleeve");
            sleeveGo.transform.SetParent(canTr, false);
            sleeveGo.transform.localPosition = Vector3.zero;
            sleeveGo.transform.localRotation = Quaternion.identity;

            var mf = sleeveGo.AddComponent<MeshFilter>();
            var mr = sleeveGo.AddComponent<MeshRenderer>();

            const int segs = 32;
            const int rings = 2; // bottom -> top
            int stride = segs + 1;
            var verts = new Vector3[(rings + 1) * stride];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(rings * segs * 6);
            float sleeveR = canR + 0.00055f;
            float yBot = canH * 0.06f;
            float yTop = canH * 0.995f;

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = Mathf.Lerp(yBot, yTop, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * stride + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * sleeveR, y, Mathf.Sin(ang) * sleeveR);
                    uvs[idx] = new Vector2(u, v);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = (r + 1) * stride + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var mesh = new Mesh { name = "UsedPaintDripMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            // Procedural 128x96 RGBA texture with realistic gravity paint drips, messy wiped rim, brush smudges & faint tin wear!
            const int tw = 128;
            const int th = 96;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[tw * th];

            // Pre-generate 6 distinct drips around the can circumference
            const int dripCount = 6;
            float[] dripU = new float[dripCount];
            float[] dripLen = new float[dripCount];
            float[] dripW = new float[dripCount];
            for (int d = 0; d < dripCount; d++)
            {
                float h1 = Mathf.Abs(Mathf.Sin((seed + d * 17.3f) * 12.9898f) * 43758.5453f) % 1f;
                float h2 = Mathf.Abs(Mathf.Sin((seed + d * 31.7f) * 78.233f) * 19341.123f) % 1f;
                float h3 = Mathf.Abs(Mathf.Sin((seed + d * 53.1f) * 39.425f) * 28413.711f) % 1f;
                dripU[d] = (d + 0.15f + h1 * 0.70f) / dripCount;
                dripLen[d] = Mathf.Lerp(0.16f, 0.62f, h2 * h2); // Mix of short thick rim tears and 1-2 long dramatic drips!
                dripW[d] = Mathf.Lerp(0.018f, 0.042f, h3);
            }

            Color driedPaint = Color.Lerp(paintCol, paintCol * 0.86f, 0.45f);
            Color grimeCol = new Color(0.24f, 0.17f, 0.12f);

            for (int y = 0; y < th; y++)
            {
                float v = y / (float)(th - 1); // 0 = bottom of can, 1 = top metal rim
                for (int x = 0; x < tw; x++)
                {
                    float u = x / (float)tw;
                    float ang = u * Mathf.PI * 2f;

                    // 1. Irregular caked rim collar where artist wipes excess paint off the brush
                    float rimDrop = 0.90f - 0.045f * Mathf.Sin(ang * 4f + seed) - 0.025f * Mathf.Cos(ang * 9f - seed * 1.3f);
                    float paintMask = Mathf.Clamp01((v - rimDrop) / 0.032f);
                    float shade = 1.0f;

                    // 2. Gravity paint drips with bulbous rounded teardrop tips!
                    for (int d = 0; d < dripCount; d++)
                    {
                        float du = Mathf.Abs(u - dripU[d]);
                        if (du > 0.5f) du = 1f - du;
                        float topV = 0.96f;
                        float botV = topV - dripLen[d];
                        if (v >= botV - 0.04f && v <= topV)
                        {
                            float tDown = Mathf.Clamp01((topV - v) / Mathf.Max(0.02f, dripLen[d]));
                            // Narrow waist mid-drip, slightly swollen rounded bead at the very bottom!
                            float bulb = tDown > 0.75f ? Mathf.Lerp(1.0f, 1.32f, Mathf.Sin(((tDown - 0.75f) / 0.25f) * Mathf.PI)) : Mathf.Lerp(1.15f, 0.82f, tDown);
                            float halfW = dripW[d] * bulb * (1f - Mathf.Pow(Mathf.Max(0f, (botV - v) / 0.035f), 2f));
                            if (halfW > 0.001f && du < halfW)
                            {
                                float edge = Mathf.Clamp01((halfW - du) / (halfW * 0.35f));
                                if (edge > paintMask)
                                {
                                    paintMask = edge;
                                    // Subtle 3D ridge highlight down the center of the thick paint drip
                                    float centerNorm = 1f - (du / halfW);
                                    shade = Mathf.Lerp(0.82f, 1.12f, centerNorm);
                                }
                            }
                        }
                    }

                    // 3. Scattered organic paint smudges on the tin wall (no regular dotted grid!)
                    float smA = Mathf.Sin(ang * 3.0f + v * 5.0f + seed * 1.7f) * Mathf.Cos(ang * 5.0f - v * 7.0f + seed * 0.8f);
                    float smB = Mathf.Sin(ang * 7.0f - v * 11.0f + seed * 2.3f);
                    if (v > 0.30f && v < 0.84f && smA > 0.72f && smB > 0.55f)
                    {
                        float sm = Mathf.Clamp01((smA - 0.72f) * 5f) * 0.82f;
                        if (sm > paintMask) { paintMask = sm; shade = 0.94f; }
                    }

                    // 4. Faint workshop patina near the bottom rim
                    float grimeNoise = Mathf.Sin(ang * 5f + seed * 0.9f) * Mathf.Cos(ang * 9f + v * 13f);
                    float grimeMask = (v < 0.16f && grimeNoise > 0.48f) ? Mathf.Clamp01((0.16f - v) * 4.5f) * 0.32f : 0f;

                    Color c;
                    float alpha;
                    if (paintMask >= grimeMask)
                    {
                        c = new Color(
                            Mathf.Clamp01(driedPaint.r * shade),
                            Mathf.Clamp01(driedPaint.g * shade),
                            Mathf.Clamp01(driedPaint.b * shade),
                            1f);
                        alpha = paintMask * 0.95f;
                    }
                    else
                    {
                        c = grimeCol;
                        alpha = grimeMask;
                    }

                    px[y * tw + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            var dripMat = CreateTransparentUrpLit(litShader, 0.58f);
            if (dripMat.HasProperty("_BaseMap")) dripMat.SetTexture("_BaseMap", tex);
            if (dripMat.HasProperty("_MainTex")) dripMat.SetTexture("_MainTex", tex);
            if (dripMat.HasProperty("_BaseColor")) dripMat.SetColor("_BaseColor", Color.white);
            mr.sharedMaterial = dripMat;

            // B. Uneven caked paint crust right on top of the metal rim lip (where brushes are wiped!)
            var rimGo = new GameObject("UsedRimPaintCrust");
            rimGo.transform.SetParent(canTr, false);
            rimGo.transform.localPosition = new Vector3(0f, canH * 0.985f, 0f);
            var rmf = rimGo.AddComponent<MeshFilter>();
            var rmr = rimGo.AddComponent<MeshRenderer>();
            const int rSegs = 28;
            var rVerts = new Vector3[(rSegs + 1) * 2];
            var rTris = new List<int>(rSegs * 6);
            for (int s = 0; s <= rSegs; s++)
            {
                float u = s / (float)rSegs;
                float ang = u * Mathf.PI * 2f;
                // Tight uneven messy paint crust right along the metal rim lip (never protruding past canR!)
                float mess = Mathf.Clamp01(0.45f + 0.45f * Mathf.Sin(ang * 2f + seed) + 0.25f * Mathf.Cos(ang * 5f - seed));
                float rIn = canR * Mathf.Lerp(0.84f, 0.775f, mess);
                float rOut = canR * Mathf.Lerp(0.93f, 1.002f, mess);
                float bumpY = mess * 0.0010f;
                rVerts[s * 2] = new Vector3(Mathf.Cos(ang) * rIn, bumpY, Mathf.Sin(ang) * rIn);
                rVerts[s * 2 + 1] = new Vector3(Mathf.Cos(ang) * rOut, bumpY * 0.6f, Mathf.Sin(ang) * rOut);
            }
            for (int s = 0; s < rSegs; s++)
            {
                int i0 = s * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                rTris.Add(i0); rTris.Add(i2); rTris.Add(i1);
                rTris.Add(i1); rTris.Add(i2); rTris.Add(i3);
            }
            var rMesh = new Mesh { name = "UsedRimCrustMesh" };
            rMesh.vertices = rVerts;
            rMesh.triangles = rTris.ToArray();
            rMesh.RecalculateNormals();
            rmf.sharedMesh = rMesh;

            var crustMat = new Material(litShader);
            if (crustMat.HasProperty("_BaseColor")) crustMat.SetColor("_BaseColor", driedPaint);
            if (crustMat.HasProperty("_Color")) crustMat.SetColor("_Color", driedPaint);
            if (crustMat.HasProperty("_Smoothness")) crustMat.SetFloat("_Smoothness", 0.56f);
            if (crustMat.HasProperty("_Metallic")) crustMat.SetFloat("_Metallic", 0f);
            if (crustMat.HasProperty("_Cull")) crustMat.SetFloat("_Cull", 0f);
            rmr.sharedMaterial = crustMat;
        }

        private void BuildSoftBendableBristles(Shader litShader, float bristleLen, float rRoot)
        {
            var go = new GameObject("SoftBendableBristles");
            go.transform.SetParent(AnimatedLeverOrHead, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            const int rings = 12; // 0 = ferrule root (y = bristleLen + overlap), rings = tapered soft tip (y = 0)
            const int segs = 24;
            int ringStride = segs + 1;
            int bodyCount = (rings + 1) * ringStride;
            int tipCenterIdx = bodyCount;
            int totalVerts = bodyCount + 1;

            _softBristleRestVerts = new Vector3[totalVerts];
            _softBristleLiveVerts = new Vector3[totalVerts];
            _softBristleT = new float[totalVerts];
            var uvs = new Vector2[totalVerts];
            var tris = new List<int>(rings * segs * 6 + segs * 3);

            float rootY = bristleLen + 0.0022f; // Slight overlap into ferrule collar so there's zero seam gap
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings; // 0 = root at ferrule, 1 = soft brush tip
                float yBase = Mathf.Lerp(rootY, 0f, t);

                // Realistic filbert / flat-tapered painter's brush silhouette:
                // Full & round at ferrule, subtly flat-oval belly, tapering smoothly to a chisel-soft tip!
                float belly = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
                float rx = rRoot * belly * (1f - 0.56f * t * t);
                float rz = rRoot * Mathf.Lerp(0.95f, 0.14f, Mathf.Pow(t, 1.35f));

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    // Subtle 3D bristle fiber fluting along the tuft + organic uneven hair tips
                    float flute = 1f + (0.045f * Mathf.Sin(ang * 18f) + 0.025f * Mathf.Sin(ang * 37f + 0.9f)) * Mathf.SmoothStep(0.1f, 0.95f, t);
                    float tipJaggedY = t > 0.7f ? (Mathf.Sin(ang * 11f) * 0.0007f + Mathf.Sin(ang * 23f + 1.4f) * 0.0004f) * ((t - 0.7f) / 0.3f) : 0f;

                    float vx = Mathf.Cos(ang) * rx * flute;
                    float vz = Mathf.Sin(ang) * rz * flute;
                    float vy = Mathf.Max(0f, yBase + tipJaggedY);

                    int idx = r * ringStride + s;
                    _softBristleRestVerts[idx] = new Vector3(vx, vy, vz);
                    _softBristleLiveVerts[idx] = _softBristleRestVerts[idx];
                    _softBristleT[idx] = t;
                    // v = 0 at brush tip, v = 1 at ferrule root (matches DynamicBrushBristleTex!)
                    uvs[idx] = new Vector2(u, 1f - t);
                }
            }

            _softBristleRestVerts[tipCenterIdx] = Vector3.zero;
            _softBristleLiveVerts[tipCenterIdx] = Vector3.zero;
            _softBristleT[tipCenterIdx] = 1f;
            uvs[tipCenterIdx] = new Vector2(0.5f, 0f);

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * ringStride + s;
                    int b = a + 1;
                    int c = (r + 1) * ringStride + s;
                    int d = c + 1;
                    // Outward-facing triangles (Unity left-handed, top-to-bottom rings, CCW angle)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            int lastRing = rings * ringStride;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(lastRing + s);
                tris.Add(lastRing + s + 1);
                tris.Add(tipCenterIdx);
            }

            _softBristleMesh = new Mesh { name = "SoftBendableBristlesMesh" };
            _softBristleMesh.MarkDynamic();
            _softBristleMesh.vertices = _softBristleLiveVerts;
            _softBristleMesh.uv = uvs;
            _softBristleMesh.triangles = tris.ToArray();
            _softBristleMesh.RecalculateNormals();
            _softBristleMesh.RecalculateBounds();
            mf.sharedMesh = _softBristleMesh;

            _brushBristleTex = new Texture2D(128, 128, TextureFormat.RGBA32, false)
            {
                name = "DynamicBrushBristleTex",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _brushBristlePixels = new Color32[128 * 128];
            _brushBristleMat = new Material(litShader);
            if (_brushBristleMat.HasProperty("_BaseMap")) _brushBristleMat.SetTexture("_BaseMap", _brushBristleTex);
            if (_brushBristleMat.HasProperty("_MainTex")) _brushBristleMat.SetTexture("_MainTex", _brushBristleTex);
            if (_brushBristleMat.HasProperty("_BaseColor")) _brushBristleMat.SetColor("_BaseColor", Color.white);
            if (_brushBristleMat.HasProperty("_Metallic")) _brushBristleMat.SetFloat("_Metallic", 0f);
            SetGlbRoughness(_brushBristleMat, 0.86f);
            mr.sharedMaterial = _brushBristleMat;

            _brushBristlesTransform = go.transform;
            _brushBristlesBaseScale = Vector3.one;

            // Tiny sleek overload paint droplet right at the soft tip (ONLY visible when brush is overloaded > 103% — signals player to blot on Wipe Pad!)
            var dropGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dropGo.name = "OverloadTipDroplet";
            Destroy(dropGo.GetComponent<Collider>());
            dropGo.transform.SetParent(AnimatedLeverOrHead, false);
            dropGo.transform.localPosition = new Vector3(0f, -0.0018f, 0f);
            dropGo.transform.localScale = Vector3.zero;
            _overloadDropMat = new Material(litShader);
            if (_overloadDropMat.HasProperty("_Smoothness")) _overloadDropMat.SetFloat("_Smoothness", 0.78f);
            if (_overloadDropMat.HasProperty("_Metallic")) _overloadDropMat.SetFloat("_Metallic", 0f);
            dropGo.GetComponent<Renderer>().sharedMaterial = _overloadDropMat;
            dropGo.SetActive(false);
            _overloadDropTr = dropGo.transform;
        }

        private static void SetGlbRoughness(Material mat, float roughness)
        {
            if (mat == null) return;
            if (mat.HasProperty("roughnessFactor")) mat.SetFloat("roughnessFactor", roughness);
            if (mat.HasProperty("_Roughness")) mat.SetFloat("_Roughness", roughness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1f - roughness);
        }

        private void TriggerPaintPotRipple(int potIdx, Color col)
        {
            if (potIdx < 0 || potIdx >= _paintPotLocalPos.Length) return;
            TriggerPaintRippleAt(_paintPotLocalPos[potIdx] + new Vector3(0f, 0.002f, 0f), col);
        }

        private void TriggerPaintRippleAt(Vector3 localPos, Color col)
        {
            if (_paintRippleRing == null) return;
            _paintRippleRing.localPosition = localPos;
            _paintRippleRing.gameObject.SetActive(true);
            _paintRippleT = 0f;
            _paintRippleColor = Color.Lerp(col, Color.white, 0.35f);
        }

        private void UpdatePaintBrushTipVisuals()
        {
            Color pCol = _activeBrushColor;
            float ink = Mathf.Clamp01(_brushInkAmount);
            bool colChanged = Mathf.Abs(pCol.r - _lastBristleTexRgb.r) + Mathf.Abs(pCol.g - _lastBristleTexRgb.g) + Mathf.Abs(pCol.b - _lastBristleTexRgb.b) > 0.03f;

            if (_brushBristleTex != null && _brushBristlePixels != null
                && (Mathf.Abs(ink - _lastBristleTexInk) > 0.025f || colChanged))
            {
                _lastBristleTexInk = ink;
                _lastBristleTexRgb = pCol;

                // Crisp 128x128 organic horsehair bristle fibers with natural capillary paint wicking from tip (v=0) up toward ferrule (v=1)!
                const int w = 128;
                const int h = 128;
                Color dryRootCol = new Color(0.14f, 0.10f, 0.08f);
                Color dryTipCol = new Color(0.28f, 0.22f, 0.16f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float ang = u * Mathf.PI * 2f;
                    // Fine individual hair strands + clumps
                    float strand = 0.5f + 0.28f * Mathf.Sin(ang * 34f) + 0.16f * Mathf.Sin(ang * 79f + 1.1f) + 0.06f * Mathf.Sin(ang * 131f);
                    float clump = 0.5f * Mathf.Sin(ang * 6f + 0.5f) + 0.35f * Mathf.Sin(ang * 15f + 2.3f) + 0.15f * Mathf.Sin(ang * 31f);
                    // Height up the bristles that paint has soaked (0 = dry, ~0.68 = freshly dipped — always leaving natural dark hairs near ferrule!)
                    float dipHeight = ink > 0.01f
                        ? Mathf.Clamp01(0.14f + ink * 0.48f + clump * 0.12f)
                        : 0f;

                    for (int y = 0; y < h; y++)
                    {
                        float v = y / (float)(h - 1); // 0 = brush tip, 1 = ferrule root
                        float fineHair = 0.78f + strand * 0.34f + Mathf.Sin(v * 20f + ang * 23f) * 0.03f;
                        // Darken right under the ferrule collar for natural ambient occlusion
                        float rootAo = Mathf.Lerp(1.0f, 0.62f, Mathf.SmoothStep(0.75f, 1.0f, v));
                        Color dryC = Color.Lerp(dryTipCol, dryRootCol, Mathf.SmoothStep(0f, 0.85f, v)) * (fineHair * rootAo);

                        Color finalC = dryC;
                        if (dipHeight > 0.005f)
                        {
                            // Feathered capillary soak along individual hair fibers
                            float soak = 1f - Mathf.SmoothStep(dipHeight - 0.18f, dipHeight + 0.05f, v);
                            float paintGroove = Mathf.Lerp(0.78f, 1.04f, strand) * Mathf.Lerp(1.03f, 0.88f, v);
                            Color wetC = new Color(
                                Mathf.Clamp01(pCol.r * paintGroove),
                                Mathf.Clamp01(pCol.g * paintGroove),
                                Mathf.Clamp01(pCol.b * paintGroove),
                                1f);
                            float strength = soak * Mathf.Lerp(0.40f, 0.96f, Mathf.SmoothStep(0f, 0.35f, ink));
                            finalC = Color.Lerp(dryC, wetC, strength);
                        }

                        _brushBristlePixels[y * w + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.r * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.g * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.b * 255f), 0, 255),
                            255);
                    }
                }
                _brushBristleTex.SetPixels32(_brushBristlePixels);
                _brushBristleTex.Apply(false, false);
            }

            if (_brushBristleMat != null)
            {
                // Keep bristles realistic matte-to-soft-satin (NO harsh plastic specular glare!)
                SetGlbRoughness(_brushBristleMat, Mathf.Lerp(0.88f, 0.56f, ink));
            }

            // Show subtle hanging droplet right at the tip ONLY when brush is overloaded (>103% paint)
            if (_overloadDropTr != null)
            {
                bool showOverload = _isHoldingPaintBrush && _brushInkAmount > 1.03f && !_brushDippingNow && _brushPress01 < 0.15f;
                if (_overloadDropTr.gameObject.activeSelf != showOverload)
                    _overloadDropTr.gameObject.SetActive(showOverload);
                if (showOverload)
                {
                    float over01 = Mathf.Clamp01((_brushInkAmount - 1.03f) / 0.19f);
                    float bob = Mathf.Sin(Time.time * 6.5f) * 0.0012f;
                    float s = Mathf.Lerp(0.0034f, 0.0052f, over01);
                    _overloadDropTr.localPosition = new Vector3(_bristleBendX, -0.0016f + bob, _bristleBendZ);
                    _overloadDropTr.localScale = new Vector3(s, s * 1.45f, s);
                    if (_overloadDropMat != null)
                    {
                        if (_overloadDropMat.HasProperty("_BaseColor")) _overloadDropMat.SetColor("_BaseColor", pCol);
                        if (_overloadDropMat.HasProperty("_Color")) _overloadDropMat.SetColor("_Color", pCol);
                    }
                }
            }

            // Real-time physical bristle bending! The soft tip trails and curves naturally opposite to stroke motion when pressed!
            if (_softBristleMesh != null && _softBristleRestVerts != null && AnimatedLeverOrHead != null)
            {
                float dt = Mathf.Max(0.004f, Time.deltaTime);
                Vector3 curPos = AnimatedLeverOrHead.localPosition;
                float vx = (curPos.x - _lastBrushLocX) / dt;
                float vz = (curPos.z - _lastBrushLocZ) / dt;
                _lastBrushLocX = curPos.x;
                _lastBrushLocZ = curPos.z;

                float targetBendX = 0f;
                float targetBendZ = 0f;
                if (_brushPress01 > 0.05f)
                {
                    // Trailing drag opposite stroke direction + gentle natural forward-sweep flex when pressed on the cylinder!
                    targetBendX = Mathf.Clamp(-vx * 0.016f, -0.0105f, 0.0105f);
                    targetBendZ = Mathf.Clamp(-vz * 0.014f + 0.0055f * _brushPress01, -0.0095f, 0.0095f);
                }
                else if (_brushDippingNow)
                {
                    float freq = _brushActionMode == 3 ? 20f : 13f;
                    targetBendX = Mathf.Sin(Time.time * freq) * 0.0052f;
                    targetBendZ = Mathf.Cos(Time.time * freq) * 0.0052f;
                }

                // Spring-damped bristle memory: bends smoothly on stroke, rebounds softly when lifted
                float bendLerp = (_brushPress01 > 0.05f || _brushDippingNow) ? 16f : 11f;
                _bristleBendX = Mathf.Lerp(_bristleBendX, targetBendX, Time.deltaTime * bendLerp);
                _bristleBendZ = Mathf.Lerp(_bristleBendZ, targetBendZ, Time.deltaTime * bendLerp);

                float bendMagSq = _bristleBendX * _bristleBendX + _bristleBendZ * _bristleBendZ;
                float fineMult = _brushSizeMode == 2 ? 0.36f : (_brushSizeMode == 1 ? 0.62f : 1.0f);
                float fanSpread = (1f + _brushPress01 * 0.16f - ink * 0.06f) * fineMult;

                for (int i = 0; i < _softBristleRestVerts.Length; i++)
                {
                    Vector3 rv = _softBristleRestVerts[i];
                    float t = _softBristleT[i]; // 0 = root (fixed at ferrule), 1 = soft tip (maximum flex!)
                    float t2 = t * t;
                    // Arc preservation: bending sideways lifts tip slightly along a circular arc instead of stretching or squashing!
                    float arcLiftY = Mathf.Min(_softBristleLen * 0.30f, bendMagSq * 16f * t2 + _brushPress01 * 0.0022f * t2);
                    float x = rv.x * Mathf.Lerp(1f, fanSpread, t) + _bristleBendX * t2;
                    float z = rv.z * Mathf.Lerp(1f, 1f + _brushPress01 * 0.12f, t) + _bristleBendZ * t2;
                    float y = rv.y + arcLiftY;
                    _softBristleLiveVerts[i] = new Vector3(x, y, z);
                }

                _softBristleMesh.vertices = _softBristleLiveVerts;
                _softBristleMesh.RecalculateNormals();
            }
        }

        private void StepPaintAndFerrule(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool spaceDown, float dt)
        {
            // Ferrule & Eraser Tail Crimp Micro-Interaction
            if (SlottedItem.Stage == PencilStage.Painted && _crimpPending)
            {
                float drift = Mathf.Sin(Time.time * 2.1f) * 0.22f * dt;
                _crimpPos = Mathf.Clamp(_crimpPos + md.x * 0.0024f + rotateAxis * 0.85f * dt + drift, -0.95f, 0.95f);

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(
                        AnimatedLeverOrHead.localPosition,
                        new Vector3(0.14f + _crimpPos * 0.035f, 0.13f, 0.08f),
                        Time.deltaTime * 16f);
                }

                if (lmbDown || spaceDown)
                {
                    _crimpPending = false;
                    bool bullsEye = Mathf.Abs(_crimpPos) <= 0.22f;
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = bullsEye ? 10 : 6;
                    SlottedItem.RefreshVisuals();
                    player?.ExitFocusMode();
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.014f);
                    if (bullsEye)
                    {
                        gm.TriggerImpactStamp("DẬP KHÍT TẨY 10/10!", new Color(0.98f, 0.80f, 0.25f), true);
                        gm.NotifyToast("Dập vòng đồng & tẩy chuẩn 10/10! Đem qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    }
                    else
                    {
                        gm.TriggerImpactStamp("VÒNG ĐỒNG HƠI LỆCH!", new Color(0.95f, 0.55f, 0.28f), false, true);
                        gm.NotifyToast("Dập hơi lệch tâm (-4 điểm Tẩy)! Đem qua Khay Kiểm Tra.", new Color(0.95f, 0.55f, 0.28f));
                    }
                }
                return;
            }

            if (SlottedItem.Stage >= PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã sơn xong! Bấm [E] lấy mang sang Bàn 6 (Gắn Tẩy, Chuốt & Soi).", new Color(0.32f, 0.92f, 0.58f));
                return;
            }
            if (SlottedItem.Stage != PencilStage.Sanded) return;

            if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
            {
                if (lmbDown)
                    player.EnterFocusMode(this);
                return;
            }

            if (!SlottedItem.IsLivePainting)
            {
                SlottedItem.IsLivePainting = true;
                if (!SlottedItem.HasCustomPaintedTexture)
                    SlottedItem.ResetPaintCanvas();
                _paintLoad = SlottedItem.LivePaintCoverage01;
                SlottedItem.RefreshVisuals();
            }

            var paintCam = Camera.main;
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current != null
                ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // Allow clicking on-screen HUD buttons (e.g. Rotate Pencil Left/Right) without painting/dipping underneath!
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            // Step A: Paint brush rests beside the front-right paint pots until player clicks it with [LMB] to pick it up!
            if (!_isHoldingPaintBrush)
            {
                if (lmbDown && !pointerOverUi)
                {
                    Vector3 brushWorld = GetPaintBrushWorldPos();
                    Vector3 brushScreen = paintCam != null
                        ? paintCam.WorldToScreenPoint(brushWorld)
                        : new Vector3(Screen.width * 0.65f, Screen.height * 0.5f, 1f);
                    float distPx = Vector2.Distance(mousePos, new Vector2(brushScreen.x, brushScreen.y));
                    float grabRadiusPx = Mathf.Max(150f, Screen.height * 0.24f);
                    if (brushScreen.z > 0f && distPx <= grabRadiusPx)
                    {
                        _isHoldingPaintBrush = true;
                        _brushCursorLocalPos = new Vector3(_paintBrushRestLocalPos.x, 0.135f, _paintBrushRestLocalPos.z);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
                        PencilRoomAudio.Instance?.PlayScrollTick(1.22f);
                        gm.NotifyToast("Đã cầm cọ! Nhúng vào 1 trong 6 LON MÀU bên trái + [Chuột trái] rồi quét lên thân bút! (Xoay bút: [W / S] hoặc nút trên màn hình)", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        SetWarning("Hãy đưa chuột CLICK [Chuột trái] vào cây CỌ SƠN đặt bên phải bàn để cầm lên!", 1.2f);
                    }
                }
                return;
            }

            // Toggle Fine-Tip brush mode cleanly with [C] key (for #5 stripes & spiral patterns!)
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.cKey.wasPressedThisFrame)
                ToggleFineTipBrush();

            // Rotate the pencil barrel cleanly with [W / S] (plus on-screen buttons, [Scroll], or [RMB]) — hold [W/S] while dragging to paint spirals!
            float manualRoll = 0f;
            if (player != null && Mathf.Abs(player.MoveForwardAxis) > 0.05f) manualRoll += player.MoveForwardAxis * 185f * dt;
            if (Mathf.Abs(scrollSteps) > 0.1f) manualRoll += scrollSteps * 32f;
            if (rmbHeld) manualRoll += 160f * dt;
            if (Mathf.Abs(manualRoll) > 0.01f)
            {
                _rollAngleDeg = (_rollAngleDeg + manualRoll + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (spaceDown && _paintLoad >= 0.80f)
            {
                FinalizePaintStep(gm, player);
                return;
            }

            if (pointerOverUi)
            {
                _brushDippingNow = false;
                _brushActionMode = 0;
                _hoveredPaintZoneLabel = "";
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step B: Project mouse cursor 1:1 onto the workbench painting plane (covers left-tray zones, 6 paint cans & centered pencil!)
            Vector3 slotLoc = SlotAnchor != null ? SlotAnchor.localPosition : new Vector3(0.14f, 0.068f, 0.06f);
            float prevBrushX = _brushSweepX;
            float localX = _brushCursorLocalPos.x;
            float localZ = _brushCursorLocalPos.z;
            if (paintCam != null)
            {
                Ray mRay = paintCam.ScreenPointToRay(mousePos);
                Plane workPlane = new Plane(Vector3.up, transform.TransformPoint(new Vector3(0f, slotLoc.y + 0.025f, slotLoc.z)));
                if (workPlane.Raycast(mRay, out float enterDist))
                {
                    Vector3 hitLocal = transform.InverseTransformPoint(mRay.GetPoint(enterDist));
                    localX = Mathf.Clamp(hitLocal.x, -0.42f, 0.42f);
                    localZ = Mathf.Clamp(hitLocal.z, -0.22f, 0.26f);
                }
            }

            _hoveredPaintZoneLabel = "";

            // Step B2: Check the 3 interactive LEFT-TRAY crafting zones using an exact raycast onto the tray-floor height plane (zero parallax offset!)
            if (_paintZonesReady)
            {
                float trayX = localX;
                float trayZ = localZ;
                if (paintCam != null)
                {
                    Ray tRay = paintCam.ScreenPointToRay(mousePos);
                    Plane trayPlane = new Plane(Vector3.up, transform.TransformPoint(_mixBayLocalPos));
                    if (trayPlane.Raycast(tRay, out float tEnter))
                    {
                        Vector3 tHit = transform.InverseTransformPoint(tRay.GetPoint(tEnter));
                        trayX = tHit.x;
                        trayZ = tHit.z;
                    }
                }
                float dMix = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_mixBayLocalPos.x, _mixBayLocalPos.z));
                float dRinse = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_rinseWellLocalPos.x, _rinseWellLocalPos.z));
                float dWipe = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_wipePadLocalPos.x, _wipePadLocalPos.z));

                // 1) #2 RINSE WATER WELL (lower-left square well 1): washes brush clean; water clouds with washed color!
                if (dRinse <= 0.036f && dRinse <= dWipe && dRinse <= dMix)
                {
                    _hoveredPaintZoneLabel = "Ô NƯỚC RỬA CỌ [Giữ Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_rinseWellLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_rinseWellLocalPos.x, _rinseWellLocalPos.y + 0.034f, _rinseWellLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 3;
                        _brushActionLocalPos = _rinseWellLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayPaintDip();
                            TriggerPaintRippleAt(_rinseWellLocalPos + Vector3.up * 0.004f, _rinseWaterColor);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_DipTime")) _rinseWaterMat.SetFloat("_DipTime", Time.time);
                                if (_rinseWaterMat.HasProperty("_DipStrength")) _rinseWaterMat.SetFloat("_DipStrength", 1.25f);
                                if (_rinseWaterMat.HasProperty("_DipCenter")) _rinseWaterMat.SetVector("_DipCenter", new Vector4(0.5f, 0.5f, 0f, 0f));
                            }
                        }
                        if (_brushInkAmount > 0.01f)
                        {
                            // Tint rinse water murkier with the pigment being washed off & drive custom water shader swirls!
                            _rinseWaterMurkiness = Mathf.Clamp01(_rinseWaterMurkiness + dt * 0.24f);
                            _rinseWaterColor = Color.Lerp(_rinseWaterColor, new Color(_activeBrushColor.r, _activeBrushColor.g, _activeBrushColor.b, 0.84f), dt * 0.65f);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_Murkiness")) _rinseWaterMat.SetFloat("_Murkiness", _rinseWaterMurkiness);
                                if (_rinseWaterMat.HasProperty("_DeepColor")) _rinseWaterMat.SetColor("_DeepColor", new Color(_rinseWaterColor.r, _rinseWaterColor.g, _rinseWaterColor.b, 0.86f));
                                if (_rinseWaterMat.HasProperty("_BaseColor")) _rinseWaterMat.SetColor("_BaseColor", _rinseWaterColor);
                                if (_rinseWaterMat.HasProperty("_Color")) _rinseWaterMat.SetColor("_Color", _rinseWaterColor);
                            }
                            _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 0f, dt * 3.8f);
                            if (Random.value < 0.08f)
                                EmitColoredParticles(_rinseWaterColor, 2);
                            if (_brushInkAmount <= 0.01f)
                            {
                                _brushUsingMixedColor = false;
                                gm.NotifyToast("Đã rửa sạch cọ! Giờ nhúng sang màu mới sẽ tinh khiết không bị dây màu.", new Color(0.55f, 0.90f, 0.98f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 2) #2 WIPE SPONGE PAD (lower-left square well 2): blots excess paint off overloaded brush (>100%) to prevent drips!
                if (dWipe <= 0.036f && dWipe <= dMix)
                {
                    _hoveredPaintZoneLabel = _brushInkAmount > 1.03f
                        ? "Ô GIẺ GẠT SƠN THỪA [Click gạt bớt!]"
                        : "Ô GIẺ GẠT SƠN THỪA [Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_wipePadLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_wipePadLocalPos.x, _wipePadLocalPos.y + 0.034f, _wipePadLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 4;
                        _brushActionLocalPos = _wipePadLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayWoodBump(0.24f);
                            if (_brushInkAmount > 0.05f)
                            {
                                SmearColorOnWipePad(_activeBrushColor);
                                bool wasOverloaded = _brushInkAmount > 1.03f;
                                _brushInkAmount = wasOverloaded ? 0.95f : Mathf.Max(0.25f, _brushInkAmount - 0.20f);
                                if (wasOverloaded)
                                    gm.NotifyToast("Đã gạt bớt sơn thừa! Lượng sơn trên cọ vừa chuẩn mịn — tô lên bút sẽ không chảy giọt!", new Color(0.32f, 0.94f, 0.62f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 3) #1 COLOR MIXING BAY (rotation-invariant distance check so Image-2 rotated tray hits 100% accurately!)
                if (dMix <= 0.056f)
                {
                    _hoveredPaintZoneLabel = _hasMixedPaint
                        ? (_isMixMuddy
                            ? "MÀU BỊ XỈN BÙN! (Bấm [RỬA KHAY PHA] ở dưới)"
                            : (_brushInkAmount > 0.08f && !_brushUsingMixedColor
                                ? "Ô PHA MÀU [Giữ càng lâu càng đậm màu mới!]"
                                : "Ô PHA MÀU [Click lấy màu đã pha]"))
                        : "Ô PHA MÀU TRỐNG [Đưa cọ có sơn vào đổ màu 1]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_mixBayLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_mixBayLocalPos.x, _mixBayLocalPos.y + 0.036f, _mixBayLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 2;
                        _brushActionLocalPos = _mixBayLocalPos;

                        // Start a continuous hold-to-mix session on click when bringing a fresh color from a can!
                        if (lmbDown && _brushInkAmount > 0.08f && !_brushUsingMixedColor)
                        {
                            if (!_hasMixedPaint)
                            {
                                _hasMixedPaint = true;
                                _mixedColorCount = 1;
                                _isMixMuddy = false;
                                _mixedPaintColor = _activeBrushColor;
                                _mixedPrevColor = _activeBrushColor;
                                _mixSessionActive = false;
                                RefreshMixPuddleVisual();
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                gm.NotifyToast("Đã đổ màu 1 vào Ô PHA MÀU! Rửa cọ -> lấy màu 2 rồi GIỮ chuột khuấy (càng lâu càng đậm màu mới)!", _mixedPaintColor);
                            }
                            else
                            {
                                float diff = Mathf.Abs(_mixedPaintColor.r - _activeBrushColor.r)
                                           + Mathf.Abs(_mixedPaintColor.g - _activeBrushColor.g)
                                           + Mathf.Abs(_mixedPaintColor.b - _activeBrushColor.b);
                                if (diff > 0.12f)
                                {
                                    _mixSessionActive = true;
                                    _mixBaseColor = _mixedPaintColor;
                                    _mixIncomingColor = _activeBrushColor;
                                    _mixedPrevColor = _mixedPaintColor;
                                    _mixHoldRatio = 0.16f;
                                    _mixedColorCount++;

                                    PencilRoomAudio.Instance?.PlayPaintDip();
                                    TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixIncomingColor);
                                    EmitColoredParticles(_mixIncomingColor, 5);

                                    // Mixing 4+ colors into the same puddle degrades into muddy brown-gray just like real paint!
                                    if (_mixedColorCount >= 4)
                                    {
                                        _isMixMuddy = true;
                                        Color mudCol = new Color(0.31f, 0.27f, 0.22f);
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, mudCol, 0.68f);
                                        PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                                        gm.NotifyToast("PHA QUÁ 4 MÀU — SƠN BỊ XỈN BÙN! Bấm [RỬA KHAY PHA] ở phía dưới để pha lại màu tươi!", mudCol);
                                    }
                                    else
                                    {
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                                        gm.NotifyToast($"Đang khuấy pha màu ({Mathf.RoundToInt(_mixHoldRatio * 100)}% màu mới) — Giữ chuột khuấy thêm để đậm màu mới hơn!", _mixedPaintColor);
                                    }
                                    RefreshMixPuddleVisual();
                                }
                            }
                        }
                        else if (_mixSessionActive)
                        {
                            // Continuous stirring while holding [LMB]: smoothly deepens ratio of incoming color up to 88%!
                            _mixSwirlPhase += dt * 8.5f;
                            _mixHoldRatio = Mathf.MoveTowards(_mixHoldRatio, 0.88f, dt * 0.42f);
                            if (_isMixMuddy)
                            {
                                Color mudCol = new Color(0.28f, 0.24f, 0.20f);
                                _mixedPaintColor = Color.Lerp(_mixedPaintColor, mudCol, dt * 1.4f);
                            }
                            else
                            {
                                _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                            }
                            RefreshMixPuddleVisual();
                        }
                        else if (_hasMixedPaint)
                        {
                            // Reload already-mixed paint from the bay onto a clean/dry brush!
                            _mixSwirlPhase += dt * 5f;
                            if (lmbDown)
                            {
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                RefreshMixPuddleVisual();
                            }
                        }

                        if (_hasMixedPaint)
                        {
                            _activeBrushColor = _mixedPaintColor;
                            _brushUsingMixedColor = _mixedColorCount >= 2 && !_isMixMuddy;
                            _brushInkAmount = 0.96f;
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                        _mixSessionActive = false;
                    }
                    return;
                }
            }

            // Check if mouse/brush is hovering over any of the 6 Paint Cans (pinpoint radius so all 6 cans pick cleanly!)
            int hoveredPot = -1;
            float bestPotScore = float.MaxValue;
            float potScreenRadius = Mathf.Max(34f, Screen.height * 0.046f);
            for (int i = 0; i < _paintPotLocalPos.Length; i++)
            {
                Vector3 potLoc = _paintPotLocalPos[i];
                float dxz = Vector2.Distance(new Vector2(localX, localZ), new Vector2(potLoc.x, potLoc.z));
                float dScr = float.MaxValue;
                if (paintCam != null)
                {
                    Vector3 psp = paintCam.WorldToScreenPoint(transform.TransformPoint(potLoc));
                    if (psp.z > 0.05f) dScr = Vector2.Distance(mousePos, new Vector2(psp.x, psp.y));
                }
                if (dxz <= 0.028f || dScr <= potScreenRadius)
                {
                    float score = Mathf.Min(dxz / 0.028f, dScr / potScreenRadius);
                    if (score < bestPotScore)
                    {
                        bestPotScore = score;
                        hoveredPot = i;
                    }
                }
            }

            // Step C: Dipping into one of the 6 paint cans!
            if (hoveredPot >= 0)
            {
                Vector3 potTop = _paintPotLocalPos[hoveredPot];
                _hoveredPaintZoneLabel = $"LON MÀU {PencilItem.GetColorName(PaintPotOrder[hoveredPot]).ToUpper()} [Chuột trái]";
                _hoveredPaintZoneWorldPos = transform.TransformPoint(potTop + Vector3.up * 0.025f);
                _brushCursorLocalPos = new Vector3(potTop.x, potTop.y + 0.036f, potTop.z);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                if (lmbHeld)
                {
                    if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
                    PencilColor chosen = PaintPotOrder[hoveredPot];
                    Color pureCanCol = PencilItem.GetUnityColor(chosen);
                    bool switchedColor = _selectedPaint != chosen;
                    _selectedPaint = chosen;
                    _brushDippingNow = true;
                    _brushActionMode = 1;
                    _brushDipPotIdx = hoveredPot;

                    if (lmbDown || switchedColor)
                    {
                        // #2 Dirty Brush Contamination: if switching to a DIFFERENT color while brush still carries old paint (>16%), muddy the color slightly!
                        float colorDiff = Mathf.Abs(pureCanCol.r - _activeBrushColor.r)
                                        + Mathf.Abs(pureCanCol.g - _activeBrushColor.g)
                                        + Mathf.Abs(pureCanCol.b - _activeBrushColor.b);
                        bool contaminated = _brushInkAmount > 0.16f && colorDiff > 0.30f;
                        _activeBrushColor = contaminated ? Color.Lerp(pureCanCol, _activeBrushColor, 0.32f) : pureCanCol;
                        _brushUsingMixedColor = false;

                        // Dipping loads rich paint (>1.08 = slightly overloaded so player can wipe excess on Wipe Pad for spotless strokes!)
                        _brushInkAmount = Mathf.Max(_brushInkAmount, 1.12f);
                        PencilRoomAudio.Instance?.PlayPaintDip();
                        TriggerPaintPotRipple(hoveredPot, _activeBrushColor);
                        EmitColoredParticles(_activeBrushColor, 6);

                        if (contaminated)
                            gm.NotifyToast($"Cọ còn dính màu cũ nên bị DÂY MÀU! Nhúng Ô NƯỚC RỬA (dưới-trái) trước khi đổi lon màu!", _activeBrushColor);
                        else
                            gm.NotifyToast($"Đã nhúng màu {PencilItem.GetColorName(chosen)} (đẫm sơn)! Gạt nhẹ vào Ô GIẺ (dưới-trái) cho khỏi chảy giọt, hoặc tô ngay!", _activeBrushColor);
                    }
                    else
                    {
                        _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 1.22f, dt * 1.4f);
                    }
                }
                else
                {
                    _brushDippingNow = false;
                    _brushActionMode = 0;
                }
                return;
            }

            _brushDippingNow = false;
            _brushActionMode = 0;
            bool nearLeftPots = localX < slotLoc.x - 0.17f;
            float idleHoverY = nearLeftPots ? (slotLoc.y + 0.068f) : (slotLoc.y + 0.048f);
            bool overPencil = Mathf.Abs(localX - slotLoc.x) <= 0.165f && Mathf.Abs(localZ - slotLoc.z) <= 0.072f;
            _brushSweepX = Mathf.Clamp(localX - slotLoc.x, -0.138f, 0.138f);
            float brushTravel = Mathf.Abs(_brushSweepX - prevBrushX);

            if (!lmbHeld || !overPencil)
            {
                _brushCursorLocalPos = new Vector3(localX, idleHoverY, localZ);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step D: Actively stroking the pencil barrel with the held brush!
            _brushCursorLocalPos = new Vector3(slotLoc.x + _brushSweepX, slotLoc.y + 0.021f, Mathf.Lerp(localZ, slotLoc.z, 0.72f));
            _brushPress01 = Mathf.MoveTowards(_brushPress01, 1f, dt * 18f);
            _brushVelX = Mathf.Lerp(_brushVelX, (_brushSweepX - prevBrushX) / Mathf.Max(0.005f, dt), dt * 18f);

            if (_brushInkAmount <= 0.01f)
            {
                _brushDryWarnCooldown -= dt;
                if (_brushDryWarnCooldown <= 0f)
                {
                    _brushDryWarnCooldown = 0.85f;
                    PencilRoomAudio.Instance?.PlayWoodBump(0.18f);
                    SetWarning("Cọ đang KHÔ SƠN! Đưa cọ sang 1 trong 6 LON MÀU (hoặc Ô PHA MÀU) bên trái rồi bấm [Chuột trái]!", 1.4f);
                }
                return;
            }

            float u01 = Mathf.InverseLerp(-0.138f, 0.138f, _brushSweepX);

            // #2 Overload Drip: if brush is overloaded (>103%) and player didn't blot it on the Wipe Pad first, drop a paint drip run!
            if (_paintDripCooldown > 0f) _paintDripCooldown -= dt;
            if (_brushInkAmount > 1.03f && _paintDripCooldown <= 0f)
            {
                _paintDripCooldown = 0.55f;
                _paintDripCount++;
                SlottedItem.PaintDripBlobAt(u01, _rollAngleDeg, _activeBrushColor);
                _brushInkAmount = 0.94f; // Excess glob fell off onto the wood; remaining paint strokes smoothly!
                PencilRoomAudio.Instance?.PlayPaintDrip();
                EmitColoredParticles(_activeBrushColor, 5);
                SetWarning("Cọ quá đẫm làm CHẢY GIỌT SƠN! Lần sau gạt nhẹ vào Ô GIẺ (dưới-trái) trước khi tô!", 1.6f);
            }

            // #5 Spiral Pattern detection: stroking horizontally WHILE spinning the pencil with [W/S] draws crisp helix stripes!
            if (Mathf.Abs(manualRoll) > 0.05f && brushTravel > 0.0002f)
                _paintedSpiralTravel += brushTravel;
            if (_brushUsingMixedColor)
                _usedCustomMixedPaint = true;

            SlottedItem.PaintBrushAt(u01, _rollAngleDeg, _activeBrushColor, Mathf.Clamp01(_brushInkAmount), _brushSizeMode);
            float drainMult = _brushSizeMode == 2 ? 0.50f : (_brushSizeMode == 1 ? 0.85f : 1.38f);
            _brushInkAmount = Mathf.Max(0f, _brushInkAmount - (brushTravel * drainMult + dt * 0.042f));

            _paintLoad = SlottedItem.LivePaintCoverage01;
            _workProgress = _paintLoad;

            if (brushTravel > 0.0005f && _brushInkAmount > 0.18f)
                EmitColoredParticles(_activeBrushColor, 2);

            SlottedItem.Color = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            SlottedItem.LivePaintFill = _paintLoad;
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.92f || (spaceDown && _paintLoad >= 0.80f))
                FinalizePaintStep(gm, player);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
            gm.Profile.PaintStock--;
            _isHoldingPaintBrush = false;
            _brushDippingNow = false;
            _brushActionMode = 0;
            _brushPress01 = 0f;
            _hoveredPaintZoneLabel = "";
            SlottedItem.IsLivePainting = false;
            player?.ExitFocusMode();

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _paintBrushRestLocalPos;
                AnimatedLeverOrHead.localRotation = _paintBrushRestLocalRot;
            }

            PencilColor dominantCol = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            int distinctColors = SlottedItem.GetDistinctPaintedColorCount();
            bool isSpiral = _paintedSpiralTravel >= 0.12f;
            bool isCustomMix = _usedCustomMixedPaint;
            bool drippedALot = _paintDripCount >= 3;

            _selectedPaint = dominantCol;
            SlottedItem.Color = dominantCol;
            SlottedItem.Stage = PencilStage.Painted;
            SlottedItem.LivePaintFill = 1f;
            SlottedItem.Quality.PaintSmudged = drippedALot;
            SlottedItem.Quality.PaintCoverage = drippedALot ? 12 : 15;
            PencilRoomAudio.Instance?.PlayPaintShine();

            if (isSpiral)
            {
                gm.Profile.Credits += 30;
                gm.TriggerImpactStamp("HỌA TIẾT XOẮN ỐC TUYỆT ĐẸP! +30 Cr", new Color(0.98f, 0.82f, 0.28f), true);
                gm.NotifyToast($"Bút họa tiết xoắn ốc cực nghệ (+30 Cr)! Đã lưu nguyên nét vẽ — bấm [E] sang Bàn 6.", new Color(0.98f, 0.82f, 0.28f));
            }
            else if (isCustomMix)
            {
                gm.Profile.Credits += 25;
                gm.TriggerImpactStamp("MÀU PHA ĐỘC BẢN! +25 Cr", _mixedPaintColor, true);
                gm.NotifyToast($"Bút sơn màu pha độc bản (+25 Cr)! Đã lưu nguyên màu tự pha — bấm [E] sang Bàn 6.", new Color(0.38f, 0.94f, 0.72f));
            }
            else if (distinctColors >= 2)
            {
                gm.Profile.Credits += 20;
                gm.TriggerImpactStamp("PHỐI MÀU NGHỆ THUẬT! +20 Cr", new Color(0.42f, 0.92f, 0.96f), true);
                gm.NotifyToast($"Bút phối {distinctColors} màu cực đẹp (+20 Cr)! Bấm [E] mang sang Bàn 6.", new Color(0.42f, 0.92f, 0.96f));
            }
            else if (drippedALot)
            {
                gm.TriggerImpactStamp("SƠN HƠI LEM GIỌT!", new Color(0.95f, 0.58f, 0.24f), false, true);
                gm.NotifyToast("Sơn xong (hơi lem giọt vì quên gạt sơn thừa ở Ô Giẻ)! Bấm [E] sang Bàn 6.", new Color(0.95f, 0.65f, 0.26f));
            }
            else
            {
                gm.TriggerImpactStamp("SƠN BÓNG MỊN!", new Color(0.32f, 0.95f, 0.62f), true);
                gm.NotifyToast($"Đã lưu màu sơn thân bút (chủ đạo: {PencilItem.GetColorName(dominantCol)})! Bấm [E] mang sang Bàn 6.", new Color(0.32f, 0.95f, 0.62f));
            }

            SlottedItem.RefreshVisuals();
            if (gm.Profile.Day == 4)
                gm.TriggerDay4ArtistReflex();
            else if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                gm.TriggerMemoryReaction(_selectedPaint, false);
        }

        private static float GetPotOffsetX(PencilColor c) => c switch
        {
            PencilColor.Yellow => -0.21f,
            PencilColor.Red => -0.07f,
            PencilColor.Black => 0.07f,
            PencilColor.Teal => 0.21f,
            _ => -0.21f
        };

        private static int CountBits(int mask)
        {
            int c = 0;
            for (int i = 0; i < 16; i++)
                if ((mask & (1 << i)) != 0) c++;
            return c;
        }

        private void CyclePaintColor(PencilRoomGameManager gm, int dir)
        {
            int idx = System.Array.IndexOf(PaintPotOrder, _selectedPaint);
            if (idx < 0) idx = 0;
            _selectedPaint = PaintPotOrder[(idx + dir + PaintPotOrder.Length) % PaintPotOrder.Length];
            PencilRoomAudio.Instance?.PlayScrollTick(1.1f);
            gm.NotifyToast($"Màu gợi ý: {PencilItem.GetColorName(_selectedPaint)}", new Color(0.98f, 0.82f, 0.28f));
        }
    }
}
