using UnityEngine;

namespace ThePencilRoom
{
    public partial class PencilItem : MonoBehaviour
    {
        private void BuildPaintCanvasBarrel(Transform parent)
        {
            var go = new GameObject("PaintCanvasBarrel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            const int segsX = 24;
            const int segsR = 24;
            const float halfLen = 0.150f;
            const float rad = 0.0195f;
            const float centerY = 0.010f;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            var verts = new Vector3[bodyVerts + 2];
            var uvs = new Vector2[bodyVerts + 2];
            var tris = new System.Collections.Generic.List<int>();

            for (int ix = 0; ix <= segsX; ix++)
            {
                float u = (float)ix / segsX;
                float x = Mathf.Lerp(-halfLen, halfLen, u);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    float ang = v * Mathf.PI * 2f;
                    // v=0.25 -> top (+Y facing brush), centered on unified pencil axis Y = +0.010!
                    verts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * rad, Mathf.Cos(ang) * rad);
                    uvs[ix * ringStride + ir] = new Vector2(u, v);
                }
            }
            verts[bodyVerts] = new Vector3(-halfLen, centerY, 0f);
            verts[bodyVerts + 1] = new Vector3(halfLen, centerY, 0f);
            uvs[bodyVerts] = new Vector2(0f, 0.5f);
            uvs[bodyVerts + 1] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < segsX; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v10); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v01);
                }
            }
            int rightStart = segsX * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                tris.Add(bodyVerts); tris.Add(ir); tris.Add(ir + 1);
                tris.Add(bodyVerts + 1); tris.Add(rightStart + ir + 1); tris.Add(rightStart + ir);
            }

            var mesh = new Mesh { name = "PaintCanvasBarrelMesh" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            _paintCanvasMesh = mesh;
            _paintCanvasVerts = verts;
            _paintCanvasUvs = uvs;

            _paintCanvasTex = new Texture2D(PaintTexW, PaintTexH, TextureFormat.RGBA32, false)
            {
                name = "LivePaintTex",
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            _paintCanvasPixels = new Color32[PaintTexW * PaintTexH];
            _paintCanvasMask = new bool[PaintTexW * PaintTexH];
            _matPaintCanvas = CreateMat(UnityEngine.Color.white, 0.24f, 0.0f);
            if (_matPaintCanvas.HasProperty("_BaseMap")) _matPaintCanvas.SetTexture("_BaseMap", _paintCanvasTex);
            if (_matPaintCanvas.HasProperty("_MainTex")) _matPaintCanvas.SetTexture("_MainTex", _paintCanvasTex);
            mr.sharedMaterial = _matPaintCanvas;

            _paintCanvasBarrel = go.transform;
            _paintCanvasBarrel.gameObject.SetActive(false);
            ResetPaintCanvas();
        }

        private float SampleSandedBarrelRadiusAtU(float u01)
        {
            float segF = Mathf.Clamp01(u01) * 15f;
            int s0 = Mathf.Clamp(Mathf.FloorToInt(segF), 0, 15);
            int s1 = Mathf.Clamp(s0 + 1, 0, 15);
            float segRound = Mathf.Lerp(LatheSegRound[s0], LatheSegRound[s1], segF - s0);
            float overThin = Mathf.Max(0f, segRound - 1f);
            return Mathf.Max(0.0145f, 0.0195f - overThin * 0.0055f);
        }

        private void UpdatePaintBarrelTrim(float collarX, float rightX, float crookedAmp)
        {
            if (_paintCanvasMesh == null || _paintCanvasVerts == null || _paintCanvasUvs == null) return;
            const int segsX = 24;
            const int segsR = 24;
            const float halfLen = 0.150f;
            const float centerY = 0.010f;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;

            float safeRight = Mathf.Max(collarX + 0.014f, rightX);
            for (int ix = 0; ix <= segsX; ix++)
            {
                float tx = (float)ix / segsX;
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    float ang = v * Mathf.PI * 2f;
                    float ringLeft = Mathf.Min(safeRight - 0.012f, collarX + Mathf.Sin(ang + 0.7f) * crookedAmp);
                    float x = Mathf.Lerp(ringLeft, safeRight, tx);
                    // World-locked UV: paint strokes NEVER squish or shrink — front paint is physically shaved off!
                    float u = Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, x));
                    float rad = SampleSandedBarrelRadiusAtU(u);
                    int idx = ix * ringStride + ir;
                    _paintCanvasVerts[idx] = new Vector3(x, centerY + Mathf.Sin(ang) * rad, Mathf.Cos(ang) * rad);
                    _paintCanvasUvs[idx] = new Vector2(u, v);
                }
            }
            _paintCanvasVerts[bodyVerts] = new Vector3(collarX, centerY, 0f);
            _paintCanvasVerts[bodyVerts + 1] = new Vector3(safeRight, centerY, 0f);
            _paintCanvasUvs[bodyVerts] = new Vector2(Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, collarX)), 0.5f);
            _paintCanvasUvs[bodyVerts + 1] = new Vector2(Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, safeRight)), 0.5f);

            _paintCanvasMesh.vertices = _paintCanvasVerts;
            _paintCanvasMesh.uv = _paintCanvasUvs;
            _paintCanvasMesh.RecalculateNormals();
            _paintCanvasMesh.RecalculateBounds();
        }

        private void BuildProceduralShavedTip(Transform parent)
        {
            const int segsR = 20;
            int ringStride = segsR + 1;

            // 1. Freshly Shaved Cedar Wood Cone (6 rings from paint collar -> graphite collar, 0.00mm flush with PaintCanvasBarrel!)
            const int coneRings = 6;
            int coneBodyVerts = (coneRings + 1) * ringStride;
            _procConeVerts = new Vector3[coneBodyVerts + 1];
            var cUvs = new Vector2[coneBodyVerts + 1];
            var cTris = new System.Collections.Generic.List<int>();
            for (int ix = 0; ix <= coneRings; ix++)
            {
                float u = (float)ix / coneRings;
                for (int ir = 0; ir <= segsR; ir++)
                    cUvs[ix * ringStride + ir] = new Vector2(u, (float)ir / segsR);
            }
            cUvs[coneBodyVerts] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < coneRings; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    cTris.Add(v00); cTris.Add(v11); cTris.Add(v10);
                    cTris.Add(v00); cTris.Add(v01); cTris.Add(v11);
                }
            }
            // Front cap closing the wood cone end
            int tipRingStart = coneRings * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                cTris.Add(coneBodyVerts);
                cTris.Add(tipRingStart + ir);
                cTris.Add(tipRingStart + ir + 1);
            }

            _procConeMesh = new Mesh { name = "ProceduralShavedCone" };
            _procConeMesh.MarkDynamic();
            _procConeMesh.vertices = _procConeVerts;
            _procConeMesh.uv = cUvs;
            _procConeMesh.triangles = cTris.ToArray();

            var coneGo = new GameObject("ProceduralWoodCone");
            coneGo.transform.SetParent(parent, false);
            coneGo.AddComponent<MeshFilter>().sharedMesh = _procConeMesh;
            var coneMr = coneGo.AddComponent<MeshRenderer>();
            var cedarTex = new Texture2D(128, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[128 * 64];
            for (int y = 0; y < 64; y++)
            {
                float ringGrain = Mathf.Sin(y * 1.45f) * 0.045f + Mathf.Sin(y * 3.7f) * 0.025f;
                for (int x = 0; x < 128; x++)
                {
                    float u = x / 127f;
                    float fiber = Mathf.Sin(x * 0.32f + y * 0.9f) * 0.022f;
                    float shade = Mathf.Lerp(0.92f, 1.05f, u) + ringGrain + fiber;
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(0.76f * shade * 255f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(0.56f * shade * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(0.36f * shade * 255f), 0, 255);
                    px[y * 128 + x] = new Color32(r, g, b, 255);
                }
            }
            cedarTex.SetPixels32(px);
            cedarTex.Apply(false, false);
            _matProcCone = CreateMat(UnityEngine.Color.white, 0.24f, 0.0f);
            if (_matProcCone.HasProperty("_BaseMap")) _matProcCone.SetTexture("_BaseMap", cedarTex);
            if (_matProcCone.HasProperty("_MainTex")) _matProcCone.SetTexture("_MainTex", cedarTex);
            coneMr.sharedMaterial = _matProcCone;
            coneGo.SetActive(false);
            _procConeTr = coneGo.transform;

            // 2. Live Graphite Core Tip (blunt embedded core -> sleek needle point OR jagged snapped stump!)
            const int leadRings = 4;
            int leadBodyVerts = (leadRings + 1) * ringStride;
            _procLeadVerts = new Vector3[leadBodyVerts + 1];
            var lUvs = new Vector2[leadBodyVerts + 1];
            var lTris = new System.Collections.Generic.List<int>();
            for (int ix = 0; ix <= leadRings; ix++)
                for (int ir = 0; ir <= segsR; ir++)
                    lUvs[ix * ringStride + ir] = new Vector2((float)ix / leadRings, (float)ir / segsR);
            lUvs[leadBodyVerts] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < leadRings; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    lTris.Add(v00); lTris.Add(v11); lTris.Add(v10);
                    lTris.Add(v00); lTris.Add(v01); lTris.Add(v11);
                }
            }
            int leadTipStart = leadRings * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                lTris.Add(leadBodyVerts);
                lTris.Add(leadTipStart + ir);
                lTris.Add(leadTipStart + ir + 1);
            }

            _procLeadMesh = new Mesh { name = "ProceduralGraphiteTip" };
            _procLeadMesh.MarkDynamic();
            _procLeadMesh.vertices = _procLeadVerts;
            _procLeadMesh.uv = lUvs;
            _procLeadMesh.triangles = lTris.ToArray();

            var leadGo = new GameObject("ProceduralLeadTip");
            leadGo.transform.SetParent(parent, false);
            leadGo.AddComponent<MeshFilter>().sharedMesh = _procLeadMesh;
            var leadMr = leadGo.AddComponent<MeshRenderer>();
            _matProcLead = CreateMat(new Color(0.14f, 0.145f, 0.16f), 0.52f, 0.25f);
            leadMr.sharedMaterial = _matProcLead;
            leadGo.SetActive(false);
            _procLeadTr = leadGo.transform;
        }

        private void UpdateProceduralShavedTip(float collarX)
        {
            if (_procConeMesh == null || _procConeVerts == null || _procLeadMesh == null || _procLeadVerts == null) return;
            const int segsR = 20;
            const int coneRings = 6;
            const int leadRings = 4;
            int ringStride = segsR + 1;
            float baseRad = SampleSandedBarrelRadiusAtU(Mathf.InverseLerp(-0.150f, 0.150f, collarX));
            const float coreRad = 0.0046f;
            const float centerY = 0.010f;

            float coneT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.92f));
            float coneLen = Mathf.Lerp(0.006f, 0.056f, coneT);
            float woodTipX = collarX - coneLen;
            // Blunt wood narrows continuously from full barrel radius down to graphite core radius as you crank!
            float woodEndRad = Mathf.Lerp(0.0178f, coreRad, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.62f)));
            float crookedAmp = TipSharpness >= 0.08f ? (1f - Mathf.Clamp01(TipSymmetry)) * 0.014f : 0f;

            for (int ix = 0; ix <= coneRings; ix++)
            {
                float t = (float)ix / coneRings;
                float r = Mathf.Lerp(baseRad, woodEndRad, t);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    // Back collar follows the exact wavy/straight barrel trim; tapers smoothly into concentric woodTipX!
                    float ringCollarX = collarX + Mathf.Sin(ang + 0.7f) * crookedAmp;
                    float x = Mathf.Lerp(ringCollarX, woodTipX, t);
                    _procConeVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * r, Mathf.Cos(ang) * r);
                }
            }
            _procConeVerts[(coneRings + 1) * ringStride] = new Vector3(woodTipX, centerY, 0f);
            _procConeMesh.vertices = _procConeVerts;
            _procConeMesh.RecalculateNormals();
            _procConeMesh.RecalculateBounds();

            // Update graphite tip: embedded flat dot -> blunt nub -> sleek needle OR jagged broken graphite stump!
            float leadBaseX = woodTipX + 0.0012f; // 1.2mm tuck inside wood collar for zero seam
            float leadLen;
            float leadEndRad;
            if (TipSharpness < 0.25f)
            {
                leadLen = 0.0018f;
                leadEndRad = coreRad * 0.96f;
            }
            else if (LeadTipSnapped)
            {
                // Jagged broken graphite stump protruding slightly from wood cone!
                leadLen = 0.0048f;
                leadEndRad = coreRad * 0.78f;
            }
            else
            {
                float lt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1.0f, TipSharpness));
                leadLen = Mathf.Lerp(0.003f, 0.028f, lt);
                leadEndRad = Mathf.Lerp(coreRad * 0.88f, 0.00065f, lt);
            }

            float leadTipX = woodTipX - leadLen;
            for (int ix = 0; ix <= leadRings; ix++)
            {
                float t = (float)ix / leadRings;
                float r = Mathf.Lerp(coreRad, leadEndRad, t);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    float chip = LeadTipSnapped ? (Mathf.Sin(ang * 2f + 0.6f) * 0.0016f * t) : 0f;
                    float x = Mathf.Lerp(leadBaseX, leadTipX, t) + chip;
                    _procLeadVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * r, Mathf.Cos(ang) * r);
                }
            }
            _procLeadVerts[(leadRings + 1) * ringStride] = new Vector3(leadTipX + (LeadTipSnapped ? 0.0008f : 0f), centerY, 0f);
            _procLeadMesh.vertices = _procLeadVerts;
            _procLeadMesh.RecalculateNormals();
            _procLeadMesh.RecalculateBounds();
        }

        public void ResetPaintCanvas()
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            _paintCanvasPaintedCount = 0;
            LivePaintCoverage01 = 0f;
            HasCustomPaintedTexture = false;
            bool hasWoodBase = _woodBaseClean != null && _woodBaseClean.Length == WoodTexW * WoodTexH;
            for (int y = 0; y < PaintTexH; y++)
            {
                int srcY = Mathf.Clamp(Mathf.RoundToInt(((float)y / (PaintTexH - 1)) * (WoodTexH - 1)), 0, WoodTexH - 1);
                float grain = Mathf.Sin(y * 1.15f) * 0.035f;
                for (int x = 0; x < PaintTexW; x++)
                {
                    int idx = y * PaintTexW + x;
                    if (hasWoodBase)
                    {
                        // Copy exact cedar woodgrain from Station 1-4 (_woodBaseClean) so placing onto Station 5 is 100% seamless!
                        int srcX = Mathf.Clamp(Mathf.RoundToInt(((float)x / (PaintTexW - 1)) * (WoodTexW - 1)), 0, WoodTexW - 1);
                        _paintCanvasPixels[idx] = _woodBaseClean[srcY * WoodTexW + srcX];
                    }
                    else
                    {
                        float g2 = Mathf.Sin((x * 0.14f + y * 0.45f)) * 0.025f;
                        byte r = (byte)Mathf.Clamp(Mathf.RoundToInt((0.64f + grain + g2) * 255f), 0, 255);
                        byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((0.44f + grain * 0.8f + g2) * 255f), 0, 255);
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((0.27f + grain * 0.6f) * 255f), 0, 255);
                        _paintCanvasPixels[idx] = new Color32(r, g, b, 255);
                    }
                    _paintCanvasMask[idx] = false;
                }
            }
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public void PaintBrushAt(float u01, float rollAngleDeg, Color paintColor, float inkLoad01 = 1f, int brushSizeMode = 0)
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            inkLoad01 = Mathf.Clamp01(inkLoad01);
            if (inkLoad01 <= 0.01f) return;

            // Top-front face visible directly under the overhead brush & camera corresponds to v = (0.375 - rollAngleDeg/360) mod 1
            float topV = ((0.375f - (rollAngleDeg / 360f)) % 1f + 1f) % 1f;
            int cx = Mathf.Clamp(Mathf.RoundToInt(u01 * (PaintTexW - 1)), 0, PaintTexW - 1);
            // 3 brush sizes: 0 = Wide (base coat), 1 = Fine (stripes/bands), 2 = Ultra-Fine (razor-thin detailing & delicate spirals!)
            float widthScale = Mathf.Lerp(0.58f, 1.05f, Mathf.SmoothStep(0f, 1f, inkLoad01));
            float baseRx = brushSizeMode == 2 ? 0.012f : (brushSizeMode == 1 ? 0.034f : 0.082f);
            float baseRy = brushSizeMode == 2 ? 0.036f : (brushSizeMode == 1 ? 0.100f : 0.230f);
            int radX = Mathf.Max(1, Mathf.RoundToInt(PaintTexW * baseRx * widthScale));
            int radY = Mathf.Max(1, Mathf.RoundToInt(PaintTexH * baseRy * Mathf.Lerp(0.65f, 1.04f, inkLoad01)));
            bool crispEdge = brushSizeMode >= 1;

            int xMin = Mathf.Max(0, cx - radX);
            int xMax = Mathf.Min(PaintTexW - 1, cx + radX);
            int cy = Mathf.RoundToInt(topV * PaintTexH) % PaintTexH;
            float baseOpacity = Mathf.Lerp(0.28f, 0.98f, Mathf.SmoothStep(0f, 0.45f, inkLoad01));

            for (int dy = -radY; dy <= radY; dy++)
            {
                int py = (cy + dy + PaintTexH) % PaintTexH;
                float ny = (float)dy / radY;
                // Subtle bristle fiber streaks — much more visible when ink runs low (authentic dry-brush look!)
                float bristleFiber = 0.5f + 0.5f * Mathf.Sin(py * 2.35f + u01 * 5.0f);
                if (inkLoad01 < 0.32f && bristleFiber < Mathf.Lerp(0.72f, 0.15f, inkLoad01 / 0.32f))
                    continue;

                for (int px = xMin; px <= xMax; px++)
                {
                    float nx = (float)(px - cx) / Mathf.Max(1, radX);
                    float distSq = nx * nx + ny * ny;
                    if (distSq > 1.12f) continue;

                    // Slight soft brush edge + micro bristle sheen variation
                    float edgeFade = crispEdge ? Mathf.Clamp01(1.30f - distSq * 0.92f) : Mathf.Clamp01(1.15f - distSq * 0.72f);
                    float alpha = Mathf.Clamp01(baseOpacity * edgeFade);
                    float sheen = 0.94f + bristleFiber * 0.10f;
                    byte pr = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.r * sheen * 255f), 0, 255);
                    byte pg = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.g * sheen * 255f), 0, 255);
                    byte pb = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.b * sheen * 255f), 0, 255);

                    int idx = py * PaintTexW + px;
                    if (alpha >= 0.92f)
                    {
                        _paintCanvasPixels[idx] = new Color32(pr, pg, pb, 255);
                    }
                    else
                    {
                        Color32 cur = _paintCanvasPixels[idx];
                        _paintCanvasPixels[idx] = new Color32(
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.r, pr, alpha)),
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.g, pg, alpha)),
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.b, pb, alpha)),
                            255);
                    }

                    if (!_paintCanvasMask[idx] && alpha >= 0.42f)
                    {
                        _paintCanvasMask[idx] = true;
                        _paintCanvasPaintedCount++;
                    }
                }
            }
            HasCustomPaintedTexture = true;
            LivePaintCoverage01 = (float)_paintCanvasPaintedCount / (PaintTexW * PaintTexH);
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public void PaintDripBlobAt(float u01, float rollAngleDeg, Color paintColor)
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            // Overloaded brush leaves a messy thick gravity run/blob dripping sideways down the barrel!
            float topV = ((0.375f - (rollAngleDeg / 360f)) % 1f + 1f) % 1f;
            int cx = Mathf.Clamp(Mathf.RoundToInt(u01 * (PaintTexW - 1)), 2, PaintTexW - 3);
            int cy = Mathf.RoundToInt(topV * PaintTexH) % PaintTexH;
            int dripLen = Mathf.Max(6, Mathf.RoundToInt(PaintTexH * 0.28f));

            Color thickDark = paintColor * 0.72f;
            for (int step = 0; step <= dripLen; step++)
            {
                float t = step / (float)dripLen;
                int py = (cy + step + PaintTexH) % PaintTexH;
                // Slightly wider bulbous droplet at bottom of the drip run
                int halfW = t > 0.72f ? 4 : (t < 0.22f ? 3 : 2);
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    int px = Mathf.Clamp(cx + dx, 0, PaintTexW - 1);
                    float edge = Mathf.Abs(dx) / (float)Mathf.Max(1, halfW);
                    Color c = UnityEngine.Color.Lerp(paintColor * 1.05f, thickDark, edge * 0.85f);
                    int idx = py * PaintTexW + px;
                    _paintCanvasPixels[idx] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        255);
                    if (!_paintCanvasMask[idx])
                    {
                        _paintCanvasMask[idx] = true;
                        _paintCanvasPaintedCount++;
                    }
                }
            }
            HasCustomPaintedTexture = true;
            LivePaintCoverage01 = (float)_paintCanvasPaintedCount / (PaintTexW * PaintTexH);
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public int GetDistinctPaintedColorCount()
        {
            if (_paintCanvasPixels == null || _paintCanvasMask == null || _paintCanvasPaintedCount < 40)
                return 0;

            // Bucket painted pixels into coarse 4x4x4 RGB color bins to detect genuine multi-color / pattern work
            var bins = new System.Collections.Generic.Dictionary<int, int>();
            for (int idx = 0; idx < _paintCanvasPixels.Length; idx++)
            {
                if (!_paintCanvasMask[idx]) continue;
                Color32 c = _paintCanvasPixels[idx];
                int key = ((c.r >> 6) << 4) | ((c.g >> 6) << 2) | (c.b >> 6);
                bins.TryGetValue(key, out int cur);
                bins[key] = cur + 1;
            }
            int threshold = Mathf.Max(24, Mathf.RoundToInt(_paintCanvasPaintedCount * 0.085f));
            int distinct = 0;
            foreach (var kv in bins)
                if (kv.Value >= threshold) distinct++;
            return distinct;
        }

        public PencilColor GetDominantPaintedColor(PencilColor fallback)
        {
            if (_paintCanvasPixels == null || _paintCanvasMask == null || _paintCanvasPaintedCount <= 0)
                return fallback;

            PencilColor[] palette = { PencilColor.Yellow, PencilColor.Red, PencilColor.White, PencilColor.Green, PencilColor.Teal, PencilColor.Black };
            Color[] paletteRgb = new Color[palette.Length];
            int[] counts = new int[palette.Length];
            for (int i = 0; i < palette.Length; i++) paletteRgb[i] = GetUnityColor(palette[i]);

            for (int idx = 0; idx < _paintCanvasPixels.Length; idx++)
            {
                if (!_paintCanvasMask[idx]) continue;
                Color32 c = _paintCanvasPixels[idx];
                float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
                int best = 0;
                float bestDist = float.MaxValue;
                for (int p = 0; p < palette.Length; p++)
                {
                    float dr = r - paletteRgb[p].r;
                    float dg = g - paletteRgb[p].g;
                    float db = b - paletteRgb[p].b;
                    float d = dr * dr + dg * dg + db * db;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = p;
                    }
                }
                counts[best]++;
            }

            int topIdx = 0;
            for (int p = 1; p < counts.Length; p++)
                if (counts[p] > counts[topIdx]) topIdx = p;
            return counts[topIdx] > 0 ? palette[topIdx] : fallback;
        }
    }
}
