using UnityEngine;

namespace ThePencilRoom
{
    public partial class PencilItem : MonoBehaviour
    {
        private void EnsureDenseCarveMesh(Texture2D cedarSrc)
        {
            if (_carveMf == null || _carveGridInitialized) return;
            _carveGridInitialized = true;
            _heightGrid = new float[GridX + 1, GridZ + 1];
            _splinterGrid = new bool[GridX + 1, GridZ + 1];

            const float botY = 0.0040f;
            const float topY = 0.0145f;
            const float halfW = 0.0260f;

            int topCount = (GridX + 1) * (GridZ + 1);
            int skirtSideVerts = (GridX + 1) * 4;
            int skirtEndVerts = (GridZ + 1) * 4;
            int totalVerts = topCount + skirtSideVerts + skirtEndVerts;

            _carveVerts = new Vector3[totalVerts];
            _carveUvs = new Vector2[totalVerts];

            for (int ix = 0; ix <= GridX; ix++)
            {
                float u = ix / (float)GridX;
                float x = Mathf.Lerp(-0.149f, 0.149f, u);
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float v = iz / (float)GridZ;
                    float z = Mathf.Lerp(-halfW, halfW, v);
                    int idx = ix * (GridZ + 1) + iz;
                    _carveVerts[idx] = new Vector3(x, topY, z);
                    _carveUvs[idx] = new Vector2(u, v);
                }
            }

            var tris = new System.Collections.Generic.List<int>(GridX * GridZ * 6 + (GridX + GridZ) * 12);
            for (int ix = 0; ix < GridX; ix++)
            {
                for (int iz = 0; iz < GridZ; iz++)
                {
                    int v00 = ix * (GridZ + 1) + iz;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * (GridZ + 1) + iz;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                }
            }

            // Two watertight Z side skirts (-halfW and +halfW)
            int cursor = topCount;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -halfW : halfW;
                int sBase = cursor;
                for (int ix = 0; ix <= GridX; ix++)
                {
                    float u = ix / (float)GridX;
                    float x = Mathf.Lerp(-0.149f, 0.149f, u);
                    _carveVerts[cursor] = new Vector3(x, botY, z);
                    _carveUvs[cursor] = new Vector2(u, 0.05f);
                    cursor++;
                    _carveVerts[cursor] = new Vector3(x, topY, z);
                    _carveUvs[cursor] = new Vector2(u, 0.25f);
                    cursor++;
                }
                for (int ix = 0; ix < GridX; ix++)
                {
                    int b0 = sBase + ix * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (side == 0) { tris.Add(b0); tris.Add(t0); tris.Add(t1); tris.Add(b0); tris.Add(t1); tris.Add(b1); }
                    else { tris.Add(b0); tris.Add(t1); tris.Add(t0); tris.Add(b0); tris.Add(b1); tris.Add(t1); }
                }
            }

            // Two watertight X end caps (-0.149 and +0.149)
            for (int end = 0; end < 2; end++)
            {
                float x = end == 0 ? -0.149f : 0.149f;
                float uEdge = end == 0 ? 0.02f : 0.98f;
                int eBase = cursor;
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float v = iz / (float)GridZ;
                    float z = Mathf.Lerp(-halfW, halfW, v);
                    _carveVerts[cursor] = new Vector3(x, botY, z);
                    _carveUvs[cursor] = new Vector2(uEdge, v);
                    cursor++;
                    _carveVerts[cursor] = new Vector3(x, topY, z);
                    _carveUvs[cursor] = new Vector2(uEdge, v);
                    cursor++;
                }
                for (int iz = 0; iz < GridZ; iz++)
                {
                    int b0 = eBase + iz * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (end == 0) { tris.Add(b0); tris.Add(t1); tris.Add(t0); tris.Add(b0); tris.Add(b1); tris.Add(t1); }
                    else { tris.Add(b0); tris.Add(t0); tris.Add(t1); tris.Add(b0); tris.Add(t1); tris.Add(b1); }
                }
            }

            _carveTris = tris.ToArray();
            _carveMesh = new Mesh { name = "CarvedWoodDenseGrid" };
            _carveMesh.MarkDynamic();
            _carveMesh.vertices = _carveVerts;
            _carveMesh.uv = _carveUvs;
            _carveMesh.triangles = _carveTris;
            _carveMesh.RecalculateNormals();
            _carveMesh.RecalculateTangents();
            _carveMesh.RecalculateBounds();
            _carveMf.sharedMesh = _carveMesh;
            if (_carveCol != null) _carveCol.sharedMesh = _carveMesh;

            // Runtime 1024x256 wood wear texture (knots, grain slant, moisture, center pencil guide, freshly carved wood)
            _runtimeWoodTex = new Texture2D(WoodTexW, WoodTexH, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 16,
                mipMapBias = -0.35f
            };
            _woodPixels = new Color32[WoodTexW * WoodTexH];
            _woodBaseClean = new Color32[WoodTexW * WoodTexH];
            BuildCleanWoodBaseBuffer(cedarSrc);
            RepaintWoodBaseDetails();
            if (_matCedarMatch != null)
            {
                if (_matCedarMatch.HasProperty("_BaseMap")) _matCedarMatch.SetTexture("_BaseMap", _runtimeWoodTex);
                _matCedarMatch.mainTexture = _runtimeWoodTex;
            }
        }

        private void BuildCleanWoodBaseBuffer(Texture2D src)
        {
            Color32[] srcPx = null;
            int sw = 0, sh = 0;
            if (src != null && src.isReadable)
            {
                srcPx = src.GetPixels32();
                sw = src.width;
                sh = src.height;
            }
            float ang = WoodGrainAngleDeg * 0.45f * Mathf.Deg2Rad;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);

            for (int y = 0; y < WoodTexH; y++)
            {
                float v = y / (float)(WoodTexH - 1);
                for (int x = 0; x < WoodTexW; x++)
                {
                    float u = x / (float)(WoodTexW - 1);
                    Color c;
                    if (srcPx != null && sw > 0 && sh > 0)
                    {
                        float rx = (u - 0.5f) * ca - (v - 0.5f) * sa * 0.25f + 0.5f;
                        float ry = (u - 0.5f) * sa * 1.4f + (v - 0.5f) * ca * 0.45f + 0.5f;
                        int sx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(rx, 1f) * (sw - 1)), 0, sw - 1);
                        int sy = Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(ry, 1f) * (sh - 1)), 0, sh - 1);
                        c = srcPx[sy * sw + sx];
                    }
                    else
                    {
                        float gWave = Mathf.Sin((v * 26f + u * Mathf.Tan(ang) * 4f) + Mathf.Sin(u * 14f) * 0.6f);
                        float shade = 0.88f + 0.12f * gWave;
                        c = new Color(0.76f * shade, 0.54f * shade, 0.36f * shade, 1f);
                    }
                    _woodBaseClean[y * WoodTexW + x] = c;
                }
            }
        }

        private void RepaintWoodBaseDetails()
        {
            if (_woodBaseClean == null || _woodPixels == null || _runtimeWoodTex == null) return;
            System.Array.Copy(_woodBaseClean, _woodPixels, _woodPixels.Length);

            void PaintKnot(int seg, float zBias)
            {
                if (seg < 0 || seg >= CarveSegCount) return;
                float cu = (seg + 0.5f) / CarveSegCount;
                float cv = 0.5f + zBias;
                for (int y = 0; y < WoodTexH; y++)
                {
                    float dv = (y / (float)(WoodTexH - 1) - cv) / 0.18f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float du = (x / (float)(WoodTexW - 1) - cu) / 0.042f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d >= 1.35f) continue;
                        float core = Mathf.Clamp01(1f - d / 0.55f);
                        float rings = Mathf.Clamp01(1f - d / 1.35f) * (0.55f + 0.45f * Mathf.Sin(d * 18f));
                        float w = Mathf.Clamp01(core * 0.85f + rings * 0.42f);
                        Color32 src = _woodPixels[y * WoodTexW + x];
                        Color knotCol = UnityEngine.Color.Lerp(new Color(0.36f, 0.21f, 0.12f), new Color(0.20f, 0.11f, 0.07f), core);
                        _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(src, knotCol, w * 0.82f);
                    }
                }
            }

            if (KnotSeg >= 0) PaintKnot(KnotSeg, 0.22f);
            if (KnotSeg2 >= 0) PaintKnot(KnotSeg2, -0.04f);

            // Weak fiber pale patch
            if (WeakSeg >= 0)
            {
                float cu = (WeakSeg + 0.5f) / CarveSegCount;
                for (int y = 0; y < WoodTexH; y++)
                {
                    float dv = (y / (float)(WoodTexH - 1) - 0.5f) / 0.34f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float du = (x / (float)(WoodTexW - 1) - cu) / 0.045f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d < 1.0f)
                        {
                            float w = (1f - d) * 0.36f;
                            _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(_woodPixels[y * WoodTexW + x], new Color(0.88f, 0.78f, 0.62f), w);
                        }
                    }
                }
            }

            // Damp moisture stain blotch
            if (WoodMoisture > 0.56f)
            {
                float dampStr = Mathf.Lerp(0.18f, 0.52f, Mathf.InverseLerp(0.56f, 0.90f, WoodMoisture));
                for (int y = 0; y < WoodTexH; y++)
                {
                    float v = y / (float)(WoodTexH - 1);
                    float dv = (v - 0.5f) / 0.42f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float u = x / (float)(WoodTexW - 1);
                        float du = (u - 0.52f) / 0.40f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d < 1.0f)
                        {
                            float w = (1f - d * d) * dampStr;
                            _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(_woodPixels[y * WoodTexW + x], new Color(0.24f, 0.21f, 0.18f), w);
                        }
                    }
                }
            }

            // Thin subtle carpenter's graphite center guide line
            int midY = WoodTexH / 2;
            for (int x = 10; x < WoodTexW - 10; x++)
            {
                int idx = midY * WoodTexW + x;
                _woodPixels[idx] = UnityEngine.Color.Lerp(_woodPixels[idx], new Color(0.25f, 0.25f, 0.27f), 0.52f);
            }

            _runtimeWoodTex.SetPixels32(_woodPixels);
            _runtimeWoodTex.Apply(true, false);
        }

        public bool ApplyCarveBrush(float knifeLocalX, float knifeLocalZ, float addDepth, bool splintered)
        {
            if (!_carveGridInitialized) EnsureDenseCarveMesh(Resources.Load<Texture2D>("Art/T_CedarWood_Base"));
            if (_heightGrid == null) return false;
            _hasHeightGridEdits = true;

            const float halfLen = 0.149f;
            const float halfW = 0.0260f;
            float rx = 0.0155f;
            float rz = splintered ? 0.0094f : 0.0074f;

            int ixMin = Mathf.Max(0, Mathf.FloorToInt(((knifeLocalX - rx + halfLen) / (halfLen * 2f)) * GridX));
            int ixMax = Mathf.Min(GridX, Mathf.CeilToInt(((knifeLocalX + rx + halfLen) / (halfLen * 2f)) * GridX));
            int izMin = Mathf.Max(0, Mathf.FloorToInt(((knifeLocalZ - rz + halfW) / (halfW * 2f)) * GridZ));
            int izMax = Mathf.Min(GridZ, Mathf.CeilToInt(((knifeLocalZ + rz + halfW) / (halfW * 2f)) * GridZ));

            bool changed = false;
            for (int ix = ixMin; ix <= ixMax; ix++)
            {
                float vx = Mathf.Lerp(-halfLen, halfLen, ix / (float)GridX);
                float tx = Mathf.Abs(vx - knifeLocalX) / rx;
                if (tx >= 1f) continue;
                float wx = 1f - tx * tx * (3f - 2f * tx);

                for (int iz = izMin; iz <= izMax; iz++)
                {
                    float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                    float tz = Mathf.Abs(vz - knifeLocalZ) / rz;
                    if (tz >= 1f) continue;
                    // Concave smooth U-channel cross-section
                    float wz = 1f - tz * tz * (3f - 2f * tz);

                    float prev = _heightGrid[ix, iz];
                    float next = Mathf.Clamp(prev + addDepth * wx * wz, 0f, 1.20f);
                    if (next > prev + 0.001f || (splintered && !_splinterGrid[ix, iz]))
                    {
                        _heightGrid[ix, iz] = next;
                        if (splintered) _splinterGrid[ix, iz] = true;
                        changed = true;
                    }
                }
            }

            if (!changed) return false;

            // Sync logical CarveSegCount (20 segments) from the dense heightmap so all scoring/UI stays 100% intact
            int colsPerSeg = GridX / CarveSegCount;
            for (int s = 0; s < CarveSegCount; s++)
            {
                int c0 = s * colsPerSeg;
                int c1 = (s == CarveSegCount - 1) ? GridX : (s + 1) * colsPerSeg;
                float peakDepth = 0f;
                float weightedZ = 0f;
                float weightSum = 0f;
                bool anySp = false;

                for (int ix = c0; ix <= c1; ix++)
                {
                    for (int iz = 0; iz <= GridZ; iz++)
                    {
                        float d = _heightGrid[ix, iz];
                        if (d > peakDepth) peakDepth = d;
                        if (d > 0.05f)
                        {
                            float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                            weightedZ += vz * d;
                            weightSum += d;
                        }
                        if (_splinterGrid[ix, iz] && d > 0.12f) anySp = true;
                    }
                }
                SegDepth[s] = peakDepth;
                if (weightSum > 0.001f) SegOffsetZ[s] = Mathf.Clamp(weightedZ / weightSum, -0.013f, 0.013f);
                if (anySp) SegSplintered[s] = true;
            }

            // Paint fresh carved inner wood & shadow shading directly onto affected texture strip
            PaintWoodPixelsFromGrid(
                Mathf.FloorToInt((ixMin / (float)GridX) * (WoodTexW - 1)),
                Mathf.CeilToInt((ixMax / (float)GridX) * (WoodTexW - 1)),
                Mathf.FloorToInt((izMin / (float)GridZ) * (WoodTexH - 1)),
                Mathf.CeilToInt((izMax / (float)GridZ) * (WoodTexH - 1))
            );
            ApplyHeightGridToMeshVertices();
            return true;
        }

        private void PaintWoodPixelsFromGrid(int px0, int px1, int py0, int py1)
        {
            if (_woodPixels == null || _woodBaseClean == null || _runtimeWoodTex == null) return;
            px0 = Mathf.Clamp(px0, 0, WoodTexW - 1);
            px1 = Mathf.Clamp(px1, 0, WoodTexW - 1);
            py0 = Mathf.Clamp(py0, 0, WoodTexH - 1);
            py1 = Mathf.Clamp(py1, 0, WoodTexH - 1);

            for (int y = py0; y <= py1; y++)
            {
                float fz = (y / (float)(WoodTexH - 1)) * GridZ;
                int iz0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, GridZ - 1);
                float tz = fz - iz0;
                for (int x = px0; x <= px1; x++)
                {
                    float fx = (x / (float)(WoodTexW - 1)) * GridX;
                    int ix0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, GridX - 1);
                    float tx = fx - ix0;

                    float d00 = _heightGrid[ix0, iz0];
                    float d10 = _heightGrid[ix0 + 1, iz0];
                    float d01 = _heightGrid[ix0, iz0 + 1];
                    float d11 = _heightGrid[ix0 + 1, iz0 + 1];
                    float d = Mathf.Lerp(Mathf.Lerp(d00, d10, tx), Mathf.Lerp(d01, d11, tx), tz);
                    if (d <= 0.02f) continue;

                    bool sp = _splinterGrid[ix0, iz0] || _splinterGrid[ix0 + 1, iz0] || d > 1.04f;
                    int idx = y * WoodTexW + x;
                    UnityEngine.Color baseCol = _woodPixels[idx];
                    if (sp)
                    {
                        UnityEngine.Color tearCol = new UnityEngine.Color(0.26f, 0.13f, 0.09f);
                        _woodPixels[idx] = UnityEngine.Color.Lerp(baseCol, tearCol, Mathf.Clamp01(0.55f + (d - 0.5f) * 0.4f));
                    }
                    else
                    {
                        // Deep shadowed center trench + warm golden lower bevel lip
                        Color coreShadow = new Color(0.22f, 0.11f, 0.06f);
                        Color lowerLip = new Color(0.86f, 0.62f, 0.36f);
                        float lipFactor = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(d - 0.28f) / 0.28f);
                        Color grooveTint = UnityEngine.Color.Lerp(coreShadow, lowerLip, lipFactor * 0.72f);
                        _woodPixels[idx] = UnityEngine.Color.Lerp(baseCol, grooveTint, Mathf.Clamp01(0.45f + d * 0.50f));
                    }
                }
            }
            _runtimeWoodTex.SetPixels32(_woodPixels);
            _runtimeWoodTex.Apply(true, false);
        }

        private void ApplyHeightGridToMeshVertices()
        {
            if (_carveMesh == null || _carveVerts == null || _heightGrid == null) return;
            const float topY = 0.0145f;
            const float targetFloorY = 0.0022f;
            const float overFloorY = 0.0026f;

            for (int ix = 0; ix <= GridX; ix++)
            {
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float d = Mathf.Clamp(_heightGrid[ix, iz], 0f, 1.20f);
                    float y = d > 1f
                        ? Mathf.Lerp(targetFloorY, overFloorY, Mathf.Clamp01((d - 1f) * 5f))
                        : Mathf.Lerp(topY, targetFloorY, d);
                    int idx = ix * (GridZ + 1) + iz;
                    var v = _carveVerts[idx];
                    v.y = y;
                    _carveVerts[idx] = v;
                }
            }

            _carveMesh.vertices = _carveVerts;
            _carveMesh.RecalculateNormals();
            _carveMesh.RecalculateTangents();
            _carveMesh.RecalculateBounds();
            if (_carveCol != null && _carveCol.enabled)
            {
                _carveCol.sharedMesh = null;
                _carveCol.sharedMesh = _carveMesh;
            }
        }

        public void RebuildCarvedMesh()
        {
            if (_carveMf == null) return;
            if (!_carveGridInitialized) EnsureDenseCarveMesh(Resources.Load<Texture2D>("Art/T_CedarWood_Base"));

            // If SegDepth was mutated externally (e.g. Stage >= Grooved or automated script), project smoothly into dense grid
            if (!_hasHeightGridEdits && HasAnyCarvedSegments)
            {
                const float halfLen = 0.149f;
                const float halfW = 0.0260f;
                for (int ix = 0; ix <= GridX; ix++)
                {
                    float vx = Mathf.Lerp(-halfLen, halfLen, ix / (float)GridX);
                    float fs = ((vx + halfLen) / (halfLen * 2f)) * (CarveSegCount - 1);
                    int s0 = Mathf.Clamp(Mathf.FloorToInt(fs), 0, CarveSegCount - 1);
                    int s1 = Mathf.Min(CarveSegCount - 1, s0 + 1);
                    float t = fs - s0;
                    float segD = Mathf.Lerp(SegDepth[s0], SegDepth[s1], t);
                    float segZ = Mathf.Lerp(SegOffsetZ[s0], SegOffsetZ[s1], t);
                    bool sp = SegSplintered[s0] || SegSplintered[s1];
                    float rz = sp ? 0.0094f : 0.0074f;

                    for (int iz = 0; iz <= GridZ; iz++)
                    {
                        float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                        float tz = Mathf.Abs(vz - segZ) / rz;
                        if (tz < 1f && segD > 0.02f)
                        {
                            float wz = 1f - tz * tz * (3f - 2f * tz);
                            _heightGrid[ix, iz] = segD * wz;
                            _splinterGrid[ix, iz] = sp;
                        }
                        else
                        {
                            _heightGrid[ix, iz] = 0f;
                            _splinterGrid[ix, iz] = false;
                        }
                    }
                }
                PaintWoodPixelsFromGrid(0, WoodTexW - 1, 0, WoodTexH - 1);
            }

            ApplyHeightGridToMeshVertices();
        }
    }
}
