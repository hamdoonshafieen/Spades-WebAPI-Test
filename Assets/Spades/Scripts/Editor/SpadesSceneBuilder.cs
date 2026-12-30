using System.IO;
using Spades.Core;
using Spades.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Spades.Editor
{
    // Applies to both the Build Profiles window and scripted Android builds.
    internal sealed class AndroidClockCheck : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android && Time.timeScale != 1f)
                throw new UnityEditor.Build.BuildFailedException(
                    $"Android build stopped at time scale {Time.timeScale}. Set Project Settings > Time > Time Scale to 1.");
        }
    }

    /// <summary>
    /// Wires the authored UI Toolkit document and game services into the demo scene.
    /// Run via Tools -> Spades -> Build Demo Scene.
    /// </summary>
    public sealed class SpadesSceneBuilder
    {
        private const string ArtDir = "Assets/Spades/Art/UI";
        private const string AudioDir = "Assets/Spades/Audio";
        private const string LibraryPath = "Assets/Spades/Art/CardSpriteLibrary.asset";
        private const string ScenePath = "Assets/Spades/Scenes/Spades.unity";

        private const string UiDir = "Assets/Spades/UI";

        [MenuItem("Tools/Spades/Build Demo Scene")]
        public static void BuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            new SpadesSceneBuilder().Build();
        }

        public static void BuildAndroid() => BuildAndroidPlayer(false);

        public static void BuildAndroidBundle() => BuildAndroidPlayer(true);

        private static void BuildAndroidPlayer(bool bundle)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new System.InvalidOperationException("Launch Unity with -buildTarget Android.");

            // Keep any Inspector configuration on an existing demo scene.
            if (!File.Exists(ScenePath)) BuildAll();
            ValidateRendering();
            Directory.CreateDirectory("Builds");
            bool previousBundleSetting = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = bundle ? "Builds/Spades.aab" : "Builds/Spades.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.StrictMode | BuildOptions.CompressWithLz4HC
                });
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new System.InvalidOperationException($"Android build failed with {report.summary.totalErrors} errors.");
                Debug.Log($"Android build size: {report.summary.totalSize:N0} bytes");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundleSetting;
            }
        }

        private void Build()
        {
            Directory.CreateDirectory("Assets/Spades/Scenes");
            AssetDatabase.Refresh();

            ConfigureSprites();
            CardSpriteLibrary library = CreateOrUpdateSpriteLibrary();
            AssetDatabase.SaveAssets();
            BuildScene(library);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var savedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(savedScene);
            Debug.Log("[SpadesSceneBuilder] Successfully built CardSpriteLibrary, UI Toolkit document, and Spades.unity!");
        }

        private void ConfigureSprites()
        {
            string[] names =
            {
                "table_felt.png", "card_front.png", "card_back.png", "panel_rounded.png",
                "suit_clubs.png", "suit_diamonds.png", "suit_hearts.png", "suit_spades.png"
            };

            foreach (string name in names)
            {
                string path = $"{ArtDir}/{name}";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.InvalidOperationException($"Missing texture importer for {path}.");

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 512;

                if (name == "panel_rounded.png")
                {
                    importer.spriteBorder = new Vector4(22, 22, 22, 22);
                }

                importer.SaveAndReimport();
            }
        }

        private Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new System.InvalidOperationException($"Missing required sprite at {path}.");
            return sprite;
        }

        private AudioClip LoadAudio(string name)
        {
            string path = $"{AudioDir}/{name}";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new System.InvalidOperationException($"Missing required audio clip at {path}.");
            return clip;
        }

        private CardSpriteLibrary CreateOrUpdateSpriteLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<CardSpriteLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<CardSpriteLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.Catalog = AssetDatabase.LoadAssetAtPath<CardSkinCatalog>("Assets/Spades/Art/Decks/Catalog.asset");
            lib.Catalog.Validate();
            lib.ClubsIcon = LoadSprite($"{ArtDir}/suit_clubs.png");
            lib.DiamondsIcon = LoadSprite($"{ArtDir}/suit_diamonds.png");
            lib.HeartsIcon = LoadSprite($"{ArtDir}/suit_hearts.png");
            lib.SpadesIcon = LoadSprite($"{ArtDir}/suit_spades.png");
            EditorUtility.SetDirty(lib);
            return lib;
        }

        internal static void ConfigureCamera(Camera camera)
        {
            camera.allowHDR = false;
            camera.allowMSAA = false;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
        }

        [MenuItem("Tools/Spades/Validate Rendering")]
        public static void ValidateRendering()
        {
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (!pipeline || GraphicsSettings.currentRenderPipeline != pipeline ||
                pipeline.rendererDataList.Length == 0 || !(pipeline.rendererDataList[0] is UniversalRendererData))
                throw new System.InvalidOperationException("Expected the Spades URP asset and forward renderer.");

            Debug.Log("Spades URP renderer validated.");
        }

        public static void ValidateScene(Scene scene)
        {
            ValidateRendering();
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var controller in root.GetComponentsInChildren<SpadesGameController>(true))
            {
                count++;
                using var fields = new SerializedObject(controller);
                foreach (string field in new[] { "_document", "_classic", "_quick", "_cardSprites", "_audio", "_apiClient" })
                    if (!fields.FindProperty(field).objectReferenceValue)
                        throw new System.InvalidOperationException($"Missing controller reference {field}.");
                var library = (CardSpriteLibrary)fields.FindProperty("_cardSprites").objectReferenceValue;
                library.Catalog.Validate();
                var doc = (UIDocument)fields.FindProperty("_document").objectReferenceValue;
                if (!doc.panelSettings || !doc.visualTreeAsset || !doc.panelSettings.themeStyleSheet)
                    throw new System.InvalidOperationException("Missing panel settings, theme or visual tree.");
                var tree = doc.visualTreeAsset.CloneTree();
                foreach (var name in new[]{"Home","Table","Shop","Profiles","Lobby","Rankings","Bid","Leave","Results","Scores"})
                    if (tree.Q(name)==null) throw new System.InvalidOperationException($"Missing screen {name}.");
                if (tree.Query(className:"deckTile").ToList().Count!=CosmeticsWallet.DeckCount)
                    throw new System.InvalidOperationException("Deck tiles must match the catalog.");
                if (tree.Query(className:"slot").ToList().Count!=18)
                    throw new System.InvalidOperationException("Expected 18 reusable UI Toolkit card slots.");
            }
            if (count != 1) throw new System.InvalidOperationException("Expected one game controller.");
        }

        public static void AssignDocument(SpadesGameController controller)
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>($"{UiDir}/PanelSettings.asset");
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.referenceResolution = new Vector2Int(1080,1920);
                settings.screenMatchMode = PanelScreenMatchMode.Expand;
                settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{UiDir}/Spades.tss");
                AssetDatabase.CreateAsset(settings,$"{UiDir}/PanelSettings.asset");
            }
            var doc = new GameObject("Spades UI",typeof(UIDocument)).GetComponent<UIDocument>();
            doc.panelSettings = settings;
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UiDir}/Spades.uxml");
            using var fields = new SerializedObject(controller);
            fields.FindProperty("_document").objectReferenceValue = doc;
            fields.ApplyModifiedPropertiesWithoutUndo();
            ValidateScene(controller.gameObject.scene);
        }

        private void BuildScene(CardSpriteLibrary library)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.12f, 0.09f, 1f);
            cam.orthographic = true;
            ConfigureCamera(cam);

            // Services object
            var servicesGo = new GameObject("SpadesServices", typeof(AudioSource), typeof(SpadesAudio), typeof(SpadesApiClient), typeof(SpadesGameController));
            var audio = servicesGo.GetComponent<SpadesAudio>();
            var audioSo = new SerializedObject(audio);
            audioSo.FindProperty("_source").objectReferenceValue = servicesGo.GetComponent<AudioSource>();
            audioSo.FindProperty("_cardDeal").objectReferenceValue = LoadAudio("card_deal.wav");
            audioSo.FindProperty("_cardPlay").objectReferenceValue = LoadAudio("card_play.wav");
            audioSo.FindProperty("_cardPlayLight").objectReferenceValue = LoadAudio("card_play_light.wav");
            audioSo.FindProperty("_cardPlayLow").objectReferenceValue = LoadAudio("card_play_low.wav");
            audioSo.FindProperty("_cardCollect").objectReferenceValue = LoadAudio("card_collect.wav");
            audioSo.FindProperty("_trickWin").objectReferenceValue = LoadAudio("trick_win.wav");
            audioSo.FindProperty("_bidSelect").objectReferenceValue = LoadAudio("bid_select.wav");
            audioSo.FindProperty("_uiTap").objectReferenceValue = LoadAudio("ui_tap.wav");
            audioSo.FindProperty("_spadesBroken").objectReferenceValue = LoadAudio("spades_broken.wav");
            audioSo.FindProperty("_matchWin").objectReferenceValue = LoadAudio("match_win.wav");
            audioSo.FindProperty("_matchLose").objectReferenceValue = LoadAudio("match_lose.wav");
            audioSo.FindProperty("_illegalTap").objectReferenceValue = LoadAudio("illegal_tap.wav");
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            var apiClient = servicesGo.GetComponent<SpadesApiClient>();
            apiClient.SetBaseUrl("https://spades-leaderboard-api.hamdoon-dev.workers.dev");

            // ---------- MENU PANEL ----------
            var controller = servicesGo.GetComponent<SpadesGameController>();
            var cso = new SerializedObject(controller);
            cso.FindProperty("_audio").objectReferenceValue = audio;
            cso.FindProperty("_apiClient").objectReferenceValue = apiClient;
            cso.FindProperty("_cardSprites").objectReferenceValue = library;
            cso.FindProperty("_classic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameModeConfig>("Assets/Spades/Configs/Classic.asset");
            cso.FindProperty("_quick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameModeConfig>("Assets/Spades/Configs/Quick.asset");
            cso.ApplyModifiedPropertiesWithoutUndo();
            AssignDocument(controller);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.IO.IOException($"Could not save {ScenePath}.");
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(entry => entry.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

    }
}
