#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using SigiriyaRun.Core;
using SigiriyaRun.Player;
using SigiriyaRun.CameraSystem;
using SigiriyaRun.World;
using SigiriyaRun.Collectibles;
using SigiriyaRun.UI;
using SigiriyaRun.VFX;
using SigiriyaRun.Audio;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace SigiriyaRun.Editor
{
    public static class SigiriyaPrototypeBuilder
    {
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";
        private const string SettingsDir = "Assets/Settings";
        private const string ScenePath = "Assets/Scenes/SigiriyaPrototype.unity";
        private const string VolumeProfilePath = "Assets/Settings/SigiriyaVolumeProfile.asset";
        private const string SkyboxPath = "Assets/Materials/M_SigiriyaSky.mat";

        private struct Palette
        {
            public Material terracotta;
            public Material granite;
            public Material graniteFloor;
            public Material mossyStone;
            public Material sandstone;
            public Material sandstoneLane;
            public Material jungleEarth;
            public Material jungleFoliage;
            public Material palmBark;
            public Material kahavanuGold;
            public Material darkBronze;
            public Material explorerSuit;
            public Material explorerSkin;
            public Material explorerBoots;
            public Material explorerHair;
            public Material explorerScarf;
            public Material torchFlame;
            public Material vineLeaf;
            public Material horizonRock;
            public Material horizonMistRidge;
            public Material vfxFire;
            public Material vfxGoldSpark;
            public Material vfxDust;
            public Material vfxSunbeam;
            public Material moatWater;
            public Material moonstone;
            public Material yakkaSkin;
            public Material yakkaMaskRed;
            public Material yakkaMaskGold;
            public Material yakkaFang;
            public Material yakkaEyeGlow;
            public Material vfxDarkSmoke;
            public Material vfxMoatMist;
            public Texture2D softParticle;
        }

        private static ProceduralSculptedMeshBuilder.MeshSet _meshes;

        [MenuItem("Sigiriya Run/Rebuild Full Realistic Game (World + Character)")]
        public static void RebuildFullRealisticGame()
        {
            BuildInternal(forceRegenerateTextures: true, autoApplyCharacter: true);
        }

        [MenuItem("Sigiriya Run/Build Complete Prototype Scene")]
        public static void BuildCompletePrototypeScene()
        {
            BuildInternal(forceRegenerateTextures: false, autoApplyCharacter: true);
        }

        [MenuItem("Sigiriya Run/Rebuild Realistic Textures & Scene")]
        public static void RebuildRealisticTexturesAndScene()
        {
            BuildInternal(forceRegenerateTextures: true, autoApplyCharacter: true);
        }

        private static void BuildInternal(bool forceRegenerateTextures, bool autoApplyCharacter)
        {
            EnsureFolder(MaterialsDir);
            EnsureFolder(PrefabsDir);
            EnsureFolder(ScenesDir);
            EnsureFolder(SettingsDir);

            RealisticPBRTextureGenerator.TextureSet textures = RealisticPBRTextureGenerator.GenerateAllTextures(forceRegenerateTextures);
            _meshes = ProceduralSculptedMeshBuilder.GenerateAllMeshes(forceRegenerateTextures);
            Palette palette = CreateOrUpdatePalette(textures);
            Material skyboxMat = CreateOrUpdateSkybox();
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

            GameObject coinBurstPrefab = BuildCoinBurstVfxPrefab(palette);
            GameObject lowBarrierPrefab = BuildLowBarrierPrefab(palette);
            GameObject highArchPrefab = BuildHighArchPrefab(palette);
            GameObject tallPillarPrefab = BuildTallPillarPrefab(palette);
            GameObject coinPrefab = BuildCoinPrefab(palette, coinBurstPrefab);
            GameObject trackSegmentPrefab = BuildTrackSegmentPrefab(palette);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Build fresh scene
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Light sunLight = SetupLightingAndAtmosphere(skyboxMat, volumeProfile);

            // GameManager
            GameObject gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();

            // Camera with URP Post-Processing & SMAA High
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 380f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            RunnerCamera runnerCam = camGo.AddComponent<RunnerCamera>();

            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camData.renderShadows = true;

            // Articulated Explorer Player
            GameObject playerGo = BuildPlayer(palette, runnerCam);
            PlayerController playerCtrl = playerGo.GetComponent<PlayerController>();

            // Wire camera target
            SerializedObject camSo = new SerializedObject(runnerCam);
            camSo.FindProperty("target").objectReferenceValue = playerGo.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // Sri Lankan Bera Chase Music & Procedural SFX AudioManager
            GameObject audioGo = new GameObject("AudioManager (Bera Chase)");
            AudioManager audioMgr = audioGo.AddComponent<AudioManager>();
            SerializedObject audioSo = new SerializedObject(audioMgr);
            audioSo.FindProperty("playerController").objectReferenceValue = playerCtrl;
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            // Pursuing Sri Lankan Raksha Yakku Chasers (Temple Run style!)
            BuildYakkaChasers(palette, playerGo.transform, playerCtrl);

            // Distant Sigiriya Lion Rock & Jungle Atmosphere Backdrop
            BuildHorizonBackdrop(palette, playerGo.transform);

            // TrackManager
            GameObject trackMgrGo = new GameObject("TrackManager");
            TrackManager trackManager = trackMgrGo.AddComponent<TrackManager>();
            SerializedObject tmSo = new SerializedObject(trackManager);
            tmSo.FindProperty("player").objectReferenceValue = playerGo.transform;
            tmSo.FindProperty("segmentPrefab").objectReferenceValue = trackSegmentPrefab.GetComponent<TrackSegment>();
            tmSo.FindProperty("lowBarrierPrefab").objectReferenceValue = lowBarrierPrefab;
            tmSo.FindProperty("highArchPrefab").objectReferenceValue = highArchPrefab;
            tmSo.FindProperty("tallPillarPrefab").objectReferenceValue = tallPillarPrefab;
            tmSo.FindProperty("coinPrefab").objectReferenceValue = coinPrefab;
            tmSo.ApplyModifiedPropertiesWithoutUndo();

            // UI + EventSystem
            BuildUI(playerGo.GetComponent<InputHandler>());

            if (sunLight != null)
            {
                RenderSettings.sun = sunLight;
            }

            bool characterApplied = false;
            if (autoApplyCharacter)
            {
                characterApplied = RealisticAssetSwapperWindow.TryAutoApplyCharacterInScene();
            }

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();

            string charStatus = characterApplied
                ? "• Erika Archer / Character Applied + URP Textures Fixed + Running Animation Active!"
                : "• Built-in Articulated Explorer Runner Ready (drop FBX into Assets/Characters/)";

            EditorUtility.DisplayDialog(
                "Sigiriya Run — Full Realistic Game Ready!",
                "Film-grade Sigiriya Run scene rebuilt successfully!\n\n" +
                "• 1024px PBR Albedo + Normal + Ambient Occlusion Maps\n" +
                "• Sculpted Sigiriya Rock, Fluted Pillars, Arched Palms & Chamfered Stones\n" +
                "• Golden-Hour Skybox, Sunbeams, ACES Film Grading & Reflections\n" +
                "• Bera Chase Music, 3 Pursuing Raksha Yakku & Difficulty/Volume UI\n" +
                charStatus + "\n\n" +
                "Press Play to run!",
                "Let's Run!"
            );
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

        private static Palette CreateOrUpdatePalette(RealisticPBRTextureGenerator.TextureSet tex)
        {
            return new Palette
            {
                terracotta = CreateOrUpdateLitMaterial("M_TerracottaBrick", Color.white, tex.brickAlbedo, tex.brickNormal, 1.35f, new Vector2(2f, 2f), 0.04f, 0.24f, aoTex: tex.brickAO),
                granite = CreateOrUpdateLitMaterial("M_WeatheredGranite", new Color(0.95f, 0.94f, 0.91f), tex.graniteAlbedo, tex.graniteNormal, 1.3f, new Vector2(2f, 2f), 0.06f, 0.28f, aoTex: tex.graniteAO),
                graniteFloor = CreateOrUpdateLitMaterial("M_GraniteFloor", new Color(0.92f, 0.89f, 0.83f), tex.graniteAlbedo, tex.graniteNormal, 1.4f, new Vector2(3f, 8f), 0.05f, 0.26f, aoTex: tex.graniteAO),
                mossyStone = CreateOrUpdateLitMaterial("M_MossyStone", Color.white, tex.mossyStoneAlbedo, tex.mossyStoneNormal, 1.4f, new Vector2(2f, 2f), 0.02f, 0.22f, aoTex: tex.mossyStoneAO),
                sandstone = CreateOrUpdateLitMaterial("M_CarvedSandstone", Color.white, tex.sandstoneAlbedo, tex.sandstoneNormal, 1.15f, new Vector2(2f, 1.5f), 0.05f, 0.30f),
                sandstoneLane = CreateOrUpdateLitMaterial("M_SandstoneLane", new Color(0.96f, 0.92f, 0.84f), tex.sandstoneAlbedo, tex.sandstoneNormal, 1.1f, new Vector2(1.5f, 7f), 0.04f, 0.28f),
                jungleEarth = CreateOrUpdateLitMaterial("M_JungleEarth", Color.white, tex.jungleGroundAlbedo, tex.jungleGroundNormal, 1.4f, new Vector2(6f, 8f), 0.0f, 0.14f),
                jungleFoliage = CreateOrUpdateLitMaterial("M_JungleFoliage", Color.white, tex.foliageAlbedo, tex.foliageNormal, 1.0f, new Vector2(2f, 2f), 0.0f, 0.20f),
                palmBark = CreateOrUpdateLitMaterial("M_DarkWood", Color.white, tex.barkAlbedo, tex.barkNormal, 1.4f, new Vector2(1f, 3f), 0.0f, 0.18f),
                kahavanuGold = CreateOrUpdateLitMaterial("M_KahavanuGold", new Color(1.0f, 0.88f, 0.45f), tex.goldAlbedo, tex.goldNormal, 1.2f, Vector2.one, 0.94f, 0.82f, true, new Color(0.42f, 0.26f, 0.02f)),
                darkBronze = CreateOrUpdateLitMaterial("M_DarkBronze", new Color(0.32f, 0.24f, 0.14f), tex.goldAlbedo, tex.goldNormal, 0.9f, Vector2.one, 0.82f, 0.54f),
                explorerSuit = CreateOrUpdateLitMaterial("M_ExplorerSuit", new Color(0.96f, 0.92f, 0.84f), tex.clothAlbedo, tex.clothNormal, 0.9f, new Vector2(2f, 2f), 0.0f, 0.18f),
                explorerSkin = CreateOrUpdateLitMaterial("M_ExplorerSkin", new Color(0.56f, 0.36f, 0.23f), null, null, 0f, Vector2.one, 0.0f, 0.28f),
                explorerBoots = CreateOrUpdateLitMaterial("M_ExplorerBoots", new Color(0.22f, 0.14f, 0.09f), tex.barkAlbedo, tex.barkNormal, 0.45f, Vector2.one, 0.06f, 0.36f),
                explorerHair = CreateOrUpdateLitMaterial("M_ExplorerHair", new Color(0.09f, 0.07f, 0.06f), null, null, 0f, Vector2.one, 0.05f, 0.34f),
                explorerScarf = CreateOrUpdateLitMaterial("M_ExplorerScarf", new Color(0.76f, 0.14f, 0.12f), tex.clothAlbedo, tex.clothNormal, 0.7f, new Vector2(2f, 2f), 0.0f, 0.22f),
                torchFlame = CreateOrUpdateLitMaterial("M_TorchFlame", new Color(1.0f, 0.65f, 0.18f), null, null, 0f, Vector2.one, 0.0f, 0.85f, true, new Color(4.5f, 1.85f, 0.25f)),
                vineLeaf = CreateOrUpdateLitMaterial("M_VineLeaf", new Color(0.68f, 0.85f, 0.55f), tex.foliageAlbedo, tex.foliageNormal, 0.9f, new Vector2(1f, 3f), 0.0f, 0.22f),
                horizonRock = CreateOrUpdateLitMaterial("M_HorizonRock", new Color(0.52f, 0.36f, 0.26f), tex.sandstoneAlbedo, tex.sandstoneNormal, 1.3f, new Vector2(5f, 4f), 0.02f, 0.14f),
                horizonMistRidge = CreateOrUpdateLitMaterial("M_HorizonMistRidge", new Color(0.32f, 0.34f, 0.26f), tex.jungleGroundAlbedo, null, 0f, new Vector2(6f, 3f), 0.0f, 0.08f),
                vfxFire = CreateOrUpdateParticleMaterial("M_VFX_Fire", tex.softParticle, new Color(1.0f, 0.58f, 0.14f, 0.95f), additive: true),
                vfxGoldSpark = CreateOrUpdateParticleMaterial("M_VFX_GoldSpark", tex.softParticle, new Color(1.0f, 0.84f, 0.24f, 1.0f), additive: true),
                vfxDust = CreateOrUpdateParticleMaterial("M_VFX_Dust", tex.softParticle, new Color(0.86f, 0.72f, 0.50f, 0.42f), additive: false),
                vfxSunbeam = CreateOrUpdateParticleMaterial("M_VFX_Sunbeam", tex.softParticle, new Color(1.0f, 0.82f, 0.48f, 0.085f), additive: true),
                moatWater = CreateOrUpdateLitMaterial("M_MoatWater", new Color(0.08f, 0.22f, 0.19f), null, tex.waterNormal, 1.05f, new Vector2(3f, 8f), 0.18f, 0.94f),
                moonstone = CreateOrUpdateLitMaterial("M_Moonstone", Color.white, tex.moonstoneAlbedo, tex.moonstoneNormal, 1.45f, Vector2.one, 0.04f, 0.30f, aoTex: tex.moonstoneAO),
                yakkaSkin = CreateOrUpdateLitMaterial("M_YakkaSkin", new Color(0.11f, 0.09f, 0.09f), tex.barkAlbedo, tex.barkNormal, 0.9f, new Vector2(2f, 2f), 0.12f, 0.38f),
                yakkaMaskRed = CreateOrUpdateLitMaterial("M_YakkaMaskRed", new Color(0.72f, 0.10f, 0.08f), tex.brickAlbedo, tex.brickNormal, 0.45f, Vector2.one, 0.22f, 0.52f),
                yakkaMaskGold = CreateOrUpdateLitMaterial("M_YakkaMaskGold", new Color(0.96f, 0.74f, 0.18f), tex.goldAlbedo, tex.goldNormal, 0.8f, Vector2.one, 0.92f, 0.76f),
                yakkaFang = CreateOrUpdateLitMaterial("M_YakkaFang", new Color(0.95f, 0.92f, 0.82f), null, null, 0f, Vector2.one, 0.05f, 0.55f),
                yakkaEyeGlow = CreateOrUpdateLitMaterial("M_YakkaEyeGlow", new Color(1.0f, 0.26f, 0.05f), null, null, 0f, Vector2.one, 0f, 0.9f, true, new Color(6.0f, 1.0f, 0.12f)),
                vfxDarkSmoke = CreateOrUpdateParticleMaterial("M_VFX_DarkSmoke", tex.softParticle, new Color(0.08f, 0.04f, 0.04f, 0.55f), additive: false),
                vfxMoatMist = CreateOrUpdateParticleMaterial("M_VFX_MoatMist", tex.softParticle, new Color(0.92f, 0.80f, 0.58f, 0.16f), additive: false),
                softParticle = tex.softParticle
            };
        }

        private static Material CreateOrUpdateLitMaterial(
            string matName,
            Color tint,
            Texture2D albedoTex,
            Texture2D normalTex,
            float normalScale,
            Vector2 tiling,
            float metallic,
            float smoothness,
            bool emissive = false,
            Color emissionColor = default,
            Texture2D aoTex = null)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedoTex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", albedoTex);
                mat.SetTextureScale("_MainTex", tiling);
            }

            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", normalScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            if (aoTex != null && mat.HasProperty("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap", aoTex);
                mat.SetTextureScale("_OcclusionMap", tiling);
                mat.SetFloat("_OcclusionStrength", 0.85f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            else if (mat.HasProperty("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap", null);
                mat.DisableKeyword("_OCCLUSIONMAP");
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateParticleMaterial(string matName, Texture2D sprite, Color tint, bool additive)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", sprite);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", sprite);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            // Configure transparent / additive blending for URP Particles Unlit
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f); // 0 = Alpha, 2 = Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = 3000;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSkybox()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
                return null;

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, SkyboxPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }

            skyMat.SetFloat("_SunDisk", 2f); // High Quality sun disk
            skyMat.SetFloat("_SunSize", 0.042f);
            skyMat.SetFloat("_SunSizeConvergence", 5.5f);
            skyMat.SetFloat("_AtmosphereThickness", 1.45f);
            skyMat.SetColor("_SkyTint", new Color(0.68f, 0.56f, 0.44f));
            skyMat.SetColor("_GroundColor", new Color(0.32f, 0.25f, 0.16f));
            skyMat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(skyMat);
            return skyMat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
            {
                AssetDatabase.DeleteAsset(VolumeProfilePath);
            }

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            // ACES Filmic Tonemapping
            Tonemapping tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);
            tonemap.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(tonemap, profile);

            // Warm cinematic Bloom for torches, sunbeams & golden Kahavanu coins
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.58f);
            bloom.scatter.Override(0.74f);
            bloom.tint.Override(new Color(1.0f, 0.90f, 0.72f));
            bloom.highQualityFiltering.Override(true);
            bloom.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            // Film exposure, contrast & saturation
            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.12f);
            colorAdj.contrast.Override(18f);
            colorAdj.saturation.Override(10f);
            colorAdj.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            // Hollywood teal-emerald shadows / warm golden highlights
            LiftGammaGain lgg = profile.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(0.95f, 1.00f, 1.04f, -0.02f));
            lgg.gamma.Override(new Vector4(1.00f, 1.00f, 0.99f, 0.00f));
            lgg.gain.Override(new Vector4(1.06f, 1.01f, 0.92f, 0.02f));
            lgg.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(lgg, profile);

            // Warm tropical sunset White Balance
            WhiteBalance wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(9f);
            wb.tint.Override(2f);
            wb.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(wb, profile);

            // Cinematic Bokeh Depth of Field (keeps runner & near track razor sharp)
            DepthOfField dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(12.5f);
            dof.focalLength.Override(42f);
            dof.aperture.Override(5.6f);
            dof.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(dof, profile);

            // Subtle cinema Motion Blur
            MotionBlur motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.mode.Override(MotionBlurMode.CameraOnly);
            motionBlur.quality.Override(MotionBlurQuality.High);
            motionBlur.intensity.Override(0.25f);
            motionBlur.clamp.Override(0.04f);
            motionBlur.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(motionBlur, profile);

            // Fine 35mm Film Grain
            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.8f);
            grain.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(grain, profile);

            // Subtle cinema lens Chromatic Aberration
            ChromaticAberration ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.06f);
            ca.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(ca, profile);

            // Subtle cinema Vignette
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.30f);
            vignette.smoothness.Override(0.48f);
            vignette.color.Override(new Color(0.06f, 0.04f, 0.02f));
            vignette.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Light SetupLightingAndAtmosphere(Material skyboxMat, VolumeProfile volumeProfile)
        {
            GameObject sunGo = new GameObject("Directional Light (Sigiriya Golden Hour)");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.85f, 0.62f);
            sun.intensity = 1.85f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            sunGo.transform.rotation = Quaternion.Euler(26f, -24f, 0f);

            if (skyboxMat != null)
            {
                RenderSettings.skybox = skyboxMat;
            }
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.72f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.42f, 0.31f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.11f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.82f, 0.62f, 0.38f);
            RenderSettings.fogDensity = 0.0072f;

            // Extend active URP shadow distance so shadows stretch far down the ancient causeway
            UniversalRenderPipelineAsset urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null && urpAsset.shadowDistance < 105f)
            {
                urpAsset.shadowDistance = 105f;
                EditorUtility.SetDirty(urpAsset);
            }

            // Global Post-Processing Volume
            GameObject volGo = new GameObject("Global Volume (URP Film Post-Processing)");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = volumeProfile;

            // Ambient Reflection Probe so gold coins, bronze braziers & stone reflect the skybox
            GameObject probeGo = new GameObject("ReflectionProbe (Golden Hour)");
            probeGo.transform.position = new Vector3(0f, 3.5f, 18f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(80f, 40f, 80f);
            probe.intensity = 1.0f;

            return sun;
        }

        private static GameObject BuildCoinBurstVfxPrefab(Palette p)
        {
            GameObject root = new GameObject("PF_VFX_CoinBurst");
            root.AddComponent<AutoDestroyVFX>();

            ParticleSystem ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = new Color(1.0f, 0.85f, 0.26f, 1.0f);
            main.gravityModifier = -0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = p.vfxGoldSpark;
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            string path = $"{PrefabsDir}/PF_VFX_CoinBurst.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildLowBarrierPrefab(Palette p)
        {
            GameObject root = new GameObject("PF_Obstacle_LowBarrier");
            Obstacle obstacle = root.AddComponent<Obstacle>();
            SetEnumProperty(obstacle, "obstacleType", (int)ObstacleType.LowBarrier);

            // Stepped weathered Sigiriya brick barrier (height = 1.0m)
            CreateBox("PlinthBase", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.75f, 0.24f, 0.92f), p.mossyStone, false);
            CreateBox("BrickWallCore", root.transform, new Vector3(0f, 0.50f, 0f), new Vector3(2.45f, 0.64f, 0.68f), p.terracotta, false);
            CreateBox("CarvedTopCap", root.transform, new Vector3(0f, 0.91f, 0f), new Vector3(2.68f, 0.16f, 0.84f), p.sandstone, false);
            CreateBox("CapTrim", root.transform, new Vector3(0f, 1.01f, 0f), new Vector3(2.35f, 0.08f, 0.64f), p.granite, false);

            // Corner guardstone shoulders
            CreateBox("LeftFoot", root.transform, new Vector3(-1.22f, 0.48f, 0f), new Vector3(0.42f, 0.96f, 0.96f), p.granite, false);
            CreateBox("RightFoot", root.transform, new Vector3(1.22f, 0.48f, 0f), new Vector3(0.42f, 0.96f, 0.96f), p.granite, false);
            CreateBox("LeftCap", root.transform, new Vector3(-1.22f, 1.01f, 0f), new Vector3(0.50f, 0.12f, 1.04f), p.sandstone, false);
            CreateBox("RightCap", root.transform, new Vector3(1.22f, 1.01f, 0f), new Vector3(0.50f, 0.12f, 1.04f), p.sandstone, false);

            // Scattered moss & rubble detail
            CreateBox("RubbleA", root.transform, new Vector3(-0.75f, 0.10f, -0.45f), new Vector3(0.28f, 0.20f, 0.24f), p.mossyStone, false);
            CreateBox("RubbleB", root.transform, new Vector3(0.68f, 0.08f, 0.46f), new Vector3(0.32f, 0.16f, 0.26f), p.terracotta, false);

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(2.4f, 1.0f, 0.7f);

            string path = $"{PrefabsDir}/PF_Obstacle_LowBarrier.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHighArchPrefab(Palette p)
        {
            GameObject root = new GameObject("PF_Obstacle_HighArch");
            Obstacle obstacle = root.AddComponent<Obstacle>();
            SetEnumProperty(obstacle, "obstacleType", (int)ObstacleType.HighArch);

            // Ornate Polonnaruwa fluted side columns (outside center slide path)
            BuildArchColumn(root.transform, -1.36f, p);
            BuildArchColumn(root.transform, 1.36f, p);

            // Upper carved lintel beam (y = 1.25..2.65) — sliding height 0.9m passes cleanly underneath
            GameObject upperBeam = CreateBox("OverheadLintel", root.transform, new Vector3(0f, 1.95f, 0f), new Vector3(2.90f, 1.40f, 0.68f), p.terracotta, false);
            CreateBox("BottomMolding", root.transform, new Vector3(0f, 1.28f, 0f), new Vector3(2.95f, 0.16f, 0.80f), p.sandstone, false);
            CreateBox("MidCarvedBand", root.transform, new Vector3(0f, 1.95f, 0f), new Vector3(3.00f, 0.22f, 0.78f), p.sandstone, false);
            CreateBox("CorniceTier1", root.transform, new Vector3(0f, 2.74f, 0f), new Vector3(3.26f, 0.22f, 0.90f), p.granite, false);
            CreateBox("CorniceTier2", root.transform, new Vector3(0f, 2.98f, 0f), new Vector3(3.02f, 0.24f, 0.78f), p.mossyStone, false);
            CreateBox("CenterCrest", root.transform, new Vector3(0f, 3.24f, 0f), new Vector3(1.15f, 0.34f, 0.56f), p.sandstone, false);

            // Hanging tropical vines for ancient jungle realism (cosmetic only)
            CreateBox("Vine1", root.transform, new Vector3(-0.92f, 1.08f, -0.36f), new Vector3(0.08f, 0.42f, 0.06f), p.vineLeaf, false);
            CreateBox("Vine2", root.transform, new Vector3(0.76f, 1.12f, -0.36f), new Vector3(0.07f, 0.34f, 0.06f), p.vineLeaf, false);
            CreateBox("Vine3", root.transform, new Vector3(0.15f, 2.38f, -0.38f), new Vector3(0.09f, 0.95f, 0.06f), p.vineLeaf, false);

            // Trigger collider ONLY on the upper beam
            BoxCollider trigger = upperBeam.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.zero;
            trigger.size = Vector3.one;

            string path = $"{PrefabsDir}/PF_Obstacle_HighArch.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildArchColumn(Transform parent, float x, Palette p)
        {
            CreateBox("ColPlinth", parent, new Vector3(x, 0.16f, 0f), new Vector3(0.68f, 0.32f, 0.84f), p.mossyStone, false);
            CreateBox("ColSubBase", parent, new Vector3(x, 0.40f, 0f), new Vector3(0.56f, 0.18f, 0.72f), p.sandstone, false);
            CreateSculptedMesh("ColShaft", parent, _meshes.flutedPillar, new Vector3(x, 1.56f, 0f), new Vector3(0.46f, 2.20f, 0.56f), p.granite);
            CreateBox("ColRing", parent, new Vector3(x, 1.98f, 0f), new Vector3(0.52f, 0.16f, 0.64f), p.terracotta, false);
            CreateBox("ColCapital", parent, new Vector3(x, 2.66f, 0f), new Vector3(0.62f, 0.22f, 0.76f), p.sandstone, false);
        }

        private static GameObject BuildTallPillarPrefab(Palette p)
        {
            GameObject root = new GameObject("PF_Obstacle_TallPillar");
            Obstacle obstacle = root.AddComponent<Obstacle>();
            SetEnumProperty(obstacle, "obstacleType", (int)ObstacleType.TallPillar);

            // Sculpted fluted ancient monolith to dodge left/right
            CreateBox("PlinthBottom", root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(2.35f, 0.32f, 1.65f), p.mossyStone, false);
            CreateBox("PlinthTop", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(2.05f, 0.22f, 1.42f), p.sandstone, false);
            CreateSculptedMesh("ShaftMain", root.transform, _meshes.flutedPillar, new Vector3(0f, 1.72f, 0f), new Vector3(1.68f, 2.45f, 1.24f), p.granite);
            CreateBox("RingLower", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.86f, 0.18f, 1.30f), p.sandstone, false);
            CreateBox("RingUpper", root.transform, new Vector3(0f, 2.38f, 0f), new Vector3(1.86f, 0.20f, 1.30f), p.terracotta, false);
            CreateBox("CrownBase", root.transform, new Vector3(0f, 3.04f, 0f), new Vector3(2.12f, 0.28f, 1.48f), p.sandstone, false);
            CreateBox("CrownBroken", root.transform, new Vector3(-0.18f, 3.36f, 0f), new Vector3(1.45f, 0.38f, 1.05f), p.mossyStone, false);
            CreateBox("MossPatch", root.transform, new Vector3(0.72f, 2.95f, -0.52f), new Vector3(0.32f, 0.72f, 0.16f), p.vineLeaf, false);

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.75f, 0f);
            trigger.size = new Vector3(1.9f, 3.5f, 1.2f);

            string path = $"{PrefabsDir}/PF_Obstacle_TallPillar.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCoinPrefab(Palette p, GameObject coinBurstPrefab)
        {
            GameObject root = new GameObject("PF_Coin_Kahavanu");
            Coin coin = root.AddComponent<Coin>();

            SerializedObject coinSo = new SerializedObject(coin);
            coinSo.FindProperty("collectVfxPrefab").objectReferenceValue = coinBurstPrefab;
            coinSo.ApplyModifiedPropertiesWithoutUndo();

            // Outer hammered gold coin disc
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "CoinDisc";
            disc.transform.SetParent(root.transform, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(0.78f, 0.08f, 0.78f);
            disc.GetComponent<Renderer>().sharedMaterial = p.kahavanuGold;
            Object.DestroyImmediate(disc.GetComponent<Collider>());

            // Beveled inner ring relief
            GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "CoinEmbossedRim";
            inner.transform.SetParent(root.transform, false);
            inner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            inner.transform.localScale = new Vector3(0.56f, 0.10f, 0.56f);
            inner.GetComponent<Renderer>().sharedMaterial = p.darkBronze;
            Object.DestroyImmediate(inner.GetComponent<Collider>());

            // Center royal lotus emblem
            GameObject emblem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            emblem.name = "CoinEmblem";
            emblem.transform.SetParent(root.transform, false);
            emblem.transform.localScale = new Vector3(0.28f, 0.28f, 0.24f);
            emblem.GetComponent<Renderer>().sharedMaterial = p.kahavanuGold;
            Object.DestroyImmediate(emblem.GetComponent<Collider>());

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.68f;

            string path = $"{PrefabsDir}/PF_Coin_Kahavanu.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildTrackSegmentPrefab(Palette p)
        {
            const float length = 30f;
            const float centerZ = length * 0.5f;

            GameObject root = new GameObject("PF_TrackSegment");
            TrackSegment segment = root.AddComponent<TrackSegment>();

            // Solid granite causeway foundation (keeps CharacterController grounded)
            CreateBox("CausewayFloor", root.transform, new Vector3(0f, -0.5f, centerZ), new Vector3(10.6f, 1.0f, length), p.graniteFloor, true);

            // Carved lane slab strips with recessed granite dividers
            CreateBox("LaneLeft", root.transform, new Vector3(-3f, 0.015f, centerZ), new Vector3(2.68f, 0.03f, length - 0.08f), p.sandstoneLane, false);
            CreateBox("LaneCenter", root.transform, new Vector3(0f, 0.015f, centerZ), new Vector3(2.68f, 0.03f, length - 0.08f), p.mossyStone, false);
            CreateBox("LaneRight", root.transform, new Vector3(3f, 0.015f, centerZ), new Vector3(2.68f, 0.03f, length - 0.08f), p.sandstoneLane, false);
            CreateBox("DividerLeft", root.transform, new Vector3(-1.5f, 0.02f, centerZ), new Vector3(0.28f, 0.04f, length), p.granite, false);
            CreateBox("DividerRight", root.transform, new Vector3(1.5f, 0.02f, centerZ), new Vector3(0.28f, 0.04f, length), p.granite, false);

            // Stepped Sigiriya terracotta brick parapet walls
            BuildParapetWall(root.transform, -5.2f, length, centerZ, p);
            BuildParapetWall(root.transform, 5.2f, length, centerZ, p);

            // Ornate Muragala torch braziers with flickering real point lights & fire VFX
            float[] pillarZs = { 6f, 20f };
            foreach (float z in pillarZs)
            {
                BuildTorchPillar(root.transform, new Vector3(-5.2f, 0f, z), p);
                BuildTorchPillar(root.transform, new Vector3(5.2f, 0f, z), p);
            }

            // Carved Sri Lankan Sandakada Pahana (Moonstone) inlays on the center lane
            BuildMoonstoneInlay(root.transform, new Vector3(0f, 0.032f, 5f), p);
            BuildMoonstoneInlay(root.transform, new Vector3(0f, 0.032f, 20f), p);

            // Reflective Sigiriya Royal Water Garden Moats along both sides
            BuildWaterGardenMoat(root.transform, -7.8f, length, centerZ, p);
            BuildWaterGardenMoat(root.transform, 7.8f, length, centerZ, p);

            // Tropical jungle terrain banks flanking the water gardens
            CreateBox("JungleBankLeft", root.transform, new Vector3(-23.5f, -1.65f, centerZ), new Vector3(26f, 1.0f, length), p.jungleEarth, false);
            CreateBox("JungleBankRight", root.transform, new Vector3(23.5f, -1.65f, centerZ), new Vector3(26f, 1.0f, length), p.jungleEarth, false);

            // Sleek multi-frond tropical palm trees lining both embankments
            float[] palmZs = { 3.5f, 11.5f, 19.5f, 26.5f };
            for (int i = 0; i < palmZs.Length; i++)
            {
                float xLeft = -12.0f - (i % 2) * 3.8f;
                float xRight = 12.0f + ((i + 1) % 2) * 3.8f;
                BuildTropicalPalm(root.transform, new Vector3(xLeft, -1.15f, palmZs[i]), 1.05f + (i % 2) * 0.2f, i * 37f, p);
                BuildTropicalPalm(root.transform, new Vector3(xRight, -1.15f, palmZs[i]), 1.0f + ((i + 1) % 2) * 0.24f, i * 53f + 18f, p);
            }

            // Overhead arching jungle banyan canopy branches casting dappled golden shadows on the road
            BuildOverheadJungleCanopy(root.transform, 14f, p);

            // Tropical fern clusters & mossy granite boulders along embankments
            BuildMossyBoulder(root.transform, new Vector3(-10.8f, -0.78f, 8.5f), new Vector3(2.5f, 1.5f, 2.2f), p);
            BuildMossyBoulder(root.transform, new Vector3(11.1f, -0.82f, 23.0f), new Vector3(2.8f, 1.4f, 2.1f), p);
            BuildBushCluster(root.transform, new Vector3(-10.6f, -0.88f, 15.5f), p);
            BuildBushCluster(root.transform, new Vector3(10.7f, -0.88f, 6.2f), p);
            BuildFernCluster(root.transform, new Vector3(-5.9f, -0.15f, 12f), p);
            BuildFernCluster(root.transform, new Vector3(5.9f, -0.15f, 26f), p);

            // Weathered Polonnaruwa colonnade ruins & distant brick shrine dagoba silhouette
            BuildSideRuinColumn(root.transform, new Vector3(-11.4f, -1.1f, 15.0f), 6.6f, p);
            BuildSideRuinColumn(root.transform, new Vector3(11.4f, -1.1f, 10.0f), 5.4f, p);
            BuildJungleBrickShrine(root.transform, new Vector3(18.5f, -1.15f, 21f), p);

            // Drifting low-lying mist above the water gardens
            BuildMoatMist(root.transform, new Vector3(-7.8f, -0.7f, 15f), p);
            BuildMoatMist(root.transform, new Vector3(7.8f, -0.7f, 15f), p);

            // Dynamic content root for procedural obstacles & coins
            GameObject dynamicRoot = new GameObject("DynamicContent");
            dynamicRoot.transform.SetParent(root.transform, false);

            SerializedObject segSo = new SerializedObject(segment);
            segSo.FindProperty("segmentLength").floatValue = length;
            segSo.FindProperty("laneWidth").floatValue = 3.0f;
            segSo.FindProperty("dynamicContentRoot").objectReferenceValue = dynamicRoot.transform;
            segSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabsDir}/PF_TrackSegment.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildParapetWall(Transform parent, float x, float length, float centerZ, Palette p)
        {
            CreateBox("ParapetBase", parent, new Vector3(x, 0.22f, centerZ), new Vector3(0.95f, 0.44f, length), p.mossyStone, false);
            CreateBox("ParapetBrick", parent, new Vector3(x, 0.68f, centerZ), new Vector3(0.74f, 0.56f, length), p.terracotta, false);
            CreateBox("ParapetCap", parent, new Vector3(x, 1.02f, centerZ), new Vector3(0.98f, 0.14f, length), p.sandstone, false);
        }

        private static void BuildTorchPillar(Transform parent, Vector3 pos, Palette p)
        {
            GameObject group = new GameObject("MuragalaTorch");
            group.transform.SetParent(parent, false);
            group.transform.localPosition = pos;

            CreateBox("Base", group.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.82f, 0.22f, 0.82f), p.mossyStone, false);
            CreateBox("Shaft", group.transform, new Vector3(0f, 1.92f, 0f), new Vector3(0.56f, 1.32f, 0.56f), p.granite, false);
            CreateBox("Neck", group.transform, new Vector3(0f, 2.66f, 0f), new Vector3(0.76f, 0.18f, 0.76f), p.sandstone, false);
            CreateBox("BronzeBowl", group.transform, new Vector3(0f, 2.86f, 0f), new Vector3(0.60f, 0.24f, 0.60f), p.darkBronze, false);

            // Glowing emissive core flame mesh
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "FlameCore";
            flame.transform.SetParent(group.transform, false);
            flame.transform.localPosition = new Vector3(0f, 3.16f, 0f);
            flame.transform.localScale = new Vector3(0.24f, 0.42f, 0.24f);
            flame.GetComponent<Renderer>().sharedMaterial = p.torchFlame;
            Object.DestroyImmediate(flame.GetComponent<Collider>());

            // Flickering warm Point Light
            GameObject lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(group.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.45f, 0f);
            Light pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.58f, 0.18f);
            pt.intensity = 4.2f;
            pt.range = 10.5f;
            pt.shadows = LightShadows.None;

            TorchFlicker flicker = lightGo.AddComponent<TorchFlicker>();
            SerializedObject flSo = new SerializedObject(flicker);
            flSo.FindProperty("targetLight").objectReferenceValue = pt;
            flSo.FindProperty("flameVisual").objectReferenceValue = flame.transform;
            flSo.FindProperty("baseIntensity").floatValue = 4.2f;
            flSo.FindProperty("intensityVariation").floatValue = 1.6f;
            flSo.ApplyModifiedPropertiesWithoutUndo();

            // Rising fire & ember ParticleSystem
            GameObject fireGo = new GameObject("FireParticles");
            fireGo.transform.SetParent(group.transform, false);
            fireGo.transform.localPosition = new Vector3(0f, 3.05f, 0f);
            fireGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem ps = fireGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 2f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.78f, 0.25f, 0.95f),
                new Color(1.0f, 0.36f, 0.06f, 0.85f)
            );
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.14f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = p.vfxFire;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static void BuildTropicalPalm(Transform parent, Vector3 pos, float scale, float yaw, Palette p)
        {
            GameObject palm = new GameObject("TropicalPalm");
            palm.transform.SetParent(parent, false);
            palm.transform.localPosition = pos;
            palm.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            palm.transform.localScale = Vector3.one * scale;

            // 3-segment gently curved trunk
            Transform prev = palm.transform;
            Vector3 segLocalPos = Vector3.zero;
            float[] tilts = { 6f, 5f, 3f };
            float[] heights = { 2.2f, 2.2f, 2.0f };
            float[] radii = { 0.46f, 0.38f, 0.31f };

            Vector3 topPos = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = $"TrunkSeg{i}";
                seg.transform.SetParent(prev, false);
                float h = heights[i];
                seg.transform.localPosition = segLocalPos + new Vector3(i * 0.08f, h * 0.5f, 0f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, -tilts[i]);
                seg.transform.localScale = new Vector3(radii[i], h * 0.52f, radii[i]);
                seg.GetComponent<Renderer>().sharedMaterial = p.palmBark;
                Object.DestroyImmediate(seg.GetComponent<Collider>());

                topPos = seg.transform.localPosition + Vector3.up * (h * 0.48f);
                segLocalPos = topPos;
            }

            // Crown of 9 sculpted arched feathered coconut palm fronds
            GameObject crown = new GameObject("PalmCrown");
            crown.transform.SetParent(palm.transform, false);
            crown.transform.localPosition = topPos;

            for (int i = 0; i < 9; i++)
            {
                float angle = (360f / 9f) * i;
                GameObject frondPivot = new GameObject($"Frond{i}");
                frondPivot.transform.SetParent(crown.transform, false);
                float pitch = (i % 3 == 0) ? 10f : ((i % 3 == 1) ? 24f : 38f);
                frondPivot.transform.localRotation = Quaternion.Euler(pitch, angle, 0f);
                CreateSculptedMesh("LeafMesh", frondPivot.transform, _meshes.palmFrond, Vector3.zero, Vector3.one * (0.95f + (i % 2) * 0.16f), p.jungleFoliage);
            }
        }

        private static void BuildWaterGardenMoat(Transform parent, float x, float length, float centerZ, Palette p)
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "RoyalGardenMoat";
            water.transform.SetParent(parent, false);
            water.transform.localPosition = new Vector3(x, -1.08f, centerZ);
            water.transform.localScale = new Vector3(0.56f, 1f, length * 0.1f);
            Renderer r = water.GetComponent<Renderer>();
            r.sharedMaterial = p.moatWater;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // Outer stone retaining curb along the water edge
            float curbX = x > 0f ? x + 2.6f : x - 2.6f;
            CreateBox("MoatStoneCurb", parent, new Vector3(curbX, -1.02f, centerZ), new Vector3(0.55f, 0.46f, length), p.mossyStone, false);
        }

        private static void BuildMoonstoneInlay(Transform parent, Vector3 pos, Palette p)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "SandakadaPahana";
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = pos;
            disc.transform.localScale = new Vector3(2.35f, 0.015f, 2.35f);
            disc.GetComponent<Renderer>().sharedMaterial = p.moonstone;
            Object.DestroyImmediate(disc.GetComponent<Collider>());
        }

        private static void BuildOverheadJungleCanopy(Transform parent, float z, Palette p)
        {
            GameObject canopy = new GameObject("OverheadBanyanCanopy");
            canopy.transform.SetParent(parent, false);
            canopy.transform.localPosition = new Vector3(0f, 0f, z);

            // Tall arching gnarled tree limbs curving high over the road (never blocks gameplay!)
            CreateBox("LeftBranch", canopy.transform, new Vector3(-7.4f, 6.2f, 0f), new Vector3(0.9f, 8.6f, 0.9f), p.palmBark, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
            CreateBox("RightBranch", canopy.transform, new Vector3(7.4f, 6.4f, 1.2f), new Vector3(0.85f, 8.8f, 0.85f), p.palmBark, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            CreateBox("SpanBranch", canopy.transform, new Vector3(0f, 9.6f, 0.6f), new Vector3(11.8f, 0.72f, 0.78f), p.palmBark, false)
                .transform.localRotation = Quaternion.Euler(0f, 6f, -3f);

            // Lush dappled leaf clusters overhead casting real cinema shadows on the causeway
            Vector3[] leafOffsets =
            {
                new Vector3(-5.2f, 9.8f, -0.5f),
                new Vector3(-1.4f, 10.6f, 0.8f),
                new Vector3(2.8f, 10.2f, 0.2f),
                new Vector3(5.8f, 9.5f, 1.4f)
            };
            Vector3[] leafScales =
            {
                new Vector3(6.2f, 1.6f, 5.2f),
                new Vector3(5.6f, 1.5f, 4.6f),
                new Vector3(5.8f, 1.4f, 4.8f),
                new Vector3(5.2f, 1.6f, 4.4f)
            };
            for (int i = 0; i < leafOffsets.Length; i++)
            {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = $"CanopyLeaves_{i}";
                s.transform.SetParent(canopy.transform, false);
                s.transform.localPosition = leafOffsets[i];
                s.transform.localScale = leafScales[i];
                s.GetComponent<Renderer>().sharedMaterial = p.jungleFoliage;
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }

            // Hanging vines trailing down high along the sides
            CreateBox("SideVineL", canopy.transform, new Vector3(-5.8f, 6.9f, -0.4f), new Vector3(0.10f, 3.6f, 0.08f), p.vineLeaf, false);
            CreateBox("SideVineR", canopy.transform, new Vector3(5.7f, 7.1f, 0.9f), new Vector3(0.10f, 3.4f, 0.08f), p.vineLeaf, false);
        }

        private static void BuildFernCluster(Transform parent, Vector3 pos, Palette p)
        {
            GameObject ferns = new GameObject("TropicalFerns");
            ferns.transform.SetParent(parent, false);
            ferns.transform.localPosition = pos;
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f;
                GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cube);
                f.transform.SetParent(ferns.transform, false);
                f.transform.localRotation = Quaternion.Euler(26f, ang, 0f);
                f.transform.localPosition = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.35f, 0.52f);
                f.transform.localScale = new Vector3(0.32f, 0.05f, 1.25f);
                f.GetComponent<Renderer>().sharedMaterial = p.vineLeaf;
                Object.DestroyImmediate(f.GetComponent<Collider>());
            }
        }

        private static void BuildJungleBrickShrine(Transform parent, Vector3 basePos, Palette p)
        {
            GameObject shrine = new GameObject("AncientDagobaShrine");
            shrine.transform.SetParent(parent, false);
            shrine.transform.localPosition = basePos;

            CreateBox("BaseTier1", shrine.transform, new Vector3(0f, 0.7f, 0f), new Vector3(5.8f, 1.4f, 5.8f), p.mossyStone, false);
            CreateBox("BaseTier2", shrine.transform, new Vector3(0f, 1.8f, 0f), new Vector3(4.6f, 1.0f, 4.6f), p.terracotta, false);
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "ShrineDome";
            dome.transform.SetParent(shrine.transform, false);
            dome.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            dome.transform.localScale = new Vector3(4.0f, 3.6f, 4.0f);
            dome.GetComponent<Renderer>().sharedMaterial = p.terracotta;
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            CreateBox("Harmika", shrine.transform, new Vector3(0f, 4.6f, 0f), new Vector3(1.1f, 0.65f, 1.1f), p.sandstone, false);
            GameObject spire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spire.name = "Spire";
            spire.transform.SetParent(shrine.transform, false);
            spire.transform.localPosition = new Vector3(0f, 5.6f, 0f);
            spire.transform.localScale = new Vector3(0.32f, 0.9f, 0.32f);
            spire.GetComponent<Renderer>().sharedMaterial = p.sandstone;
            Object.DestroyImmediate(spire.GetComponent<Collider>());
        }

        private static void BuildMoatMist(Transform parent, Vector3 pos, Palette p)
        {
            GameObject mistGo = new GameObject("MoatMist");
            mistGo.transform.SetParent(parent, false);
            mistGo.transform.localPosition = pos;
            ParticleSystem ps = mistGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
            main.startColor = new Color(0.92f, 0.80f, 0.58f, 0.16f);
            main.maxParticles = 10;
            var emission = ps.emission;
            emission.rateOverTime = 1.8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 0.4f, 22f);
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = p.vfxMoatMist;
        }

        private static void BuildMossyBoulder(Transform parent, Vector3 pos, Vector3 scale, Palette p)
        {
            CreateSculptedMesh("MossyBoulder", parent, _meshes.organicBoulder, pos, scale, p.mossyStone);
        }

        private static void BuildBushCluster(Transform parent, Vector3 pos, Palette p)
        {
            GameObject cluster = new GameObject("JungleBush");
            cluster.transform.SetParent(parent, false);
            cluster.transform.localPosition = pos;

            Vector3[] offsets = { Vector3.zero, new Vector3(0.8f, -0.1f, 0.5f), new Vector3(-0.7f, -0.15f, -0.4f) };
            Vector3[] scales = { new Vector3(2.2f, 1.4f, 2.0f), new Vector3(1.6f, 1.1f, 1.5f), new Vector3(1.5f, 1.0f, 1.6f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.transform.SetParent(cluster.transform, false);
                s.transform.localPosition = offsets[i];
                s.transform.localScale = scales[i];
                s.GetComponent<Renderer>().sharedMaterial = p.jungleFoliage;
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }
        }

        private static void BuildSideRuinColumn(Transform parent, Vector3 basePos, float height, Palette p)
        {
            GameObject g = new GameObject("PolonnaruwaRuin");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = basePos;

            CreateBox("Plinth", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 1.6f), p.mossyStone, false);
            CreateSculptedMesh("Shaft", g.transform, _meshes.flutedPillar, new Vector3(0f, height * 0.5f + 0.4f, 0f), new Vector3(1.08f, height - 0.55f, 1.08f), p.granite);
            CreateBox("Band", g.transform, new Vector3(0f, height * 0.72f, 0f), new Vector3(1.22f, 0.3f, 1.22f), p.terracotta, false);
            CreateBox("Cap", g.transform, new Vector3(0f, height + 0.1f, 0f), new Vector3(1.4f, 0.38f, 1.4f), p.sandstone, false);
        }

        private static GameObject BuildPlayer(Palette p, RunnerCamera runnerCam)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2.0f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 1.0f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;

            Rigidbody rb = player.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            InputHandler input = player.AddComponent<InputHandler>();
            PlayerController controller = player.AddComponent<PlayerController>();

            // Visual root + hip-centered BodyRoot for articulated locomotion
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(player.transform, false);

            GameObject bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(visualRoot.transform, false);
            bodyRoot.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            // Torso pivot
            GameObject torsoPivot = new GameObject("TorsoPivot");
            torsoPivot.transform.SetParent(bodyRoot.transform, false);
            torsoPivot.transform.localPosition = Vector3.zero;

            CreateBox("Torso", torsoPivot.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.50f, 0.62f, 0.28f), p.explorerSuit, false);
            CreateBox("Belt", torsoPivot.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.52f, 0.10f, 0.30f), p.explorerBoots, false);
            CreateBox("Backpack", torsoPivot.transform, new Vector3(0f, 0.32f, -0.22f), new Vector3(0.38f, 0.44f, 0.20f), p.explorerBoots, false);
            GameObject bedroll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bedroll.name = "Bedroll";
            bedroll.transform.SetParent(torsoPivot.transform, false);
            bedroll.transform.localPosition = new Vector3(0f, 0.56f, -0.24f);
            bedroll.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bedroll.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
            bedroll.GetComponent<Renderer>().sharedMaterial = p.explorerScarf;
            Object.DestroyImmediate(bedroll.GetComponent<Collider>());

            // Head pivot
            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(torsoPivot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.66f, 0f);

            CreateBox("Neck", headPivot.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.16f, 0.12f, 0.16f), p.explorerSkin, false);
            CreateBox("Head", headPivot.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.30f, 0.32f, 0.30f), p.explorerSkin, false);
            CreateBox("HairCap", headPivot.transform, new Vector3(0f, 0.35f, -0.02f), new Vector3(0.32f, 0.14f, 0.32f), p.explorerHair, false);
            CreateBox("Bandana", headPivot.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.33f, 0.07f, 0.33f), p.explorerScarf, false);

            // Trailing explorer scarf pivot
            GameObject scarfPivot = new GameObject("ScarfPivot");
            scarfPivot.transform.SetParent(torsoPivot.transform, false);
            scarfPivot.transform.localPosition = new Vector3(0f, 0.58f, -0.14f);
            CreateBox("ScarfTail", scarfPivot.transform, new Vector3(0f, -0.22f, -0.04f), new Vector3(0.14f, 0.46f, 0.04f), p.explorerScarf, false);

            // Shoulder-pivoted arms
            Transform leftArm = BuildArm(torsoPivot.transform, "LeftArmPivot", -0.31f, p);
            Transform rightArm = BuildArm(torsoPivot.transform, "RightArmPivot", 0.31f, p);

            // Hip-pivoted legs
            Transform leftLeg = BuildLeg(bodyRoot.transform, "LeftLegPivot", -0.14f, p);
            Transform rightLeg = BuildLeg(bodyRoot.transform, "RightLegPivot", 0.14f, p);

            // Footstep dust particle trail
            GameObject dustGo = new GameObject("FootstepDust");
            dustGo.transform.SetParent(player.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 0.08f, -0.2f);
            ParticleSystem dustPs = dustGo.AddComponent<ParticleSystem>();
            var dm = dustPs.main;
            dm.loop = true;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.68f);
            dm.startColor = new Color(0.86f, 0.72f, 0.50f, 0.45f);
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            var de = dustPs.emission;
            de.rateOverTime = 0f;
            var ds = dustPs.shape;
            ds.shapeType = ParticleSystemShapeType.Box;
            ds.scale = new Vector3(0.6f, 0.1f, 0.3f);
            var dSize = dustPs.sizeOverLifetime;
            dSize.enabled = true;
            dSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.4f));
            var dpsr = dustPs.GetComponent<ParticleSystemRenderer>();
            dpsr.sharedMaterial = p.vfxDust;

            // Wire PlayerController (disable simple squash/bob since RunnerAnimator handles locomotion)
            SerializedObject pcSo = new SerializedObject(controller);
            pcSo.FindProperty("inputHandler").objectReferenceValue = input;
            pcSo.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            pcSo.FindProperty("runnerCamera").objectReferenceValue = runnerCam;
            pcSo.FindProperty("useSimpleVisualAnimation").boolValue = false;
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire RunnerAnimator
            RunnerAnimator anim = visualRoot.AddComponent<RunnerAnimator>();
            SerializedObject animSo = new SerializedObject(anim);
            animSo.FindProperty("playerController").objectReferenceValue = controller;
            animSo.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
            animSo.FindProperty("torso").objectReferenceValue = torsoPivot.transform;
            animSo.FindProperty("head").objectReferenceValue = headPivot.transform;
            animSo.FindProperty("leftArm").objectReferenceValue = leftArm;
            animSo.FindProperty("rightArm").objectReferenceValue = rightArm;
            animSo.FindProperty("leftLeg").objectReferenceValue = leftLeg;
            animSo.FindProperty("rightLeg").objectReferenceValue = rightLeg;
            animSo.FindProperty("scarf").objectReferenceValue = scarfPivot.transform;
            animSo.FindProperty("footstepDust").objectReferenceValue = dustPs;
            animSo.FindProperty("laneWidth").floatValue = 3.0f;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static Transform BuildArm(Transform parent, string name, float x, Palette p)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(x, 0.52f, 0f);

            CreateBox("Sleeve", pivot.transform, new Vector3(0f, -0.14f, 0f), new Vector3(0.16f, 0.28f, 0.16f), p.explorerSuit, false);
            CreateBox("Forearm", pivot.transform, new Vector3(0f, -0.40f, 0f), new Vector3(0.13f, 0.30f, 0.13f), p.explorerSkin, false);
            return pivot.transform;
        }

        private static Transform BuildLeg(Transform parent, string name, float x, Palette p)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(x, 0f, 0f);

            CreateBox("UpperLeg", pivot.transform, new Vector3(0f, -0.34f, 0f), new Vector3(0.19f, 0.68f, 0.20f), p.explorerSuit, false);
            CreateBox("Boot", pivot.transform, new Vector3(0f, -0.78f, 0.04f), new Vector3(0.20f, 0.28f, 0.28f), p.explorerBoots, false);
            return pivot.transform;
        }

        private static void BuildHorizonBackdrop(Palette p, Transform player)
        {
            GameObject backdrop = new GameObject("SigiriyaHorizonBackdrop");
            backdrop.transform.position = new Vector3(0f, 0f, 165f);

            HorizonFollower follower = backdrop.AddComponent<HorizonFollower>();
            SerializedObject hfSo = new SerializedObject(follower);
            hfSo.FindProperty("target").objectReferenceValue = player;
            hfSo.FindProperty("zOffset").floatValue = 165f;
            hfSo.ApplyModifiedPropertiesWithoutUndo();

            // Iconic sculpted organic Sigiriya Lion Rock monolith rising from the jungle mist
            CreateSculptedMesh("SigiriyaRockMassif", backdrop.transform, _meshes.sigiriyaRock, new Vector3(0f, -4f, 26f), new Vector3(44f, 84f, 40f), p.horizonRock);
            CreateBox("CitadelRuins", backdrop.transform, new Vector3(0f, 80f, 25f), new Vector3(28f, 4f, 14f), p.terracotta, false);

            // Organic sculpted Pidurangala Rock peak & layered Sri Lankan misty mountain ranges
            CreateSculptedMesh("PidurangalaPeak", backdrop.transform, _meshes.sigiriyaRock, new Vector3(-76f, -6f, 48f), new Vector3(32f, 58f, 30f), p.horizonMistRidge);
            CreateSculptedMesh("RidgeFarLeft", backdrop.transform, _meshes.mountainRidge, new Vector3(-115f, -4f, 58f), new Vector3(155f, 46f, 70f), p.horizonMistRidge);
            CreateSculptedMesh("RidgeFarRight", backdrop.transform, _meshes.mountainRidge, new Vector3(110f, -4f, 46f), new Vector3(165f, 48f, 72f), p.horizonMistRidge);
            CreateSculptedMesh("RidgeDeepCenter", backdrop.transform, _meshes.mountainRidge, new Vector3(36f, -4f, 82f), new Vector3(195f, 54f, 80f), p.horizonMistRidge);

            // Soaring circling birds high above Sigiriya Rock
            GameObject flockGo = new GameObject("SigiriyaBirdFlock");
            flockGo.transform.SetParent(backdrop.transform, false);
            flockGo.transform.localPosition = new Vector3(0f, 54f, 10f);
            flockGo.AddComponent<AmbientBirdFlock>();
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f);
                float r = 28f + (i % 2) * 14f;
                GameObject bird = CreateBox($"Bird_{i}", flockGo.transform,
                    new Vector3(Mathf.Cos(ang) * r, (i % 3) * 4.5f, Mathf.Sin(ang) * r),
                    new Vector3(2.8f, 0.25f, 0.65f), p.yakkaSkin, false);
                bird.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            }

            // Floating sunlit golden dust motes drifting across the causeway
            GameObject motesGo = new GameObject("SunlitJungleMotes");
            motesGo.transform.SetParent(backdrop.transform, false);
            motesGo.transform.localPosition = new Vector3(0f, 6f, -145f);
            ParticleSystem motes = motesGo.AddComponent<ParticleSystem>();
            var mm = motes.main;
            mm.loop = true;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            mm.startColor = new Color(1.0f, 0.90f, 0.56f, 0.55f);
            mm.maxParticles = 60;
            var me = motes.emission;
            me.rateOverTime = 14f;
            var ms = motes.shape;
            ms.shapeType = ParticleSystemShapeType.Box;
            ms.scale = new Vector3(26f, 10f, 36f);
            var mpsr = motes.GetComponent<ParticleSystemRenderer>();
            mpsr.sharedMaterial = p.vfxGoldSpark;

            // Soft diagonal golden sunbeams (God rays) streaming across the jungle causeway
            GameObject beamsRoot = new GameObject("GoldenSunbeams");
            beamsRoot.transform.SetParent(backdrop.transform, false);
            beamsRoot.transform.localPosition = new Vector3(0f, 10f, -135f);
            float[] beamZs = { -18f, 4f, 26f, 48f };
            float[] beamXs = { -5f, 3f, -2f, 5f };
            for (int i = 0; i < beamZs.Length; i++)
            {
                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Quad);
                beam.name = $"Sunbeam_{i}";
                beam.transform.SetParent(beamsRoot.transform, false);
                beam.transform.localPosition = new Vector3(beamXs[i], 2f, beamZs[i]);
                beam.transform.localRotation = Quaternion.Euler(0f, 12f, -34f);
                beam.transform.localScale = new Vector3(9f, 36f, 1f);
                Renderer r = beam.GetComponent<Renderer>();
                r.sharedMaterial = p.vfxSunbeam;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                Object.DestroyImmediate(beam.GetComponent<Collider>());
            }
        }

        private static void BuildYakkaChasers(Palette p, Transform player, PlayerController playerCtrl)
        {
            GameObject group = new GameObject("YakkaChasers (Raksha Demons)");
            YakkaChaser chaser = group.AddComponent<YakkaChaser>();

            // 1 larger Alpha Yakka in center + 2 flanking shadow Yakku
            float[] latOffsets = { 0f, -1.75f, 1.75f };
            float[] depthOffsets = { 0f, 0.85f, 0.95f };
            float[] phases = { 0f, 1.9f, 3.8f };
            float[] scales = { 1.18f, 0.96f, 0.96f };
            string[] names = { "Yakka_Alpha", "Yakka_Left", "Yakka_Right" };

            SerializedObject so = new SerializedObject(chaser);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("playerController").objectReferenceValue = playerCtrl;
            SerializedProperty yakkuArr = so.FindProperty("yakku");
            yakkuArr.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                GameObject root = new GameObject(names[i]);
                root.transform.SetParent(group.transform, false);
                root.transform.position = new Vector3(latOffsets[i], 0f, -4.2f - depthOffsets[i]);

                // Muscular shadow demon torso
                GameObject torsoPivot = new GameObject("TorsoPivot");
                torsoPivot.transform.SetParent(root.transform, false);
                torsoPivot.transform.localPosition = new Vector3(0f, 1.05f, 0f);

                CreateBox("Torso", torsoPivot.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.88f, 0.88f, 0.52f), p.yakkaSkin, false);
                CreateBox("ChestPlate", torsoPivot.transform, new Vector3(0f, 0.50f, 0.24f), new Vector3(0.68f, 0.48f, 0.14f), p.yakkaMaskGold, false);
                CreateBox("LoinCloth", torsoPivot.transform, new Vector3(0f, -0.06f, 0f), new Vector3(0.76f, 0.36f, 0.44f), p.yakkaMaskRed, false);
                CreateBox("SpineSpike1", torsoPivot.transform, new Vector3(0f, 0.72f, -0.30f), new Vector3(0.14f, 0.26f, 0.22f), p.yakkaMaskGold, false);
                CreateBox("SpineSpike2", torsoPivot.transform, new Vector3(0f, 0.40f, -0.30f), new Vector3(0.14f, 0.22f, 0.20f), p.yakkaMaskGold, false);

                // Iconic Sri Lankan Raksha Mask Head with glowing fiery eyes, fangs, golden horns & crest
                GameObject headPivot = new GameObject("HeadPivot");
                headPivot.transform.SetParent(torsoPivot.transform, false);
                headPivot.transform.localPosition = new Vector3(0f, 0.96f, 0.10f);

                CreateBox("SkullBack", headPivot.transform, new Vector3(0f, 0.20f, -0.08f), new Vector3(0.56f, 0.56f, 0.46f), p.yakkaSkin, false);
                CreateBox("RakshaMask", headPivot.transform, new Vector3(0f, 0.20f, 0.16f), new Vector3(0.72f, 0.62f, 0.24f), p.yakkaMaskRed, false);
                CreateBox("CrownBase", headPivot.transform, new Vector3(0f, 0.56f, 0.12f), new Vector3(0.78f, 0.18f, 0.26f), p.yakkaMaskGold, false);
                CreateBox("FlameCrest", headPivot.transform, new Vector3(0f, 0.78f, 0.08f), new Vector3(0.42f, 0.32f, 0.14f), p.yakkaMaskRed, false);

                // Bulging molten glowing fiery eyes
                GameObject eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eyeL.name = "EyeL";
                eyeL.transform.SetParent(headPivot.transform, false);
                eyeL.transform.localPosition = new Vector3(-0.18f, 0.26f, 0.29f);
                eyeL.transform.localScale = new Vector3(0.17f, 0.17f, 0.12f);
                eyeL.GetComponent<Renderer>().sharedMaterial = p.yakkaEyeGlow;
                Object.DestroyImmediate(eyeL.GetComponent<Collider>());

                GameObject eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eyeR.name = "EyeR";
                eyeR.transform.SetParent(headPivot.transform, false);
                eyeR.transform.localPosition = new Vector3(0.18f, 0.26f, 0.29f);
                eyeR.transform.localScale = new Vector3(0.17f, 0.17f, 0.12f);
                eyeR.GetComponent<Renderer>().sharedMaterial = p.yakkaEyeGlow;
                Object.DestroyImmediate(eyeR.GetComponent<Collider>());

                // Fierce ivory tusks / fangs
                CreateBox("FangL", headPivot.transform, new Vector3(-0.20f, 0.02f, 0.30f), new Vector3(0.09f, 0.24f, 0.09f), p.yakkaFang, false)
                    .transform.localRotation = Quaternion.Euler(-16f, 0f, -14f);
                CreateBox("FangR", headPivot.transform, new Vector3(0.20f, 0.02f, 0.30f), new Vector3(0.09f, 0.24f, 0.09f), p.yakkaFang, false)
                    .transform.localRotation = Quaternion.Euler(-16f, 0f, 14f);

                // Swept-back golden Raksha horns
                CreateBox("HornL", headPivot.transform, new Vector3(-0.42f, 0.56f, 0.02f), new Vector3(0.14f, 0.58f, 0.14f), p.yakkaMaskGold, false)
                    .transform.localRotation = Quaternion.Euler(-28f, 0f, 34f);
                CreateBox("HornR", headPivot.transform, new Vector3(0.42f, 0.56f, 0.02f), new Vector3(0.14f, 0.58f, 0.14f), p.yakkaMaskGold, false)
                    .transform.localRotation = Quaternion.Euler(-28f, 0f, -34f);

                // Clawed arms & bounding legs
                Transform leftArm = BuildYakkaArm(torsoPivot.transform, "LeftArm", -0.58f, p);
                Transform rightArm = BuildYakkaArm(torsoPivot.transform, "RightArm", 0.58f, p);
                Transform leftLeg = BuildYakkaLeg(root.transform, "LeftLeg", -0.26f, p);
                Transform rightLeg = BuildYakkaLeg(root.transform, "RightLeg", 0.26f, p);

                // Dark shadow smoke aura trailing behind the Yakku
                GameObject smokeGo = new GameObject("ShadowSmokeAura");
                smokeGo.transform.SetParent(root.transform, false);
                smokeGo.transform.localPosition = new Vector3(0f, 1.0f, -0.3f);
                ParticleSystem smoke = smokeGo.AddComponent<ParticleSystem>();
                var smMain = smoke.main;
                smMain.loop = true;
                smMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
                smMain.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
                smMain.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.6f);
                smMain.startColor = new Color(0.08f, 0.04f, 0.04f, 0.55f);
                smMain.simulationSpace = ParticleSystemSimulationSpace.World;
                var smEm = smoke.emission;
                smEm.rateOverTime = 12f;
                var smSh = smoke.shape;
                smSh.shapeType = ParticleSystemShapeType.Sphere;
                smSh.radius = 0.55f;
                var smR = smoke.GetComponent<ParticleSystemRenderer>();
                smR.sharedMaterial = p.vfxDarkSmoke;

                // Subtle fiery red rim light on the Alpha Yakka
                if (i == 0)
                {
                    GameObject glowGo = new GameObject("YakkaRimLight");
                    glowGo.transform.SetParent(headPivot.transform, false);
                    glowGo.transform.localPosition = new Vector3(0f, 0.2f, 0.7f);
                    Light l = glowGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1.0f, 0.22f, 0.06f);
                    l.intensity = 3.2f;
                    l.range = 6.5f;
                    l.shadows = LightShadows.None;
                }

                SerializedProperty el = yakkuArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("root").objectReferenceValue = root.transform;
                el.FindPropertyRelative("torso").objectReferenceValue = torsoPivot.transform;
                el.FindPropertyRelative("head").objectReferenceValue = headPivot.transform;
                el.FindPropertyRelative("leftArm").objectReferenceValue = leftArm;
                el.FindPropertyRelative("rightArm").objectReferenceValue = rightArm;
                el.FindPropertyRelative("leftLeg").objectReferenceValue = leftLeg;
                el.FindPropertyRelative("rightLeg").objectReferenceValue = rightLeg;
                el.FindPropertyRelative("lateralOffset").floatValue = latOffsets[i];
                el.FindPropertyRelative("depthOffset").floatValue = depthOffsets[i];
                el.FindPropertyRelative("phaseOffset").floatValue = phases[i];
                el.FindPropertyRelative("scale").floatValue = scales[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform BuildYakkaArm(Transform parent, string name, float x, Palette p)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(x, 0.72f, 0f);

            CreateBox("UpperArm", pivot.transform, new Vector3(0f, -0.26f, 0f), new Vector3(0.28f, 0.56f, 0.28f), p.yakkaSkin, false);
            CreateBox("Forearm", pivot.transform, new Vector3(0f, -0.68f, 0.06f), new Vector3(0.24f, 0.52f, 0.24f), p.yakkaMaskGold, false);
            CreateBox("Claws", pivot.transform, new Vector3(0f, -0.98f, 0.14f), new Vector3(0.22f, 0.22f, 0.28f), p.yakkaFang, false);
            return pivot.transform;
        }

        private static Transform BuildYakkaLeg(Transform parent, string name, float x, Palette p)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(x, 0.98f, 0f);

            CreateBox("LegUpper", pivot.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.32f, 0.88f, 0.32f), p.yakkaSkin, false);
            CreateBox("Foot", pivot.transform, new Vector3(0f, -0.90f, 0.08f), new Vector3(0.30f, 0.24f, 0.42f), p.yakkaSkin, false);
            return pivot.transform;
        }

        private static void BuildUI(InputHandler inputHandler)
        {
            Font font = GetDefaultFont();

            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            eventSystemGo.AddComponent<InputSystemUIInputModule>();
#else
            eventSystemGo.AddComponent<StandaloneInputModule>();
#endif

            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            UIManager uiManager = canvasGo.AddComponent<UIManager>();

            // START PANEL
            GameObject startPanel = CreatePanel("StartPanel", canvasGo.transform, new Color(0.08f, 0.05f, 0.02f, 0.36f));
            CreateText("TitleText", startPanel.transform, font, "SIGIRIYA RUN", 92, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.86f, 0.34f), new Vector2(0.5f, 0.77f), new Vector2(920f, 140f));
            CreateText("SubtitleText", startPanel.transform, font, "Ancient Ruins Endless Runner", 34, TextAnchor.MiddleCenter,
                new Color(0.98f, 0.92f, 0.78f), new Vector2(0.5f, 0.70f), new Vector2(760f, 70f));
            Text startBestText = CreateText("StartHighScoreText", startPanel.transform, font, "BEST: 0", 42, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.62f), new Vector2(600f, 72f));

            // Difficulty Selector Row
            CreateText("DifficultyLabel", startPanel.transform, font, "SELECT DIFFICULTY", 26, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.86f, 0.68f), new Vector2(0.5f, 0.55f), new Vector2(500f, 44f));
            Button easyBtn = CreateAnchoredButton("EasyButton", startPanel.transform, font, "EASY", 32,
                new Color(0.24f, 0.18f, 0.13f, 0.85f), new Vector2(0.5f, 0.50f), new Vector2(-235f, 0f), new Vector2(210f, 78f));
            Button normalBtn = CreateAnchoredButton("NormalButton", startPanel.transform, font, "NORMAL", 32,
                new Color(0.84f, 0.52f, 0.12f), new Vector2(0.5f, 0.50f), new Vector2(0f, 0f), new Vector2(210f, 78f));
            Button hardBtn = CreateAnchoredButton("HardButton", startPanel.transform, font, "HARD", 32,
                new Color(0.24f, 0.18f, 0.13f, 0.85f), new Vector2(0.5f, 0.50f), new Vector2(235f, 0f), new Vector2(210f, 78f));
            Text diffDescText = CreateText("DifficultyDescription", startPanel.transform, font,
                "NORMAL — Balanced speed • 1.5x Score", 24, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.90f, 0.68f), new Vector2(0.5f, 0.445f), new Vector2(860f, 50f));

            Button startBtn = CreateButton("StartButton", startPanel.transform, font, "PLAY", 46,
                new Color(0.76f, 0.28f, 0.10f), new Vector2(0.5f, 0.34f), new Vector2(380f, 110f));
            Button openSettingsBtn = CreateButton("SettingsButton", startPanel.transform, font, "SETTINGS / BGM", 30,
                new Color(0.20f, 0.14f, 0.09f, 0.90f), new Vector2(0.5f, 0.245f), new Vector2(360f, 74f));

            CreateText("ControlsHint", startPanel.transform, font, "A/D or Swipe Left/Right  |  W/Space to Jump  |  S/Swipe Down to Slide",
                24, TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 0.74f), new Vector2(0.5f, 0.16f), new Vector2(980f, 70f));

            // HUD PANEL
            GameObject hudPanel = CreatePanel("HudPanel", canvasGo.transform, Color.clear);
            hudPanel.SetActive(false);

            Text scoreText = CreateAnchoredText("ScoreText", hudPanel.transform, font, "0", 62, TextAnchor.UpperLeft,
                new Color(1.0f, 0.95f, 0.82f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(420f, 90f));
            Text distanceText = CreateAnchoredText("DistanceText", hudPanel.transform, font, "0 m", 34, TextAnchor.UpperLeft,
                new Color(0.95f, 0.85f, 0.68f), new Vector2(0f, 1f), new Vector2(40f, -120f), new Vector2(320f, 60f));
            Text speedText = CreateAnchoredText("SpeedText", hudPanel.transform, font, "12.0 m/s", 28, TextAnchor.UpperLeft,
                new Color(0.90f, 0.78f, 0.58f), new Vector2(0f, 1f), new Vector2(40f, -172f), new Vector2(280f, 50f));
            Text hudDiffBadge = CreateAnchoredText("HudDifficultyBadge", hudPanel.transform, font, "NORMAL", 26, TextAnchor.UpperLeft,
                new Color(1.0f, 0.86f, 0.42f), new Vector2(0f, 1f), new Vector2(40f, -214f), new Vector2(280f, 44f));

            Text coinsText = CreateAnchoredText("CoinsText", hudPanel.transform, font, "0", 48, TextAnchor.UpperRight,
                new Color(1.0f, 0.82f, 0.22f), new Vector2(1f, 1f), new Vector2(-265f, -45f), new Vector2(240f, 75f));
            Button muteBtn = CreateAnchoredButton("MuteButton", hudPanel.transform, font, "SND", 24,
                new Color(0.18f, 0.12f, 0.08f, 0.78f), new Vector2(1f, 1f), new Vector2(-186f, -78f), new Vector2(92f, 82f));
            Text muteBtnText = muteBtn.GetComponentInChildren<Text>();
            Button pauseBtn = CreateAnchoredButton("PauseButton", hudPanel.transform, font, "||", 34,
                new Color(0.18f, 0.12f, 0.08f, 0.78f), new Vector2(1f, 1f), new Vector2(-78f, -78f), new Vector2(88f, 82f));

            // On-Screen Control Pad (translucent, toggleable in Settings)
            GameObject touchControlsRoot = new GameObject("TouchControlsRoot", typeof(RectTransform));
            touchControlsRoot.transform.SetParent(hudPanel.transform, false);
            RectTransform tcRt = touchControlsRoot.GetComponent<RectTransform>();
            tcRt.anchorMin = Vector2.zero;
            tcRt.anchorMax = Vector2.one;
            tcRt.offsetMin = Vector2.zero;
            tcRt.offsetMax = Vector2.zero;

            Button btnLeft = CreateAnchoredButton("BtnLeft", touchControlsRoot.transform, font, "<", 56,
                new Color(0.12f, 0.08f, 0.05f, 0.42f), new Vector2(0f, 0f), new Vector2(110f, 120f), new Vector2(140f, 140f));
            Button btnRight = CreateAnchoredButton("BtnRight", touchControlsRoot.transform, font, ">", 56,
                new Color(0.12f, 0.08f, 0.05f, 0.42f), new Vector2(0f, 0f), new Vector2(280f, 120f), new Vector2(140f, 140f));
            Button btnSlide = CreateAnchoredButton("BtnSlide", touchControlsRoot.transform, font, "SLIDE", 28,
                new Color(0.12f, 0.08f, 0.05f, 0.42f), new Vector2(1f, 0f), new Vector2(-120f, 95f), new Vector2(160f, 110f));
            Button btnJump = CreateAnchoredButton("BtnJump", touchControlsRoot.transform, font, "JUMP", 28,
                new Color(0.76f, 0.28f, 0.10f, 0.48f), new Vector2(1f, 0f), new Vector2(-120f, 230f), new Vector2(160f, 110f));

            // PAUSE PANEL (with live Bera BGM & SFX sliders)
            GameObject pausePanel = CreatePanel("PausePanel", canvasGo.transform, new Color(0.06f, 0.04f, 0.02f, 0.76f));
            pausePanel.SetActive(false);
            CreateText("PauseTitle", pausePanel.transform, font, "PAUSED", 74, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.84f, 0.32f), new Vector2(0.5f, 0.74f), new Vector2(600f, 110f));

            CreateAnchoredText("PauseBgmLabel", pausePanel.transform, font, "BERA BGM VOLUME", 26, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.72f), new Vector2(0.5f, 0.62f), new Vector2(-280f, 0f), new Vector2(360f, 44f));
            Text pauseBgmVal = CreateAnchoredText("PauseBgmValue", pausePanel.transform, font, "65%", 26, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.5f, 0.62f), new Vector2(280f, 0f), new Vector2(120f, 44f));
            Slider pauseBgmSlider = CreateSlider("PauseBgmSlider", pausePanel.transform, new Vector2(0.5f, 0.575f), new Vector2(560f, 38f), 0.65f,
                new Color(0.84f, 0.48f, 0.12f));

            CreateAnchoredText("PauseSfxLabel", pausePanel.transform, font, "SFX VOLUME", 26, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.72f), new Vector2(0.5f, 0.515f), new Vector2(-280f, 0f), new Vector2(360f, 44f));
            Text pauseSfxVal = CreateAnchoredText("PauseSfxValue", pausePanel.transform, font, "85%", 26, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.5f, 0.515f), new Vector2(280f, 0f), new Vector2(120f, 44f));
            Slider pauseSfxSlider = CreateSlider("PauseSfxSlider", pausePanel.transform, new Vector2(0.5f, 0.47f), new Vector2(560f, 38f), 0.85f,
                new Color(0.28f, 0.66f, 0.34f));

            Button resumeBtn = CreateButton("ResumeButton", pausePanel.transform, font, "RESUME", 40,
                new Color(0.24f, 0.54f, 0.24f), new Vector2(0.5f, 0.34f), new Vector2(360f, 96f));
            Button pauseRestartBtn = CreateButton("PauseRestartButton", pausePanel.transform, font, "RESTART", 40,
                new Color(0.76f, 0.28f, 0.10f), new Vector2(0.5f, 0.23f), new Vector2(360f, 96f));

            // SETTINGS PANEL (Full Audio & Controls Config)
            GameObject settingsPanel = CreatePanel("SettingsPanel", canvasGo.transform, new Color(0.06f, 0.04f, 0.02f, 0.88f));
            settingsPanel.SetActive(false);
            CreateText("SettingsTitle", settingsPanel.transform, font, "SETTINGS", 68, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.84f, 0.32f), new Vector2(0.5f, 0.78f), new Vector2(600f, 100f));

            CreateAnchoredText("SetBgmLabel", settingsPanel.transform, font, "BERA BGM VOLUME", 28, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.72f), new Vector2(0.5f, 0.65f), new Vector2(-300f, 0f), new Vector2(380f, 46f));
            Text setBgmVal = CreateAnchoredText("SetBgmValue", settingsPanel.transform, font, "65%", 28, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.5f, 0.65f), new Vector2(300f, 0f), new Vector2(120f, 46f));
            Slider setBgmSlider = CreateSlider("SetBgmSlider", settingsPanel.transform, new Vector2(0.5f, 0.60f), new Vector2(600f, 40f), 0.65f,
                new Color(0.84f, 0.48f, 0.12f));

            CreateAnchoredText("SetSfxLabel", settingsPanel.transform, font, "SFX VOLUME", 28, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.72f), new Vector2(0.5f, 0.52f), new Vector2(-300f, 0f), new Vector2(380f, 46f));
            Text setSfxVal = CreateAnchoredText("SetSfxValue", settingsPanel.transform, font, "85%", 28, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.5f, 0.52f), new Vector2(300f, 0f), new Vector2(120f, 46f));
            Slider setSfxSlider = CreateSlider("SetSfxSlider", settingsPanel.transform, new Vector2(0.5f, 0.47f), new Vector2(600f, 40f), 0.85f,
                new Color(0.28f, 0.66f, 0.34f));

            CreateAnchoredText("SetSensLabel", settingsPanel.transform, font, "SWIPE SENSITIVITY", 28, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.90f, 0.72f), new Vector2(0.5f, 0.39f), new Vector2(-300f, 0f), new Vector2(380f, 46f));
            Text setSensVal = CreateAnchoredText("SetSensValue", settingsPanel.transform, font, "55%", 28, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.5f, 0.39f), new Vector2(300f, 0f), new Vector2(120f, 46f));
            Slider setSensSlider = CreateSlider("SetSensSlider", settingsPanel.transform, new Vector2(0.5f, 0.34f), new Vector2(600f, 40f), 0.55f,
                new Color(0.32f, 0.56f, 0.86f));

            Button touchToggleBtn = CreateButton("TouchControlsToggle", settingsPanel.transform, font, "ON-SCREEN BUTTONS: ON", 28,
                new Color(0.24f, 0.42f, 0.24f), new Vector2(0.5f, 0.24f), new Vector2(520f, 82f));
            Text touchToggleText = touchToggleBtn.GetComponentInChildren<Text>();

            Button closeSettingsBtn = CreateButton("CloseSettingsButton", settingsPanel.transform, font, "BACK", 38,
                new Color(0.76f, 0.28f, 0.10f), new Vector2(0.5f, 0.13f), new Vector2(320f, 92f));

            // GAME OVER PANEL
            GameObject gameOverPanel = CreatePanel("GameOverPanel", canvasGo.transform, new Color(0.08f, 0.03f, 0.02f, 0.75f));
            gameOverPanel.SetActive(false);
            CreateText("GameOverTitle", gameOverPanel.transform, font, "RUN ENDED", 78, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.42f, 0.26f), new Vector2(0.5f, 0.72f), new Vector2(720f, 120f));
            GameObject newBestBadge = CreateText("NewBestBadge", gameOverPanel.transform, font, "NEW HIGH SCORE!", 38, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.84f, 0.22f), new Vector2(0.5f, 0.63f), new Vector2(600f, 65f)).gameObject;
            newBestBadge.SetActive(false);

            CreateText("FinalScoreLabel", gameOverPanel.transform, font, "SCORE", 30, TextAnchor.MiddleCenter,
                new Color(0.88f, 0.80f, 0.68f), new Vector2(0.5f, 0.55f), new Vector2(400f, 50f));
            Text finalScoreText = CreateText("FinalScoreText", gameOverPanel.transform, font, "0", 66, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.49f), new Vector2(500f, 90f));

            CreateText("FinalCoinsLabel", gameOverPanel.transform, font, "KAHAVANU COINS", 28, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.82f, 0.38f), new Vector2(0.5f, 0.41f), new Vector2(450f, 50f));
            Text finalCoinsText = CreateText("FinalCoinsText", gameOverPanel.transform, font, "0", 48, TextAnchor.MiddleCenter,
                new Color(1.0f, 0.84f, 0.24f), new Vector2(0.5f, 0.36f), new Vector2(360f, 70f));

            Text bestScoreText = CreateText("BestScoreText", gameOverPanel.transform, font, "0", 40, TextAnchor.MiddleCenter,
                new Color(0.92f, 0.86f, 0.75f), new Vector2(0.5f, 0.28f), new Vector2(480f, 65f));
            CreateText("BestScoreLabel", gameOverPanel.transform, font, "BEST", 24, TextAnchor.MiddleCenter,
                new Color(0.82f, 0.74f, 0.62f), new Vector2(0.5f, 0.315f), new Vector2(300f, 40f));

            Button restartBtn = CreateButton("RestartButton", gameOverPanel.transform, font, "PLAY AGAIN", 42,
                new Color(0.76f, 0.28f, 0.10f), new Vector2(0.5f, 0.17f), new Vector2(420f, 108f));

            SerializedObject uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("startPanel").objectReferenceValue = startPanel;
            uiSo.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            uiSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            uiSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;

            uiSo.FindProperty("startHighScoreText").objectReferenceValue = startBestText;
            uiSo.FindProperty("startButton").objectReferenceValue = startBtn;
            uiSo.FindProperty("openSettingsButton").objectReferenceValue = openSettingsBtn;
            uiSo.FindProperty("easyButton").objectReferenceValue = easyBtn;
            uiSo.FindProperty("normalButton").objectReferenceValue = normalBtn;
            uiSo.FindProperty("hardButton").objectReferenceValue = hardBtn;
            uiSo.FindProperty("difficultyDescriptionText").objectReferenceValue = diffDescText;

            uiSo.FindProperty("scoreText").objectReferenceValue = scoreText;
            uiSo.FindProperty("distanceText").objectReferenceValue = distanceText;
            uiSo.FindProperty("coinsText").objectReferenceValue = coinsText;
            uiSo.FindProperty("speedText").objectReferenceValue = speedText;
            uiSo.FindProperty("hudDifficultyBadgeText").objectReferenceValue = hudDiffBadge;
            uiSo.FindProperty("muteButton").objectReferenceValue = muteBtn;
            uiSo.FindProperty("muteButtonText").objectReferenceValue = muteBtnText;
            uiSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;

            uiSo.FindProperty("inputHandler").objectReferenceValue = inputHandler;
            uiSo.FindProperty("touchControlsRoot").objectReferenceValue = touchControlsRoot;
            uiSo.FindProperty("btnLeft").objectReferenceValue = btnLeft;
            uiSo.FindProperty("btnRight").objectReferenceValue = btnRight;
            uiSo.FindProperty("btnJump").objectReferenceValue = btnJump;
            uiSo.FindProperty("btnSlide").objectReferenceValue = btnSlide;

            uiSo.FindProperty("pauseBgmSlider").objectReferenceValue = pauseBgmSlider;
            uiSo.FindProperty("pauseBgmValueText").objectReferenceValue = pauseBgmVal;
            uiSo.FindProperty("pauseSfxSlider").objectReferenceValue = pauseSfxSlider;
            uiSo.FindProperty("pauseSfxValueText").objectReferenceValue = pauseSfxVal;
            uiSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            uiSo.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;

            uiSo.FindProperty("settingsBgmSlider").objectReferenceValue = setBgmSlider;
            uiSo.FindProperty("settingsBgmValueText").objectReferenceValue = setBgmVal;
            uiSo.FindProperty("settingsSfxSlider").objectReferenceValue = setSfxSlider;
            uiSo.FindProperty("settingsSfxValueText").objectReferenceValue = setSfxVal;
            uiSo.FindProperty("settingsSensitivitySlider").objectReferenceValue = setSensSlider;
            uiSo.FindProperty("settingsSensitivityValueText").objectReferenceValue = setSensVal;
            uiSo.FindProperty("touchControlsToggleButton").objectReferenceValue = touchToggleBtn;
            uiSo.FindProperty("touchControlsToggleText").objectReferenceValue = touchToggleText;
            uiSo.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;

            uiSo.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
            uiSo.FindProperty("finalCoinsText").objectReferenceValue = finalCoinsText;
            uiSo.FindProperty("bestScoreText").objectReferenceValue = bestScoreText;
            uiSo.FindProperty("newBestBadge").objectReferenceValue = newBestBadge;
            uiSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider && _meshes.chamferedBlock != null)
            {
                go.GetComponent<MeshFilter>().sharedMesh = _meshes.chamferedBlock;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        private static GameObject CreateSculptedMesh(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private static void SetEnumProperty(Object target, string propertyName, int enumValueIndex)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.enumValueIndex = enumValueIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Font GetDefaultFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = panel.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = bgColor.a > 0.01f;
            return panel;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            TextAnchor align,
            Color color,
            Vector2 anchorCenter,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = FontStyle.Bold;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreateAnchoredText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            TextAnchor align,
            Color color,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = FontStyle.Bold;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Font font,
            string label,
            int fontSize,
            Color bgColor,
            Vector2 anchorCenter,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText("Label", go.transform, font, label, fontSize, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), size);
            txt.raycastTarget = false;
            return btn;
        }

        private static Button CreateAnchoredButton(
            string name,
            Transform parent,
            Font font,
            string label,
            int fontSize,
            Color bgColor,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText("Label", go.transform, font, label, fontSize, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.5f), size);
            txt.raycastTarget = false;
            return btn;
        }

        private static Slider CreateSlider(
            string name,
            Transform parent,
            Vector2 anchorCenter,
            Vector2 size,
            float initialValue,
            Color fillColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorCenter;
            rt.anchorMax = anchorCenter;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            // Track background
            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.18f, 0.14f, 0.10f, 0.92f);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(6f, 0f);
            faRt.offsetMax = new Vector2(-6f, 0f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = new Vector2(1f, 1f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = fillColor;

            // Handle Slide Area
            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(18f, 0f);
            haRt.offsetMax = new Vector2(-18f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(36f, 36f);
            Image hImg = handle.GetComponent<Image>();
            hImg.color = new Color(1.0f, 0.92f, 0.72f);

            Slider slider = go.GetComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initialValue);
            return slider;
        }
    }
}
#endif
