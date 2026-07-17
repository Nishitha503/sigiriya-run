#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using SigiriyaRun.Player;
using SigiriyaRun.World;
using SigiriyaRun.Collectibles;

namespace SigiriyaRun.Editor
{
    public class RealisticAssetSwapperWindow : EditorWindow
    {
        private const string AnimationsDir = "Assets/Animations";
        private const string CharactersDir = "Assets/Characters";
        private const string ControllerPath = "Assets/Animations/SigiriyaRunner.controller";

        private const string LowBarrierPrefabPath = "Assets/Prefabs/PF_Obstacle_LowBarrier.prefab";
        private const string HighArchPrefabPath = "Assets/Prefabs/PF_Obstacle_HighArch.prefab";
        private const string TallPillarPrefabPath = "Assets/Prefabs/PF_Obstacle_TallPillar.prefab";
        private const string CoinPrefabPath = "Assets/Prefabs/PF_Coin_Kahavanu.prefab";
        private const string TrackSegmentPrefabPath = "Assets/Prefabs/PF_TrackSegment.prefab";

        // Section 1: Character
        private GameObject _characterPrefab;
        private Object _idleAnimAsset;
        private Object _runAnimAsset;
        private Object _jumpAnimAsset;
        private Object _slideAnimAsset;
        private Object _crashAnimAsset;
        private float _targetCharacterHeight = 1.78f;

        // Section 2: Realistic World Assets
        private GameObject _lowBarrierMesh;
        private GameObject _highArchMesh;
        private GameObject _tallPillarMesh;
        private GameObject _coinMesh;
        private GameObject _treePrefab;

        private Vector2 _scrollPos;

        [MenuItem("Sigiriya Run/Realistic Character & Asset Swapper")]
        public static void OpenWindow()
        {
            var win = GetWindow<RealisticAssetSwapperWindow>("Sigiriya Asset Swapper");
            win.minSize = new Vector2(440f, 680f);
            win.Show();
        }

        private void OnEnable()
        {
            if (_characterPrefab == null)
            {
                AutoDetectFromCharactersFolder();
            }
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Sigiriya Run — Film-Quality Asset Swapper", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Drop free Mixamo characters/animations or Fab/Megascans/Asset Store 3D models below. " +
                "All colliders, lane physics, and scoring stay untouched!",
                MessageType.Info);

            EditorGUILayout.Space(10);
            DrawCharacterSection();
            EditorGUILayout.Space(16);
            DrawWorldAssetsSection();
            EditorGUILayout.Space(16);
            DrawGuideSection();

            EditorGUILayout.EndScrollView();
        }

        private void DrawCharacterSection()
        {
            EditorGUILayout.LabelField("1. Realistic Human Character (Mixamo / Humanoid FBX)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            if (GUILayout.Button("Auto-Detect FBX & Animations from Assets/Characters", GUILayout.Height(26)))
            {
                AutoDetectFromCharactersFolder();
            }
            EditorGUILayout.Space(4);

            _characterPrefab = (GameObject)EditorGUILayout.ObjectField("Character Model (FBX/Prefab)", _characterPrefab, typeof(GameObject), false);
            _idleAnimAsset = EditorGUILayout.ObjectField("Idle Anim (Clip or FBX)", _idleAnimAsset, typeof(Object), false);
            _runAnimAsset = EditorGUILayout.ObjectField("Run Anim (Clip or FBX)", _runAnimAsset, typeof(Object), false);
            _jumpAnimAsset = EditorGUILayout.ObjectField("Jump Anim (Clip or FBX)", _jumpAnimAsset, typeof(Object), false);
            _slideAnimAsset = EditorGUILayout.ObjectField("Slide Anim (Clip or FBX)", _slideAnimAsset, typeof(Object), false);
            _crashAnimAsset = EditorGUILayout.ObjectField("Crash/Fall Anim (Optional)", _crashAnimAsset, typeof(Object), false);
            _targetCharacterHeight = EditorGUILayout.Slider("Target Height (m)", _targetCharacterHeight, 1.3f, 2.2f);

            EditorGUILayout.Space(6);
            GUI.enabled = _characterPrefab != null;
            if (GUILayout.Button("Apply Realistic Character to Scene", GUILayout.Height(34)))
            {
                ApplyRealisticCharacter();
            }
            GUI.enabled = true;

            EditorGUILayout.EndVertical();
        }

        private void DrawWorldAssetsSection()
        {
            EditorGUILayout.LabelField("2. Photorealistic Ruins & Jungle (Fab / Asset Store)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            _lowBarrierMesh = (GameObject)EditorGUILayout.ObjectField("Low Barrier Model", _lowBarrierMesh, typeof(GameObject), false);
            if (GUILayout.Button("Swap Low Barrier Visual") && _lowBarrierMesh != null)
            {
                SwapSimpleObstacleVisual(LowBarrierPrefabPath, _lowBarrierMesh, new Vector3(2.4f, 1.0f, 0.7f));
            }

            EditorGUILayout.Space(4);
            _highArchMesh = (GameObject)EditorGUILayout.ObjectField("High Arch / Gate Model", _highArchMesh, typeof(GameObject), false);
            if (GUILayout.Button("Swap High Arch Visual") && _highArchMesh != null)
            {
                SwapHighArchVisual(HighArchPrefabPath, _highArchMesh);
            }

            EditorGUILayout.Space(4);
            _tallPillarMesh = (GameObject)EditorGUILayout.ObjectField("Tall Pillar / Ruin Model", _tallPillarMesh, typeof(GameObject), false);
            if (GUILayout.Button("Swap Tall Pillar Visual") && _tallPillarMesh != null)
            {
                SwapSimpleObstacleVisual(TallPillarPrefabPath, _tallPillarMesh, new Vector3(1.9f, 3.5f, 1.2f));
            }

            EditorGUILayout.Space(4);
            _coinMesh = (GameObject)EditorGUILayout.ObjectField("Gold Coin / Relic Model", _coinMesh, typeof(GameObject), false);
            if (GUILayout.Button("Swap Coin Visual") && _coinMesh != null)
            {
                SwapCoinVisual(CoinPrefabPath, _coinMesh);
            }

            EditorGUILayout.Space(4);
            _treePrefab = (GameObject)EditorGUILayout.ObjectField("Tropical Palm / Tree Prefab", _treePrefab, typeof(GameObject), false);
            if (GUILayout.Button("Swap All Track Trees") && _treePrefab != null)
            {
                SwapTrackTrees(TrackSegmentPrefabPath, _treePrefab);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawGuideSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Where to get FREE Film-Quality 3D Assets", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("• Character + Mocap: https://www.mixamo.com (Free)", EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("• Scanned Ruins & Palms: https://www.fab.com (Megascans)", EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField("• Unity Asset Store: https://assetstore.unity.com", EditorStyles.wordWrappedLabel);

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Open Free Mixamo & Fab Guide (Log to Console)", GUILayout.Height(28)))
            {
                Debug.Log(
                    "=== SIGIRIYA RUN — FREE FILM-QUALITY ASSET GUIDE ===\n" +
                    "1. MIXAMO CHARACTER (https://www.mixamo.com):\n" +
                    "   - Pick a realistic character (e.g., 'Aj', 'Remy', 'Ty', or 'Erika Archer').\n" +
                    "   - Download as 'FBX for Unity (.fbx)' with T-Pose.\n" +
                    "   - Download animations (check 'In Place'!): 'Breathing Idle', 'Fast Run', 'Jump', 'Running Slide', 'Falling Forward Death'.\n" +
                    "   - Import into Assets/Characters/ in Unity and drop into the Swapper window!\n\n" +
                    "2. FAB / MEGASCANS & ASSET STORE (https://www.fab.com | https://assetstore.unity.com):\n" +
                    "   - Search: 'Ancient Temple Ruins', 'Mossy Stone Pillar', 'Tropical Palm Tree', 'Gold Coin'.\n" +
                    "   - Drop the imported prefabs into Section 2 above to upgrade visuals while keeping exact hitboxes!"
                );
            }
            EditorGUILayout.EndVertical();
        }

        public static bool TryAutoApplyCharacterInScene()
        {
            var temp = CreateInstance<RealisticAssetSwapperWindow>();
            temp.AutoDetectFromCharactersFolder();
            bool applied = false;
            if (temp._characterPrefab != null)
            {
                temp.ApplyRealisticCharacter(showDialog: false);
                applied = true;
            }
            DestroyImmediate(temp);
            return applied;
        }

        private void ApplyRealisticCharacter(bool showDialog = true)
        {
            EnsureFolder(AnimationsDir);

            // Auto-configure character FBX as Humanoid & extract/convert materials for URP (prevents pink shaders!)
            EnsureHumanoidRig(_characterPrefab);
            ExtractAndConvertCharacterMaterialsForURP(_characterPrefab);

            // Extract & configure clips
            AnimationClip idleClip = ExtractClip(_idleAnimAsset, loop: true);
            AnimationClip runClip = ExtractClip(_runAnimAsset, loop: true);
            AnimationClip jumpClip = ExtractClip(_jumpAnimAsset, loop: false);
            AnimationClip slideClip = ExtractClip(_slideAnimAsset, loop: false);
            AnimationClip crashClip = ExtractClip(_crashAnimAsset, loop: false);

            // Build AnimatorController
            AnimatorController controller = BuildRunnerAnimatorController(idleClip, runClip, jumpClip, slideClip, crashClip);

            // Find Player in scene
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc == null)
            {
                EditorUtility.DisplayDialog("Player Not Found", "Could not find a PlayerController in the open scene. Open SigiriyaPrototype.unity first!", "OK");
                return;
            }

            Transform visualRoot = pc.transform.Find("VisualRoot");
            if (visualRoot == null)
            {
                GameObject vr = new GameObject("VisualRoot");
                vr.transform.SetParent(pc.transform, false);
                visualRoot = vr.transform;
            }

            // Disable procedural primitive animator if present
            RunnerAnimator oldAnim = visualRoot.GetComponent<RunnerAnimator>();
            if (oldAnim != null)
            {
                oldAnim.enabled = false;
            }

            // Clear old children under VisualRoot
            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(visualRoot.GetChild(i).gameObject);
            }

            // Instantiate new realistic character inside a TiltRoot
            GameObject tiltRoot = new GameObject("TiltRoot");
            tiltRoot.transform.SetParent(visualRoot, false);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_characterPrefab, tiltRoot.transform);
            if (instance == null)
            {
                instance = Instantiate(_characterPrefab, tiltRoot.transform);
            }
            instance.name = _characterPrefab.name;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Auto-scale to targetHeight and rest feet cleanly at y = 0
            FitObjectHeightAndGround(instance, _targetCharacterHeight);

            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            // Remove any extra physics colliders inside the visual mesh
            foreach (Collider c in instance.GetComponentsInChildren<Collider>())
            {
                DestroyImmediate(c);
            }

            // Add/wire HumanoidRunnerBridge
            HumanoidRunnerBridge bridge = visualRoot.GetComponent<HumanoidRunnerBridge>();
            if (bridge == null)
            {
                bridge = visualRoot.gameObject.AddComponent<HumanoidRunnerBridge>();
            }

            ParticleSystem dustPs = pc.transform.Find("FootstepDust")?.GetComponent<ParticleSystem>();
            SerializedObject bridgeSo = new SerializedObject(bridge);
            bridgeSo.FindProperty("playerController").objectReferenceValue = pc;
            bridgeSo.FindProperty("animator").objectReferenceValue = animator;
            bridgeSo.FindProperty("tiltRoot").objectReferenceValue = tiltRoot.transform;
            if (dustPs != null)
            {
                bridgeSo.FindProperty("footstepDust").objectReferenceValue = dustPs;
            }
            bridgeSo.FindProperty("laneWidth").floatValue = 3.0f;
            bridgeSo.ApplyModifiedPropertiesWithoutUndo();

            // Ensure PlayerController simple visual animation is disabled
            SerializedObject pcSo = new SerializedObject(pc);
            SerializedProperty simpleProp = pcSo.FindProperty("useSimpleVisualAnimation");
            if (simpleProp != null)
            {
                simpleProp.boolValue = false;
                pcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            if (showDialog)
            {
                string animInfo = (runClip == null || jumpClip == null || slideClip == null)
                    ? "\n\nBuilt-in Biomechanical Sprint/Jump/Slide animation is ACTIVE immediately (no T-Pose!).\n" +
                      "Later you can also add Mixamo FBX clips (Fast Run, Jump, Running Slide with 'In Place') into Assets/Characters/ for mocap animations."
                    : "\n\nFull Mixamo mocap animations wired!";

                EditorUtility.DisplayDialog(
                    "Character Applied!",
                    $"Realistic character '{_characterPrefab.name}' has been applied to Player!\n" +
                    "URP textures & materials were extracted and bound automatically (skin, clothes, eyelashes, eye specular).\n\n" +
                    $"Animator Controller saved to:\n{ControllerPath}" +
                    animInfo,
                    "Awesome!"
                );
            }
        }

        private void AutoDetectFromCharactersFolder()
        {
            if (!AssetDatabase.IsValidFolder(CharactersDir))
                return;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { CharactersDir });
            GameObject fallbackChar = null;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileNameLower = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null)
                    continue;

                bool isAnimName = false;
                if (fileNameLower.Contains("idle"))
                {
                    if (_idleAnimAsset == null) _idleAnimAsset = model;
                    isAnimName = true;
                }
                else if (fileNameLower.Contains("run") || fileNameLower.Contains("sprint"))
                {
                    if (fileNameLower.Contains("slide"))
                    {
                        if (_slideAnimAsset == null) _slideAnimAsset = model;
                    }
                    else
                    {
                        if (_runAnimAsset == null) _runAnimAsset = model;
                    }
                    isAnimName = true;
                }
                else if (fileNameLower.Contains("jump"))
                {
                    if (_jumpAnimAsset == null) _jumpAnimAsset = model;
                    isAnimName = true;
                }
                else if (fileNameLower.Contains("slide"))
                {
                    if (_slideAnimAsset == null) _slideAnimAsset = model;
                    isAnimName = true;
                }
                else if (fileNameLower.Contains("fall") || fileNameLower.Contains("death") || fileNameLower.Contains("stumble") || fileNameLower.Contains("crash"))
                {
                    if (_crashAnimAsset == null) _crashAnimAsset = model;
                    isAnimName = true;
                }

                // Prefer a mesh-bearing FBX that isn't purely named after an animation clip
                if (!isAnimName && model.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                {
                    if (_characterPrefab == null)
                    {
                        _characterPrefab = model;
                    }
                }
                else if (fallbackChar == null && model.GetComponentInChildren<Renderer>(true) != null)
                {
                    fallbackChar = model;
                }
            }

            if (_characterPrefab == null && fallbackChar != null)
            {
                _characterPrefab = fallbackChar;
            }

            Repaint();
        }

        private static void ExtractAndConvertCharacterMaterialsForURP(GameObject modelAsset)
        {
            string fbxPath = AssetDatabase.GetAssetPath(modelAsset);
            if (string.IsNullOrEmpty(fbxPath))
                return;

            string fbxDir = Path.GetDirectoryName(fbxPath)?.Replace("\\", "/") ?? CharactersDir;
            string texDir = $"{fbxDir}/Textures";
            string matDir = $"{fbxDir}/Materials";
            EnsureFolder(texDir);
            EnsureFolder(matDir);

            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                try
                {
                    importer.ExtractTextures(texDir);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[Sigiriya Asset Swapper] ExtractTextures skipped: {ex.Message}");
                }
            }

            // Extract embedded materials from FBX so they can be upgraded to URP/Lit
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            bool extractedAny = false;
            foreach (Object sub in subAssets)
            {
                if (sub is Material embeddedMat)
                {
                    string safeName = embeddedMat.name.Replace("/", "_").Replace("\\", "_");
                    string targetMatPath = $"{matDir}/{safeName}.mat";
                    if (!File.Exists(targetMatPath))
                    {
                        string err = AssetDatabase.ExtractAsset(embeddedMat, targetMatPath);
                        if (string.IsNullOrEmpty(err))
                        {
                            extractedAny = true;
                        }
                    }
                }
            }

            if (extractedAny)
            {
                AssetDatabase.WriteImportSettingsIfDirty(fbxPath);
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.Refresh();

            // First, ensure any *normal* or *NM* textures inside texDir are properly imported as NormalMap!
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            Texture2D bodyDiff = null, bodyNorm = null;
            Texture2D clothDiff = null, clothNorm = null;
            Texture2D lashDiff = null;

            foreach (string tg in texGuids)
            {
                string tPath = AssetDatabase.GUIDToAssetPath(tg);
                string tName = Path.GetFileNameWithoutExtension(tPath).ToLowerInvariant();
                bool isNormalFile = tName.Contains("normal") || tName.EndsWith("_nm") || tName.Contains("stdnm");

                if (isNormalFile)
                {
                    TextureImporter ti = AssetImporter.GetAtPath(tPath) as TextureImporter;
                    if (ti != null && (ti.textureType != TextureImporterType.NormalMap || ti.sRGBTexture))
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.sRGBTexture = false;
                        ti.SaveAndReimport();
                    }
                }

                Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
                if (loaded == null) continue;

                if (tName.Contains("eyelash") || tName.Contains("lash"))
                    lashDiff = loaded;
                else if (tName.Contains("body") || tName.Contains("skin") || tName.Contains("stdnm"))
                {
                    if (isNormalFile) bodyNorm = loaded;
                    else bodyDiff = loaded;
                }
                else if (tName.Contains("cloth") || tName.Contains("erika") || tName.Contains("akai") || tName.Contains("armor"))
                {
                    if (isNormalFile) clothNorm = loaded;
                    else clothDiff = loaded;
                }
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                return;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { matDir });
            foreach (string guid in matGuids)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                    continue;

                string mName = mat.name.ToLowerInvariant();

                // Preserve existing textures if present
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                if (mainTex == null && mat.HasProperty("_BaseMap")) mainTex = mat.GetTexture("_BaseMap");
                Texture normalTex = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;

                bool isEyeSpec = mName.Contains("eyespec") || mName.Contains("cornea");
                bool isCutout = mName.Contains("eyelash") || mName.Contains("lash") || mName.Contains("hair");
                bool isBody = mName.Contains("body") || mName.Contains("skin") || mName.Contains("face");

                // Smart fallback binding when Unity 6 leaves _BaseMap / _BumpMap empty!
                if (isCutout && mainTex == null && lashDiff != null)
                {
                    mainTex = lashDiff;
                }
                else if (isBody)
                {
                    if (mainTex == null && bodyDiff != null) mainTex = bodyDiff;
                    if (normalTex == null && bodyNorm != null) normalTex = bodyNorm;
                }
                else if (!isEyeSpec)
                {
                    if (mainTex == null && clothDiff != null) mainTex = clothDiff;
                    if (normalTex == null && clothNorm != null) normalTex = clothNorm;
                }

                if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                }

                if (isEyeSpec)
                {
                    // Realistic wet transparent glossy eye cornea highlight (no solid white eyeballs!)
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                    if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.16f));
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.96f);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.1f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                    EditorUtility.SetDirty(mat);
                    continue;
                }

                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", isBody ? 0.0f : 0.08f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", isBody ? 0.36f : (isCutout ? 0.2f : 0.42f));

                if (normalTex != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetFloat("_BumpScale", isBody ? 0.85f : 1.0f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (isCutout && mat.HasProperty("_AlphaClip"))
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.35f);
                    if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided eyelashes
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = 2450;
                }

                EditorUtility.SetDirty(mat);
            }

            AssetDatabase.SaveAssets();
        }

        private AnimatorController BuildRunnerAnimatorController(
            AnimationClip idleClip,
            AnimationClip runClip,
            AnimationClip jumpClip,
            AnimationClip slideClip,
            AnimationClip crashClip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("RunSpeed", AnimatorControllerParameterType.Float);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip;
            runState.speedParameterActive = true;
            runState.speedParameter = "RunSpeed";

            AnimatorState jumpState = sm.AddState("Jump");
            jumpState.motion = jumpClip != null ? jumpClip : runClip;

            AnimatorState slideState = sm.AddState("Slide");
            slideState.motion = slideClip != null ? slideClip : runClip;

            AnimatorState crashState = sm.AddState("Crash");
            crashState.motion = crashClip != null ? crashClip : idleClip;

            // Idle <-> Run
            AddBoolTransition(idleState, runState, "IsRunning", true, 0.12f);
            AddBoolTransition(runState, idleState, "IsRunning", false, 0.12f);

            // Run <-> Jump
            AddBoolTransition(runState, jumpState, "IsGrounded", false, 0.08f);
            AddBoolTransition(jumpState, runState, "IsGrounded", true, 0.10f);

            // Run <-> Slide
            AddBoolTransition(runState, slideState, "IsSliding", true, 0.08f);
            AddBoolTransition(slideState, runState, "IsSliding", false, 0.10f);

            // Jump -> Slide (fast-fall into slide)
            AddBoolTransition(jumpState, slideState, "IsSliding", true, 0.08f);

            // Any -> Crash
            AnimatorStateTransition toCrash = sm.AddAnyStateTransition(crashState);
            toCrash.hasExitTime = false;
            toCrash.duration = 0.08f;
            toCrash.canTransitionToSelf = false;
            toCrash.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value, float duration)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }

        private static void EnsureHumanoidRig(GameObject modelAsset)
        {
            string path = AssetDatabase.GetAssetPath(modelAsset);
            if (string.IsNullOrEmpty(path))
                return;

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.SaveAndReimport();
            }
        }

        private static AnimationClip ExtractClip(Object asset, bool loop)
        {
            if (asset == null)
                return null;

            string path = AssetDatabase.GetAssetPath(asset);
            if (!string.IsNullOrEmpty(path))
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    bool changed = false;
                    if (importer.animationType != ModelImporterAnimationType.Human)
                    {
                        importer.animationType = ModelImporterAnimationType.Human;
                        changed = true;
                    }

                    ModelImporterClipAnimation[] clips = importer.clipAnimations;
                    if (clips == null || clips.Length == 0)
                    {
                        clips = importer.defaultClipAnimations;
                    }

                    if (clips != null && clips.Length > 0 && clips[0].loopTime != loop)
                    {
                        clips[0].loopTime = loop;
                        importer.clipAnimations = clips;
                        changed = true;
                    }

                    if (changed)
                    {
                        importer.SaveAndReimport();
                    }
                }
            }

            if (asset is AnimationClip directClip)
                return directClip;

            if (!string.IsNullOrEmpty(path))
            {
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                return subAssets
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            }

            return null;
        }

        private static void SwapSimpleObstacleVisual(string prefabPath, GameObject replacement, Vector3 targetSize)
        {
            if (!File.Exists(prefabPath))
            {
                EditorUtility.DisplayDialog("Prefab Missing", $"Could not find {prefabPath}. Run 'Build Complete Prototype Scene' first.", "OK");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(replacement, root.transform);
            if (vis == null) vis = Instantiate(replacement, root.transform);
            vis.name = "CustomVisual";
            StripColliders(vis);
            FitObjectInsideBounds(vis, targetSize);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Sigiriya Asset Swapper] Updated visual inside {prefabPath}");
        }

        private static void SwapHighArchVisual(string prefabPath, GameObject replacement)
        {
            if (!File.Exists(prefabPath))
            {
                EditorUtility.DisplayDialog("Prefab Missing", $"Could not find {prefabPath}. Run 'Build Complete Prototype Scene' first.", "OK");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                // Keep OverheadLintel trigger collider alive; hide only its mesh renderer
                if (child.name == "OverheadLintel")
                {
                    Renderer r = child.GetComponent<Renderer>();
                    if (r != null) r.enabled = false;
                    continue;
                }
                DestroyImmediate(child.gameObject);
            }

            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(replacement, root.transform);
            if (vis == null) vis = Instantiate(replacement, root.transform);
            vis.name = "CustomArchVisual";
            StripColliders(vis);
            FitObjectInsideBounds(vis, new Vector3(3.1f, 3.2f, 0.9f));

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Sigiriya Asset Swapper] Updated arch visual inside {prefabPath} (upper slide trigger preserved).");
        }

        private static void SwapCoinVisual(string prefabPath, GameObject replacement)
        {
            if (!File.Exists(prefabPath))
            {
                EditorUtility.DisplayDialog("Prefab Missing", $"Could not find {prefabPath}. Run 'Build Complete Prototype Scene' first.", "OK");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(replacement, root.transform);
            if (vis == null) vis = Instantiate(replacement, root.transform);
            vis.name = "CustomCoinVisual";
            StripColliders(vis);
            FitObjectInsideBounds(vis, new Vector3(0.8f, 0.8f, 0.8f));

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Sigiriya Asset Swapper] Updated coin visual inside {prefabPath}");
        }

        private static void SwapTrackTrees(string prefabPath, GameObject replacementTree)
        {
            if (!File.Exists(prefabPath))
            {
                EditorUtility.DisplayDialog("Prefab Missing", $"Could not find {prefabPath}. Run 'Build Complete Prototype Scene' first.", "OK");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            int replaced = 0;

            foreach (Transform t in children)
            {
                if (t == null || t == root.transform)
                    continue;
                if (t.name != "TropicalPalm")
                    continue;

                Vector3 pos = t.localPosition;
                Quaternion rot = t.localRotation;
                Transform parent = t.parent;

                DestroyImmediate(t.gameObject);

                GameObject newTree = (GameObject)PrefabUtility.InstantiatePrefab(replacementTree, parent);
                if (newTree == null) newTree = Instantiate(replacementTree, parent);
                newTree.name = "TropicalPalm";
                newTree.transform.localPosition = pos;
                newTree.transform.localRotation = rot;
                StripColliders(newTree);
                replaced++;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Sigiriya Asset Swapper] Replaced {replaced} trees inside {prefabPath}");
        }

        private static void StripColliders(GameObject go)
        {
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
            {
                DestroyImmediate(col);
            }
        }

        private static void FitObjectHeightAndGround(GameObject go, float targetHeight)
        {
            if (!TryGetCombinedBounds(go, out Bounds b) || b.size.y < 0.001f)
                return;

            float scale = targetHeight / b.size.y;
            go.transform.localScale *= scale;

            if (TryGetCombinedBounds(go, out Bounds scaledBounds))
            {
                float bottomOffset = scaledBounds.min.y - go.transform.parent.position.y;
                go.transform.localPosition -= new Vector3(0f, bottomOffset, 0f);
            }
        }

        private static void FitObjectInsideBounds(GameObject go, Vector3 targetSize)
        {
            if (!TryGetCombinedBounds(go, out Bounds b))
                return;

            float sx = b.size.x > 0.001f ? targetSize.x / b.size.x : 1f;
            float sy = b.size.y > 0.001f ? targetSize.y / b.size.y : 1f;
            float sz = b.size.z > 0.001f ? targetSize.z / b.size.z : 1f;
            float uniformScale = Mathf.Min(sx, Mathf.Min(sy, sz));
            go.transform.localScale *= uniformScale;

            if (TryGetCombinedBounds(go, out Bounds scaledBounds))
            {
                Vector3 parentPos = go.transform.parent != null ? go.transform.parent.position : Vector3.zero;
                Vector3 offset = new Vector3(
                    scaledBounds.center.x - parentPos.x,
                    scaledBounds.min.y - parentPos.y,
                    scaledBounds.center.z - parentPos.z
                );
                go.transform.localPosition -= offset;
            }
        }

        private static bool TryGetCombinedBounds(GameObject go, out Bounds bounds)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = new Bounds();
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return true;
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
