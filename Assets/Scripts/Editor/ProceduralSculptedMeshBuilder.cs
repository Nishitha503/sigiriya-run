#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SigiriyaRun.Editor
{
    public static class ProceduralSculptedMeshBuilder
    {
        private const string MeshesDir = "Assets/Meshes";

        public struct MeshSet
        {
            public Mesh sigiriyaRock;
            public Mesh mountainRidge;
            public Mesh organicBoulder;
            public Mesh palmFrond;
            public Mesh flutedPillar;
            public Mesh chamferedBlock;
        }

        public static MeshSet GenerateAllMeshes(bool forceRegenerate = false)
        {
            EnsureFolder(MeshesDir);

            return new MeshSet
            {
                sigiriyaRock = GetOrBuild("Mesh_SigiriyaRock", forceRegenerate, BuildSigiriyaRockMesh),
                mountainRidge = GetOrBuild("Mesh_MountainRidge", forceRegenerate, BuildMountainRidgeMesh),
                organicBoulder = GetOrBuild("Mesh_OrganicBoulder", forceRegenerate, BuildOrganicBoulderMesh),
                palmFrond = GetOrBuild("Mesh_PalmFrond", forceRegenerate, BuildPalmFrondMesh),
                flutedPillar = GetOrBuild("Mesh_FlutedPillar", forceRegenerate, BuildFlutedPillarMesh),
                chamferedBlock = GetOrBuild("Mesh_ChamferedBlock", forceRegenerate, BuildChamferedBlockMesh)
            };
        }

        private static Mesh GetOrBuild(string name, bool forceRegenerate, System.Func<Mesh> builder)
        {
            string path = $"{MeshesDir}/{name}.asset";
            if (!forceRegenerate)
            {
                Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                    return existing;
            }

            Mesh mesh = builder();
            mesh.name = name;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();

            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh BuildSigiriyaRockMesh()
        {
            const int rings = 20;
            const int segs = 36;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings; // 0 = base, 1 = summit
                float y = v;

                // Iconic Sigiriya Lion Rock profile: flared jungle skirt -> sheer slightly overhanging granite wall -> flat citadel plateau
                float profileRadius;
                if (v < 0.25f)
                    profileRadius = Mathf.Lerp(1.38f, 0.88f, v / 0.25f);
                else if (v < 0.78f)
                    profileRadius = Mathf.Lerp(0.88f, 1.02f, (v - 0.25f) / 0.53f);
                else if (v < 0.94f)
                    profileRadius = Mathf.Lerp(1.02f, 0.94f, (v - 0.78f) / 0.16f);
                else
                    profileRadius = Mathf.Lerp(0.94f, 0.0f, (v - 0.94f) / 0.06f);

                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float ang = u * Mathf.PI * 2f;

                    float strata = Mathf.Sin(v * 26f + Mathf.Cos(ang * 3f) * 0.7f) * 0.035f;
                    float crag = (Mathf.PerlinNoise(Mathf.Cos(ang) * 2.2f + 10f, v * 4.5f + 3f) - 0.5f) * 0.28f;
                    float buttress = Mathf.Max(0f, Mathf.Sin(ang * 5f + 0.6f)) * 0.12f * (1f - v * 0.6f);

                    float rad = Mathf.Max(0f, profileRadius * (1f + strata + crag + buttress));
                    float x = Mathf.Cos(ang) * rad * 1.15f;
                    float z = Mathf.Sin(ang) * rad * 0.78f;

                    // Keep summit plateau nearly flat for the ancient citadel ruins
                    float finalY = v > 0.94f ? 0.985f + (crag * 0.04f) : y + (crag * 0.03f);
                    verts.Add(new Vector3(x, finalY, z));
                    uvs.Add(new Vector2(u * 3f, v * 2.5f));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            return m;
        }

        private static Mesh BuildMountainRidgeMesh()
        {
            const int resX = 28;
            const int resZ = 14;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int iz = 0; iz <= resZ; iz++)
            {
                float vz = (float)iz / resZ;
                float z = vz - 0.5f;
                float depthFalloff = 1f - Mathf.Pow(Mathf.Abs(z * 2f), 1.8f);

                for (int ix = 0; ix <= resX; ix++)
                {
                    float vx = (float)ix / resX;
                    float x = vx - 0.5f;
                    float edgeFalloff = 1f - Mathf.Pow(Mathf.Abs(x * 2f), 2.2f);

                    float n1 = Mathf.PerlinNoise(vx * 3.8f + 4.1f, vz * 3.2f + 1.7f);
                    float n2 = Mathf.PerlinNoise(vx * 9.5f + 2.3f, vz * 7.5f + 6.4f) * 0.38f;
                    float ridge = Mathf.Pow(Mathf.Clamp01(n1 + n2), 1.35f);
                    float y = Mathf.Max(0f, ridge * depthFalloff * edgeFalloff);

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(vx * 4f, vz * 2f));
                }
            }

            int stride = resX + 1;
            for (int iz = 0; iz < resZ; iz++)
            {
                for (int ix = 0; ix < resX; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            return m;
        }

        private static Mesh BuildOrganicBoulderMesh()
        {
            const int lat = 10;
            const int lon = 14;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int y = 0; y <= lat; y++)
            {
                float v = (float)y / lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = (float)x / lon;
                    float theta = u * Mathf.PI * 2f;

                    Vector3 dir = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta)
                    );

                    float n1 = Mathf.PerlinNoise(dir.x * 1.9f + 5.2f, dir.z * 1.9f + dir.y * 1.3f + 3.1f);
                    float n2 = Mathf.PerlinNoise(dir.y * 3.4f + 8.7f, dir.x * 3.4f + 1.5f) * 0.35f;
                    float radius = 0.5f * Mathf.Lerp(0.76f, 1.24f, n1 * 0.72f + n2);

                    Vector3 p = dir * radius;
                    if (p.y < -0.26f) p.y = -0.26f + (p.y + 0.26f) * 0.25f; // flatter resting bottom
                    verts.Add(p);
                    uvs.Add(new Vector2(u * 2f, v * 2f));
                }
            }

            int stride = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * stride + x;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            return m;
        }

        private static Mesh BuildPalmFrondMesh()
        {
            const int lengthSegs = 9;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int i = 0; i <= lengthSegs; i++)
            {
                float t = (float)i / lengthSegs; // 0 = base, 1 = tip
                float z = t * 4.2f;
                // Graceful upward arch near crown then tropical droop toward tip
                float y = Mathf.Sin(t * Mathf.PI * 0.85f) * 0.58f - t * t * 1.15f;
                // Tapered leaf width with serrated feather silhouette
                float serration = (i % 2 == 0) ? 1.0f : 0.72f;
                float halfWidth = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.62f * serration;
                if (i == 0) halfWidth = 0.06f;
                if (i == lengthSegs) halfWidth = 0.02f;

                float droopEdge = -halfWidth * 0.28f;
                verts.Add(new Vector3(-halfWidth, y + droopEdge, z)); // left edge
                verts.Add(new Vector3(0f, y + 0.06f, z));             // central spine
                verts.Add(new Vector3(halfWidth, y + droopEdge, z));  // right edge

                uvs.Add(new Vector2(0f, t * 2f));
                uvs.Add(new Vector2(0.5f, t * 2f));
                uvs.Add(new Vector2(1f, t * 2f));
            }

            for (int i = 0; i < lengthSegs; i++)
            {
                int r0 = i * 3;
                int r1 = r0 + 3;
                // Top faces
                tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
                tris.Add(r0 + 1); tris.Add(r1); tris.Add(r1 + 1);
                tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r0 + 2);
                tris.Add(r0 + 2); tris.Add(r1 + 1); tris.Add(r1 + 2);
                // Bottom faces (double-sided so fronds look full from below!)
                tris.Add(r0); tris.Add(r0 + 1); tris.Add(r1);
                tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r1);
                tris.Add(r0 + 1); tris.Add(r0 + 2); tris.Add(r1 + 1);
                tris.Add(r0 + 2); tris.Add(r1 + 2); tris.Add(r1 + 1);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            return m;
        }

        private static Mesh BuildFlutedPillarMesh()
        {
            const int sides = 24; // 12 carved flutes around the shaft
            const int heightSegs = 8;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int h = 0; h <= heightSegs; h++)
            {
                float v = (float)h / heightSegs;
                float y = v - 0.5f;

                // Subtle architectural entasis + carved top/bottom rings
                float radScale = 1.0f;
                if (v < 0.12f || v > 0.88f) radScale = 1.18f;
                else if (v < 0.18f || v > 0.82f) radScale = 1.06f;
                else radScale = Mathf.Lerp(1.0f, 0.92f, (v - 0.18f) / 0.64f);

                for (int s = 0; s <= sides; s++)
                {
                    float u = (float)s / sides;
                    float ang = u * Mathf.PI * 2f;
                    bool isFluteZone = v >= 0.18f && v <= 0.82f;
                    float flute = isFluteZone ? Mathf.Abs(Mathf.Sin(ang * 6f)) * 0.055f : 0f;
                    float weather = (Mathf.PerlinNoise(u * 4f + 2f, v * 5f + 1f) - 0.5f) * 0.025f;

                    float r = 0.5f * radScale - flute + weather;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(u * 2f, v * 2f));
                }
            }

            int stride = sides + 1;
            for (int h = 0; h < heightSegs; h++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = h * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            // Cap top and bottom
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int topRowStart = heightSegs * stride;
            for (int s = 0; s < sides; s++)
            {
                tris.Add(topCenter); tris.Add(topRowStart + s + 1); tris.Add(topRowStart + s);
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < sides; s++)
            {
                tris.Add(botCenter); tris.Add(s); tris.Add(s + 1);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            return m;
        }

        private static Mesh BuildChamferedBlockMesh()
        {
            // Unit beveled stone block (-0.5..0.5) so golden sunlight catches realistic edges!
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);

            // Subdivide visually via beveling normals slightly inward and slightly organic vertex rounding
            Vector3[] srcVerts = cube.vertices;
            Vector2[] srcUvs = cube.uv;
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 v = srcVerts[i];
                // Slight hand-hewn carved stone bevel feel via soft corner pull-in
                float n = (Mathf.PerlinNoise(v.x * 3.1f + 4f, v.y * 3.1f + v.z * 2.7f + 2f) - 0.5f) * 0.015f;
                srcVerts[i] = v * (0.985f + n);
            }
            cube.vertices = srcVerts;
            cube.uv = srcUvs;
            return cube;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
