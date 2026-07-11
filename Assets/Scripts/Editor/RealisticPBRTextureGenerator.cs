#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SigiriyaRun.Editor
{
    public static class RealisticPBRTextureGenerator
    {
        private const string TexturesDir = "Assets/Textures";
        private const int TexSize = 1024;
        private const int ParticleSize = 256;

        public struct TextureSet
        {
            public Texture2D brickAlbedo, brickNormal, brickAO;
            public Texture2D graniteAlbedo, graniteNormal, graniteAO;
            public Texture2D mossyStoneAlbedo, mossyStoneNormal, mossyStoneAO;
            public Texture2D sandstoneAlbedo, sandstoneNormal;
            public Texture2D barkAlbedo, barkNormal;
            public Texture2D foliageAlbedo, foliageNormal;
            public Texture2D jungleGroundAlbedo, jungleGroundNormal;
            public Texture2D goldAlbedo, goldNormal;
            public Texture2D clothAlbedo, clothNormal;
            public Texture2D waterNormal;
            public Texture2D moonstoneAlbedo, moonstoneNormal, moonstoneAO;
            public Texture2D softParticle;
        }

        public static TextureSet GenerateAllTextures(bool forceRegenerate = false)
        {
            EnsureFolder(TexturesDir);

            TextureSet set = new TextureSet();

            // 1. Sigiriya weathered terracotta brick (1024px + AO)
            BuildSurfacePair("T_Brick", TexSize, 3.8f, forceRegenerate, true, SampleBrick, out set.brickAlbedo, out set.brickNormal, out set.brickAO);

            // 2. Carved granite flagstone slabs (1024px + AO)
            BuildSurfacePair("T_Granite", TexSize, 3.4f, forceRegenerate, true, SampleGranite, out set.graniteAlbedo, out set.graniteNormal, out set.graniteAO);

            // 3. Mossy weathered temple stone (1024px + AO)
            BuildSurfacePair("T_MossyStone", TexSize, 3.6f, forceRegenerate, true, SampleMossyStone, out set.mossyStoneAlbedo, out set.mossyStoneNormal, out set.mossyStoneAO);

            // 4. Stratified golden Sigiriya sandstone
            BuildSurfacePair("T_Sandstone", TexSize, 3.0f, forceRegenerate, false, SampleSandstone, out set.sandstoneAlbedo, out set.sandstoneNormal, out _);

            // 5. Tropical palm/tree fibrous bark
            BuildSurfacePair("T_Bark", TexSize, 4.0f, forceRegenerate, false, SampleBark, out set.barkAlbedo, out set.barkNormal, out _);

            // 6. Rich tropical canopy leaf cluster
            BuildSurfacePair("T_Foliage", TexSize, 2.6f, forceRegenerate, false, SampleFoliage, out set.foliageAlbedo, out set.foliageNormal, out _);

            // 7. Damp tropical jungle earth & roots
            BuildSurfacePair("T_JungleGround", TexSize, 3.7f, forceRegenerate, false, SampleJungleGround, out set.jungleGroundAlbedo, out set.jungleGroundNormal, out _);

            // 8. Hammered ancient Kahavanu gold relief
            BuildSurfacePair("T_Gold", TexSize, 2.8f, forceRegenerate, false, SampleGold, out set.goldAlbedo, out set.goldNormal, out _);

            // 9. Woven khaki explorer canvas fabric
            BuildSurfacePair("T_Cloth", TexSize, 2.2f, forceRegenerate, false, SampleCloth, out set.clothAlbedo, out set.clothNormal, out _);

            // 10. Sigiriya Royal Water Garden rippling water normal map
            BuildSurfacePair("T_Water", 512, 2.6f, forceRegenerate, false, SampleWater, out _, out set.waterNormal, out _);

            // 11. Carved Sri Lankan Sandakada Pahana (Moonstone) lotus medallion (1024px + AO)
            BuildSurfacePair("T_Moonstone", TexSize, 4.0f, forceRegenerate, true, SampleMoonstone, out set.moonstoneAlbedo, out set.moonstoneNormal, out set.moonstoneAO);

            // 12. Soft radial particle sprite
            set.softParticle = BuildSoftParticle("T_SoftParticle", ParticleSize, forceRegenerate);

            return set;
        }

        private delegate void SurfaceSampler(float u, float v, out Color albedo, out float height);

        private static void BuildSurfacePair(
            string baseName,
            int size,
            float normalStrength,
            bool forceRegenerate,
            bool generateAO,
            SurfaceSampler sampler,
            out Texture2D albedoTex,
            out Texture2D normalTex,
            out Texture2D aoTex)
        {
            string albedoPath = $"{TexturesDir}/{baseName}_Albedo.png";
            string normalPath = $"{TexturesDir}/{baseName}_Normal.png";
            string aoPath = $"{TexturesDir}/{baseName}_AO.png";

            bool needAlbedo = forceRegenerate || !File.Exists(albedoPath);
            bool needNormal = forceRegenerate || !File.Exists(normalPath);
            bool needAO = generateAO && (forceRegenerate || !File.Exists(aoPath));

            if (needAlbedo || needNormal || needAO)
            {
                Color[] albedoPixels = new Color[size * size];
                float[] heights = new float[size * size];

                for (int y = 0; y < size; y++)
                {
                    float v = (float)y / size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (float)x / size;
                        sampler(u, v, out Color col, out float h);
                        int idx = y * size + x;
                        col.a = 1f;
                        albedoPixels[idx] = col;
                        heights[idx] = Mathf.Clamp01(h);
                    }
                }

                if (needAlbedo)
                {
                    SavePng(albedoPath, size, albedoPixels, true);
                }

                if (needNormal)
                {
                    Color[] normalPixels = ComputeSobelNormalMap(heights, size, normalStrength);
                    SavePng(normalPath, size, normalPixels, false);
                }

                if (needAO)
                {
                    Color[] aoPixels = new Color[size * size];
                    for (int i = 0; i < heights.Length; i++)
                    {
                        // Deepen mortar crevices & carved recesses cleanly for URP _OcclusionMap
                        float ao = Mathf.Lerp(0.32f, 1.0f, Mathf.SmoothStep(0.08f, 0.72f, heights[i]));
                        aoPixels[i] = new Color(ao, ao, ao, 1f);
                    }
                    SavePng(aoPath, size, aoPixels, false);
                }

                AssetDatabase.Refresh();
            }

            ConfigureTextureImporter(albedoPath, isNormal: false, clamp: false, isLinearData: false);
            ConfigureTextureImporter(normalPath, isNormal: true, clamp: false, isLinearData: true);
            if (generateAO)
            {
                ConfigureTextureImporter(aoPath, isNormal: false, clamp: false, isLinearData: true);
                aoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            }
            else
            {
                aoTex = null;
            }

            albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        }

        private static Texture2D BuildSoftParticle(string name, int size, bool forceRegenerate)
        {
            string path = $"{TexturesDir}/{name}.png";
            if (forceRegenerate || !File.Exists(path))
            {
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float dy = ((float)y / (size - 1)) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float dx = ((float)x / (size - 1)) * 2f - 1f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float core = Mathf.Clamp01(1f - dist);
                        float alpha = Mathf.Pow(core, 2.2f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                SavePng(path, size, pixels, true);
                AssetDatabase.Refresh();
            }

            ConfigureTextureImporter(path, isNormal: false, clamp: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color[] ComputeSobelNormalMap(float[] h, int size, float strength)
        {
            Color[] normals = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float tl = h[ym * size + xm];
                    float t  = h[ym * size + x];
                    float tr = h[ym * size + xp];
                    float l  = h[y * size + xm];
                    float r  = h[y * size + xp];
                    float bl = h[yp * size + xm];
                    float b  = h[yp * size + x];
                    float br = h[yp * size + xp];

                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);

                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    normals[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            return normals;
        }

        private static void SavePng(string path, int size, Color[] pixels, bool srgb)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, !srgb);
            tex.SetPixels(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextureImporter(string path, bool isNormal, bool clamp, bool isLinearData = false)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;

            bool dirty = false;
            TextureImporterType desiredType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType) { importer.textureType = desiredType; dirty = true; }
            bool wantSrgb = !isNormal && !isLinearData;
            if (importer.sRGBTexture != wantSrgb) { importer.sRGBTexture = wantSrgb; dirty = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            TextureWrapMode desiredWrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (importer.wrapMode != desiredWrap) { importer.wrapMode = desiredWrap; dirty = true; }
            if (clamp && !importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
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

        // Seamless periodic hash & FBM noise
        private static float Hash2D(int x, int y, int period)
        {
            int px = ((x % period) + period) % period;
            int py = ((y % period) + period) % period;
            int n = px * 374761393 + py * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= (n >> 16);
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }

        private static float TileNoise(float u, float v, int freq)
        {
            float x = u * freq;
            float y = v * freq;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            float a = Hash2D(x0, y0, freq);
            float b = Hash2D(x0 + 1, y0, freq);
            float c = Hash2D(x0, y0 + 1, freq);
            float d = Hash2D(x0 + 1, y0 + 1, freq);

            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Fbm(float u, float v, int baseFreq, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int freq = baseFreq;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileNoise(u, v, freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        private static void SampleBrick(float u, float v, out Color albedo, out float height)
        {
            const int rows = 8;
            const int cols = 4;

            float warp = (Fbm(u, v, 8, 2) - 0.5f) * 0.015f;
            float rv = (v + warp) * rows;
            int row = Mathf.FloorToInt(rv);
            float lv = rv - row;

            float offset = (row & 1) == 0 ? 0f : 0.5f;
            float cu = (u + warp) * cols + offset;
            int col = Mathf.FloorToInt(cu);
            float lu = cu - col;

            float edgeX = Mathf.Min(lu, 1f - lu);
            float edgeY = Mathf.Min(lv, 1f - lv);
            float mortarX = Mathf.SmoothStep(0.025f, 0.065f, edgeX);
            float mortarY = Mathf.SmoothStep(0.045f, 0.11f, edgeY);
            float mask = mortarX * mortarY;

            float brickSeed = Hash2D(col, row, 16);
            float grain = Fbm(u, v, 16, 4);
            float weather = Fbm(u + 0.3f, v + 0.7f, 6, 3);

            Color brickA = new Color(0.56f, 0.22f, 0.12f);
            Color brickB = new Color(0.42f, 0.17f, 0.10f);
            Color brickCol = Color.Lerp(brickA, brickB, brickSeed);
            brickCol *= Mathf.Lerp(0.75f, 1.15f, grain);

            // Subtle dark tropical stain & moss hints in crevices
            Color mortarCol = new Color(0.24f, 0.20f, 0.16f);
            if (weather > 0.62f)
            {
                float moss = Mathf.SmoothStep(0.62f, 0.85f, weather) * (1f - mask * 0.7f);
                mortarCol = Color.Lerp(mortarCol, new Color(0.16f, 0.25f, 0.10f), moss);
                brickCol = Color.Lerp(brickCol, new Color(0.20f, 0.24f, 0.13f), moss * 0.5f);
            }

            albedo = Color.Lerp(mortarCol, brickCol, mask);
            height = Mathf.Lerp(0.15f + grain * 0.1f, 0.55f + mask * 0.25f + grain * 0.2f, mask);
        }

        private static void SampleGranite(float u, float v, out Color albedo, out float height)
        {
            const int rows = 4;
            const int cols = 2;

            float rv = v * rows;
            int row = Mathf.FloorToInt(rv);
            float lv = rv - row;

            float offset = (row & 1) == 0 ? 0f : 0.5f;
            float cu = u * cols + offset;
            int col = Mathf.FloorToInt(cu);
            float lu = cu - col;

            float bevel = Mathf.SmoothStep(0.01f, 0.055f, Mathf.Min(lu, 1f - lu)) *
                          Mathf.SmoothStep(0.015f, 0.08f, Mathf.Min(lv, 1f - lv));

            float slabVar = Hash2D(col, row, 12);
            float coarse = Fbm(u, v, 8, 4);
            float speckle = TileNoise(u, v, 48);
            float crackNoise = Mathf.Abs(Fbm(u + 0.17f, v + 0.43f, 6, 3) - 0.5f);
            float crack = Mathf.SmoothStep(0.0f, 0.028f, crackNoise);

            Color stoneBase = Color.Lerp(new Color(0.36f, 0.34f, 0.30f), new Color(0.49f, 0.46f, 0.40f), slabVar);
            stoneBase *= Mathf.Lerp(0.80f, 1.16f, coarse);
            stoneBase += new Color(0.05f, 0.05f, 0.04f) * (speckle - 0.5f);

            Color jointCol = new Color(0.16f, 0.15f, 0.12f);
            float combined = bevel * Mathf.Lerp(0.35f, 1f, crack);
            albedo = Color.Lerp(jointCol, stoneBase, combined);
            height = Mathf.Lerp(0.1f, 0.65f + coarse * 0.25f + speckle * 0.1f, combined);
        }

        private static void SampleMossyStone(float u, float v, out Color albedo, out float height)
        {
            SampleGranite(u, v, out Color stone, out float stoneH);
            float mossNoise = Fbm(u + 0.51f, v + 0.29f, 6, 4);
            float creviceBoost = Mathf.Clamp01(1f - stoneH) * 0.55f;
            float mossMask = Mathf.SmoothStep(0.48f, 0.72f, mossNoise + creviceBoost);

            Color mossDark = new Color(0.12f, 0.22f, 0.08f);
            Color mossLight = new Color(0.24f, 0.38f, 0.13f);
            Color mossCol = Color.Lerp(mossDark, mossLight, Fbm(u, v, 20, 3));

            albedo = Color.Lerp(stone, mossCol, mossMask * 0.88f);
            height = Mathf.Lerp(stoneH, 0.45f + mossNoise * 0.45f, mossMask * 0.65f);
        }

        private static void SampleSandstone(float u, float v, out Color albedo, out float height)
        {
            float strata = Mathf.Sin((v * 14f + Fbm(u, v, 4, 3) * 2.2f) * Mathf.PI) * 0.5f + 0.5f;
            float grain = Fbm(u, v, 14, 4);
            float fine = TileNoise(u, v, 44);

            Color warmA = new Color(0.68f, 0.52f, 0.31f);
            Color warmB = new Color(0.54f, 0.38f, 0.22f);
            albedo = Color.Lerp(warmB, warmA, strata * 0.65f + grain * 0.35f);
            albedo *= Mathf.Lerp(0.84f, 1.14f, fine);
            height = strata * 0.35f + grain * 0.45f + fine * 0.2f;
        }

        private static void SampleBark(float u, float v, out Color albedo, out float height)
        {
            float rings = Mathf.Sin((v * 20f + Fbm(u, v, 6, 3) * 1.4f) * Mathf.PI) * 0.5f + 0.5f;
            float fibers = Fbm(u * 2f, v * 0.5f, 10, 4);
            float fine = TileNoise(u, v, 36);

            Color dark = new Color(0.18f, 0.12f, 0.07f);
            Color mid = new Color(0.32f, 0.22f, 0.13f);
            albedo = Color.Lerp(dark, mid, rings * 0.55f + fibers * 0.45f);
            albedo *= Mathf.Lerp(0.85f, 1.15f, fine);
            height = rings * 0.48f + fibers * 0.38f + fine * 0.14f;
        }

        private static void SampleFoliage(float u, float v, out Color albedo, out float height)
        {
            float clusters = Fbm(u, v, 8, 4);
            float veins = Mathf.Abs(Mathf.Sin((u * 18f + clusters * 2f) * Mathf.PI));
            float fine = TileNoise(u, v, 32);

            Color deep = new Color(0.06f, 0.19f, 0.05f);
            Color sunlit = new Color(0.18f, 0.38f, 0.10f);
            Color tip = new Color(0.28f, 0.44f, 0.12f);

            albedo = Color.Lerp(deep, sunlit, clusters);
            albedo = Color.Lerp(albedo, tip, fine * 0.25f);
            albedo *= Mathf.Lerp(0.80f, 1.12f, veins);
            height = clusters * 0.6f + veins * 0.25f + fine * 0.15f;
        }

        private static void SampleJungleGround(float u, float v, out Color albedo, out float height)
        {
            float baseF = Fbm(u, v, 6, 4);
            float patch = Fbm(u + 0.4f, v + 0.2f, 12, 3);
            float grit = TileNoise(u, v, 48);

            Color soil = new Color(0.19f, 0.14f, 0.09f);
            Color moss = new Color(0.12f, 0.24f, 0.08f);
            Color leafLitter = new Color(0.30f, 0.20f, 0.09f);

            albedo = Color.Lerp(soil, moss, Mathf.SmoothStep(0.38f, 0.68f, baseF));
            albedo = Color.Lerp(albedo, leafLitter, Mathf.SmoothStep(0.60f, 0.85f, patch) * 0.55f);
            albedo *= Mathf.Lerp(0.82f, 1.14f, grit);
            height = baseF * 0.5f + patch * 0.35f + grit * 0.15f;
        }

        private static void SampleGold(float u, float v, out Color albedo, out float height)
        {
            float hammered = Fbm(u, v, 14, 4);
            float dx = u - 0.5f;
            float dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float emboss = Mathf.Sin(r * 38f) * 0.5f + 0.5f;
            float fine = TileNoise(u, v, 36);

            Color deepGold = new Color(0.76f, 0.53f, 0.10f);
            Color brightGold = new Color(1.00f, 0.84f, 0.28f);
            albedo = Color.Lerp(deepGold, brightGold, hammered * 0.55f + emboss * 0.35f + fine * 0.1f);
            height = hammered * 0.5f + emboss * 0.35f + fine * 0.15f;
        }

        private static void SampleCloth(float u, float v, out Color albedo, out float height)
        {
            float weaveX = Mathf.Sin(u * 120f * Mathf.PI) * 0.5f + 0.5f;
            float weaveY = Mathf.Sin(v * 120f * Mathf.PI) * 0.5f + 0.5f;
            float weave = (weaveX + weaveY) * 0.5f;
            float dirt = Fbm(u, v, 8, 3);

            Color khaki = new Color(0.64f, 0.49f, 0.29f);
            Color wear = new Color(0.46f, 0.34f, 0.19f);
            albedo = Color.Lerp(wear, khaki, dirt * 0.7f + weave * 0.3f);
            height = weave * 0.65f + dirt * 0.35f;
        }

        private static void SampleWater(float u, float v, out Color albedo, out float height)
        {
            float w1 = Mathf.Sin((u * 6f + v * 2f + Fbm(u, v, 4, 3) * 1.4f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float w2 = Mathf.Sin((v * 8f - u * 4f + Fbm(u + 0.4f, v + 0.1f, 6, 3) * 1.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float micro = Fbm(u, v, 16, 3);
            height = w1 * 0.42f + w2 * 0.38f + micro * 0.20f;
            albedo = new Color(0.06f, 0.18f, 0.16f);
        }

        private static void SampleMoonstone(float u, float v, out Color albedo, out float height)
        {
            float dx = u - 0.5f;
            float dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx);

            // Concentric carved rings with lotus petals
            float petalOuter = Mathf.Sin(ang * 16f) * 0.5f + 0.5f;
            float petalInner = Mathf.Sin(ang * 12f + 0.3f) * 0.5f + 0.5f;

            float ring1 = Mathf.SmoothStep(0.0f, 0.02f, Mathf.Abs(r - 0.46f));
            float ring2 = Mathf.SmoothStep(0.0f, 0.02f, Mathf.Abs(r - 0.36f));
            float ring3 = Mathf.SmoothStep(0.0f, 0.02f, Mathf.Abs(r - 0.24f));
            float ring4 = Mathf.SmoothStep(0.0f, 0.02f, Mathf.Abs(r - 0.14f));

            float relief = ring1 * ring2 * ring3 * ring4;
            if (r > 0.36f && r < 0.46f) relief *= 0.55f + petalOuter * 0.45f;
            if (r > 0.14f && r < 0.24f) relief *= 0.55f + petalInner * 0.45f;
            if (r > 0.48f) relief = 0.2f;

            float grain = Fbm(u, v, 14, 4);
            Color groove = new Color(0.20f, 0.18f, 0.14f);
            Color carved = Color.Lerp(new Color(0.56f, 0.49f, 0.38f), new Color(0.72f, 0.62f, 0.46f), grain);

            albedo = Color.Lerp(groove, carved, Mathf.Clamp01(relief));
            height = Mathf.Clamp01(relief * 0.8f + grain * 0.2f);
        }
    }
}
#endif
