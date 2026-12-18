using UnityEngine;

namespace ThePencilRoom
{
    public partial class PencilItem : MonoBehaviour
    {
        private void BuildDeformableDoughMesh(MeshFilter mf)
        {
            const int rings = 16;
            const int sectors = 24;
            int vertCount = (rings + 1) * (sectors + 1);
            _doughBaseDirs = new Vector3[vertCount];
            _doughVerts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new System.Collections.Generic.List<int>(rings * sectors * 6);

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= sectors; s++)
                {
                    float u = s / (float)sectors;
                    float theta = u * Mathf.PI * 2f;
                    // Unit sphere direction (aligned along X for rolling elongation!)
                    float nx = Mathf.Cos(phi);
                    float sinPhi = Mathf.Sin(phi);
                    float ny = sinPhi * Mathf.Sin(theta);
                    float nz = sinPhi * Mathf.Cos(theta);
                    int idx = r * (sectors + 1) + s;
                    _doughBaseDirs[idx] = new Vector3(nx, ny, nz);
                    _doughVerts[idx] = _doughBaseDirs[idx] * 0.045f;
                    uvs[idx] = new Vector2(u, v);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int v00 = r * (sectors + 1) + s;
                    int v01 = v00 + 1;
                    int v10 = (r + 1) * (sectors + 1) + s;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                }
            }

            _doughMesh = new Mesh { name = "BakeryDoughSoftMesh" };
            _doughMesh.MarkDynamic();
            _doughMesh.vertices = _doughVerts;
            _doughMesh.uv = uvs;
            _doughMesh.triangles = tris.ToArray();
            _doughMesh.RecalculateNormals();
            _doughMesh.RecalculateBounds();
            mf.sharedMesh = _doughMesh;
        }

        private void UpdateDoughDeformation()
        {
            if (_doughMesh == null || _doughBaseDirs == null || _doughVerts == null) return;
            float sq = Mathf.Clamp01(LiveKneadSquish);
            float roll = Mathf.Clamp01(LiveRollStretch);
            float lumpAmt = (1f - Mathf.Clamp01(MixHomogeneity)) * (1f - roll);
            float phase = Time.time * 5.2f;

            // Morph smoothly from chubby baker's dough ball (radius ~0.044) -> slender cylindrical lead rod (halfLen 0.128, rad 0.0115)
            float cyl = Mathf.SmoothStep(0f, 1f, roll);
            float halfLenX = Mathf.Lerp(0.046f, 0.126f, cyl);
            float radYZ = Mathf.Lerp(0.042f, 0.0125f, cyl);
            float sqY = 1f - sq * (roll > 0.05f ? 0.22f : 0.36f);
            float sqZ = 1f / Mathf.Sqrt(Mathf.Max(0.50f, sqY));

            for (int i = 0; i < _doughBaseDirs.Length; i++)
            {
                Vector3 d = _doughBaseDirs[i];
                float lump = lumpAmt > 0.01f
                    ? (Mathf.Sin(d.x * 9f + phase) * Mathf.Cos(d.z * 8f - phase * 0.7f) + Mathf.Sin(d.y * 11f)) * 0.0048f * lumpAmt
                    : 0f;

                // Clean pinch-free capsule puff along X during rolling (no singularity at poles!)
                float barrelPuff = Mathf.Lerp(1f, 1f + 0.28f * (1f - d.x * d.x), cyl);
                float endPush = Mathf.Lerp(d.x, Mathf.Sign(d.x) * Mathf.Sqrt(Mathf.Abs(d.x)), cyl * 0.55f);

                float vx = endPush * halfLenX * Mathf.Lerp(1f, sqZ, 1f - cyl) + lump;
                float vy = d.y * radYZ * barrelPuff * sqY + lump * 0.6f;
                float vz = d.z * radYZ * barrelPuff * sqZ + lump;

                // Ground bottom cleanly onto bowl/pastry board surface
                float floorY = -radYZ * 0.80f;
                if (vy < floorY) vy = Mathf.Lerp(vy, floorY, 0.75f);
                _doughVerts[i] = new Vector3(vx, vy, vz);
            }

            _doughMesh.vertices = _doughVerts;
            _doughMesh.RecalculateNormals();
            _doughMesh.RecalculateBounds();
        }

        private void UpdateDoughMarbleTexture(float g01, float wet01, float mix01)
        {
            if (_matDough == null) return;
            if (_doughTex != null
                && Mathf.Abs(mix01 - _lastDoughTexMix) < 0.025f
                && Mathf.Abs(g01 - _lastDoughTexGraphite) < 0.025f
                && Mathf.Abs(wet01 - _lastDoughTexWet) < 0.04f)
                return;

            const int size = 64;
            if (_doughTex == null)
            {
                _doughTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "DoughMarbleTex",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear
                };
                _doughTexPixels = new Color32[size * size];
                if (_matDough.HasProperty("_BaseMap")) _matDough.SetTexture("_BaseMap", _doughTex);
                if (_matDough.HasProperty("_MainTex")) _matDough.SetTexture("_MainTex", _doughTex);
            }

            _lastDoughTexMix = mix01;
            _lastDoughTexGraphite = g01;
            _lastDoughTexWet = wet01;

            // Unmixed: distinct black charcoal graphite + white kaolin clay swirls
            // Mixed (mix01 -> 1): smoothly blends into uniform cool graphite-clay GREY (no warm yellow tint!)
            float greyBase = Mathf.Lerp(0.54f, 0.23f, g01) * Mathf.Lerp(1.0f, 0.74f, wet01);
            float blackVal = 0.07f * Mathf.Lerp(1.0f, 0.75f, wet01);
            float whiteVal = 0.88f * Mathf.Lerp(1.0f, 0.80f, wet01);
            float splitThreshold = Mathf.Lerp(0.38f, 0.68f, g01);
            float blendToGrey = Mathf.SmoothStep(0f, 1f, mix01);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float swirl = Mathf.Sin((u * 3.0f + Mathf.Sin(v * 6.283f) * 0.45f) * 6.283f) * 0.5f + 0.5f;
                    float fine = Mathf.Sin((u * 9.0f - v * 7.0f) * 6.283f) * 0.22f
                               + Mathf.Cos((u * 13.0f + v * 11.0f) * 6.283f) * 0.14f;
                    float n = Mathf.Clamp01(swirl + fine);
                    float rawBW = n < splitThreshold ? blackVal : whiteVal;
                    float streak = Mathf.Lerp(rawBW, greyBase, blendToGrey);
                    // Subtle cool-neutral graphite grey (tiny blue bias so warm workshop light keeps it crisp grey!)
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 246f), 0, 255);
                    byte gr = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 250f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 255f), 0, 255);
                    _doughTexPixels[y * size + x] = new Color32(r, gr, b, 255);
                }
            }
            _doughTex.SetPixels32(_doughTexPixels);
            _doughTex.Apply(false, false);
        }

        private void BuildLatheBodyMesh(Transform parent)
        {
            var go = new GameObject("LatheBody");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _matCedarMatch != null ? _matCedarMatch : _matWood;

            const int segsX = 16;
            const int segsR = 24; // Multiple of 8 -> hits exact 45/135/225/315 deg square corners cleanly at roundT=0!
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            // +2 center cap vertices so both ends are solid
            _latheVerts = new Vector3[bodyVerts + 2];
            var uvs = new Vector2[bodyVerts + 2];
            var tris = new System.Collections.Generic.List<int>();

            for (int ix = 0; ix <= segsX; ix++)
            {
                float u = (float)ix / segsX;
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    // Continuous 0..1 wood grain along full pencil length (zero mid-barrel UV seam!)
                    uvs[ix * ringStride + ir] = new Vector2(u, v);
                }
            }
            uvs[bodyVerts] = new Vector2(0.5f, 0.5f);
            uvs[bodyVerts + 1] = new Vector2(0.5f, 0.5f);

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
            // Left cap (-X) and Right cap (+X)
            int leftCenter = bodyVerts;
            int rightCenter = bodyVerts + 1;
            int rightRingStart = segsX * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                tris.Add(leftCenter); tris.Add(ir); tris.Add(ir + 1);
                tris.Add(rightCenter); tris.Add(rightRingStart + ir + 1); tris.Add(rightRingStart + ir);
            }

            _latheMesh = new Mesh { name = "LatheBodyMesh" };
            _latheMesh.MarkDynamic();
            _latheMesh.vertices = _latheVerts;
            _latheMesh.uv = uvs;
            _latheMesh.triangles = tris.ToArray();
            mf.sharedMesh = _latheMesh;
            _latheBody = go.transform;
            _latheBody.gameObject.SetActive(false);
            UpdateLatheDeformation();
        }

        private void UpdateLatheDeformation()
        {
            if (_latheMesh == null || _latheVerts == null) return;
            const int segsX = 16;
            const int segsR = 24;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            // Exact length of pressed wood block (-0.150..+0.150); trims front collar cleanly without squishing as wood is shaved off!
            float minX = TipSharpness >= 0.02f ? GetCollarLocalX() : (-0.150f + Mathf.Clamp(SharpenedLengthLoss, 0f, 0.58f) * 0.19f);
            float maxX = 0.150f;
            float crookedAmp = TipSharpness >= 0.08f ? (1f - Mathf.Clamp01(TipSymmetry)) * 0.014f : 0f;

            for (int ix = 0; ix <= segsX; ix++)
            {
                float tX = (float)ix / segsX;
                float rLeft = LatheSegRound[Mathf.Clamp(ix - 1, 0, segsX - 1)];
                float rRight = LatheSegRound[Mathf.Clamp(ix, 0, segsX - 1)];
                float roundT = Mathf.Clamp01(0.5f * (rLeft + rRight));
                float overThin = Mathf.Max(0f, 0.5f * (rLeft + rRight) - 1f);
                float targetRad = Mathf.Max(0.0145f, 0.0195f - overThin * 0.0055f);
                float smoothT = Mathf.SmoothStep(0f, 1f, roundT);
                // Seamless vertical centerline: matches pressed BaseWood+TopWood (+0.009) -> rounded WoodCone/Ferrule (+0.010)!
                float centerY = Mathf.Lerp(0.009f, 0.010f, smoothT);

                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);
                    float ringMinX = minX + Mathf.Sin(ang + 0.7f) * crookedAmp;
                    float x = Mathf.Lerp(ringMinX, maxX, tX);
                    // At roundT=0: exact crisp 90-deg pressed cedar block (0.044 H x 0.044 W, Y=[-0.013..+0.031], Z=[-0.022..+0.022])!
                    // At roundT=1: exact rounded cedar barrel (radius 0.0195, diameter 0.0390) matching Station 5 & Station 6!
                    float maxAxis = Mathf.Max(Mathf.Abs(ca), Mathf.Abs(sa));
                    float sqY = (sa / Mathf.Max(0.001f, maxAxis)) * 0.022f;
                    float sqZ = (ca / Mathf.Max(0.001f, maxAxis)) * 0.022f;
                    float rdY = sa * targetRad;
                    float rdZ = ca * targetRad;
                    _latheVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Lerp(sqY, rdY, smoothT), Mathf.Lerp(sqZ, rdZ, smoothT));
                }
            }
            float capY = Mathf.Lerp(0.009f, 0.010f, Mathf.Clamp01(LatheSegRound[0]));
            _latheVerts[bodyVerts] = new Vector3(minX, capY, 0f);
            _latheVerts[bodyVerts + 1] = new Vector3(maxX, capY, 0f);

            _latheMesh.vertices = _latheVerts;
            _latheMesh.RecalculateNormals();
            _latheMesh.RecalculateBounds();
        }
    }
}
