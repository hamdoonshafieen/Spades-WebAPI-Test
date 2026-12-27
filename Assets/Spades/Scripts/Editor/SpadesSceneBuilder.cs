using System.IO;
using Spades.Core;
using Spades.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Spades.Editor
{
    /// <summary>
    /// Builds all Spades assets, prefabs, and the portrait uGUI scene with explicit Inspector references.
    /// Run via Tools -> Spades -> Build Demo Scene.
    /// </summary>
    public sealed partial class SpadesSceneBuilder
    {
        private const string ArtDir = "Assets/Spades/Art/UI";
        private const string AudioDir = "Assets/Spades/Audio";
        private const string PrefabPath = "Assets/Spades/Prefabs/CardView.prefab";
        private const string LibraryPath = "Assets/Spades/Art/CardSpriteLibrary.asset";
        private const string ScenePath = "Assets/Spades/Scenes/Spades.unity";

        private static readonly Color GoldAccent = new Color(1f, 0.81f, 0.47f, 1f);
        private static readonly Color PanelDark = new Color(0.035f, 0.085f, 0.15f, 0.98f);
        private static readonly Color PanelElevated = new Color(0.055f, 0.14f, 0.21f, 0.99f);
        private static readonly Color ButtonPrimary = new Color(1f, 0.78f, 0.39f, 1f);
        private static readonly Color ButtonSecondary = new Color(0.105f, 0.245f, 0.32f, 1f);
        private static readonly Color TextLight = new Color(1f, 0.975f, 0.91f, 1f);
        private static readonly Color TextMuted = new Color(0.69f, 0.84f, 0.86f, 1f);
        private static readonly Color TextDark = new Color(0.04f, 0.09f, 0.15f, 1f);

        private Font _defaultFont;
        private Sprite _panelSprite;
        private Sprite _feltSprite;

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
            Directory.CreateDirectory("Assets/Spades/Prefabs");
            Directory.CreateDirectory("Assets/Spades/Scenes");
            AssetDatabase.Refresh();

            ConfigureSprites();
            _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _panelSprite = LoadSprite($"{ArtDir}/panel_rounded.png");
            _feltSprite = LoadSprite($"{ArtDir}/table_felt.png");

            CardSpriteLibrary library = CreateOrUpdateSpriteLibrary();
            CreateOrUpdateCardPrefab(library);
            AssetDatabase.SaveAssets();
            BuildScene(library);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var savedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(savedScene);
            Debug.Log("[SpadesSceneBuilder] Successfully built CardSpriteLibrary, CardView.prefab, and Spades.unity!");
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

            lib.CardFront = LoadSprite($"{ArtDir}/card_front.png");
            lib.CardBack = LoadSprite($"{ArtDir}/card_back.png");
            lib.ClubsIcon = LoadSprite($"{ArtDir}/suit_clubs.png");
            lib.DiamondsIcon = LoadSprite($"{ArtDir}/suit_diamonds.png");
            lib.HeartsIcon = LoadSprite($"{ArtDir}/suit_hearts.png");
            lib.SpadesIcon = LoadSprite($"{ArtDir}/suit_spades.png");
            EditorUtility.SetDirty(lib);
            return lib;
        }

        private void CreateOrUpdateCardPrefab(CardSpriteLibrary library)
        {
            var root = new GameObject("CardView", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CardView));
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(148f, 208f);

            var bg = root.GetComponent<Image>();
            bg.sprite = library.CardFront;
            bg.raycastTarget = true;
            var shadow = root.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.01f, 0.025f, 0.05f, 0.38f);
            shadow.effectDistance = new Vector2(3f, -6f);

            var btn = root.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;

            // Front container
            var front = CreateRect("Front", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var cornerRank = CreateText("CornerRank", front, "A", 30, TextAnchor.UpperLeft, FontStyle.Bold, Color.black);
            SetRect(cornerRank.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(10f, -44f), new Vector2(0f, -6f));

            var cornerSuit = CreateImage("CornerSuit", front, library.SpadesIcon, Color.black);
            SetRect(cornerSuit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -74f), new Vector2(38f, -48f));
            cornerSuit.preserveAspect = true;
            cornerSuit.raycastTarget = false;

            var centerSuit = CreateImage("CenterSuit", front, library.SpadesIcon, Color.black);
            SetRect(centerSuit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34f, -42f), new Vector2(34f, 26f));
            centerSuit.preserveAspect = true;
            centerSuit.raycastTarget = false;

            var centerRank = CreateText("CenterRank", front, "", 28, TextAnchor.MiddleRight, FontStyle.Bold, Color.black);
            SetRect(centerRank.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(-10f, 44f));

            // Dim overlay for illegal cards
            var dim = CreateImage("DimOverlay", rt, library.CardFront, new Color(0.05f, 0.08f, 0.08f, 0.52f));
            SetRect(dim.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.raycastTarget = false;
            dim.gameObject.SetActive(false);

            var view = root.GetComponent<CardView>();
            var so = new SerializedObject(view);
            so.FindProperty("_rectTransform").objectReferenceValue = rt;
            so.FindProperty("_button").objectReferenceValue = btn;
            so.FindProperty("_backgroundImage").objectReferenceValue = bg;
            so.FindProperty("_frontRoot").objectReferenceValue = front.gameObject;
            so.FindProperty("_cornerRankText").objectReferenceValue = cornerRank;
            so.FindProperty("_cornerSuitImage").objectReferenceValue = cornerSuit;
            so.FindProperty("_centerSuitImage").objectReferenceValue = centerSuit;
            so.FindProperty("_centerRankText").objectReferenceValue = centerRank;
            so.FindProperty("_dimOverlay").objectReferenceValue = dim;
            so.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved) throw new IOException($"Could not save {PrefabPath}.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static CardView LoadCardPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || !prefab.TryGetComponent<CardView>(out var card) ||
                !EditorUtility.IsPersistent(card))
                throw new System.InvalidOperationException($"Expected a persistent CardView on the root of {PrefabPath}.");
            return card;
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

            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Spades/Art/Effects/StarOverlay.mat");
            if (!material || !material.shader || !material.shader.isSupported ||
                ShaderUtil.ShaderHasError(material.shader) || material.shader.name != "Spades/UI/Star Overlay")
                throw new System.InvalidOperationException("Star overlay shader is unavailable or has compiler errors.");
            Debug.Log("Spades URP renderer and star overlay validated.");
        }

        private static void ValidateScene(Scene scene)
        {
            ValidateRendering();
            var expected = LoadCardPrefab();
            int controllers = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var controller in root.GetComponentsInChildren<SpadesGameController>(true))
            {
                controllers++;
                using var fields = new SerializedObject(controller);
                foreach (string field in new[] { "_modeSummary", "_classic", "_quick", "_quickButton" })
                    if (fields.FindProperty(field).objectReferenceValue == null)
                        throw new System.InvalidOperationException($"Missing mode reference {field}.");
                if (fields.FindProperty("_menuCrest").objectReferenceValue == null)
                    throw new System.InvalidOperationException("Missing menu crest.");
                if (fields.FindProperty("_handProgress").objectReferenceValue == null)
                    throw new System.InvalidOperationException("Missing hand and trick counter.");
                var effects = fields.FindProperty("_effects").objectReferenceValue as TableEffects;
                if (effects == null || effects.gameObject.scene != scene || effects.raycastTarget ||
                    effects.material == null ||
                    effects.material.shader == null || effects.material.shader.name != "Spades/UI/Star Overlay")
                    throw new System.InvalidOperationException("Check the TableEffects reference, UI shader and raycast setting.");
            }
            if (controllers != 1)
                throw new System.InvalidOperationException($"Expected one SpadesGameController, found {controllers}.");
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var pool in root.GetComponentsInChildren<CardViewPool>(true))
            {
                using var serialized = new SerializedObject(pool);
                if (serialized.FindProperty("_cardPrefab").objectReferenceValue != expected)
                    throw new System.InvalidOperationException($"{scene.path}: {pool.name} must reference {PrefabPath}.");
                count++;
            }
            if (count != 1)
                throw new System.InvalidOperationException($"{scene.path}: expected one CardViewPool, found {count}.");
        }

        private static TableInlay AddInlay(RectTransform parent, bool menu, bool felt = false, bool crest = false)
        {
            var inlay = parent.gameObject.AddComponent<TableInlay>();
            inlay.raycastTarget = false;
            using var fields = new SerializedObject(inlay);
            fields.FindProperty("_crest").boolValue = crest;
            fields.FindProperty("_felt").boolValue = felt;
            fields.FindProperty("_menu").boolValue = menu;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return inlay;
        }

        private void BuildScene(CardSpriteLibrary library)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cardPrefab = LoadCardPrefab();

            // Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.12f, 0.09f, 1f);
            cam.orthographic = true;
            ConfigureCamera(cam);

            // EventSystem using New Input System UI Module (Rule #2)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Canvas
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var canvasRt = (RectTransform)canvasGo.transform;

            // Full-screen felt table background
            var felt = CreateImage("FeltBackground", canvasRt, _feltSprite, Color.white);
            SetRect(felt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            felt.raycastTarget = false;

            // Safe area root
            var safeArea = CreateRect("SafeArea", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            AddInlay(safeArea, false, true);

            // Pool root
            var poolRoot = CreateRect("CardPoolRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            poolRoot.gameObject.SetActive(false);

            // Services object
            var servicesGo = new GameObject("SpadesServices", typeof(AudioSource), typeof(SpadesAudio), typeof(CardViewPool), typeof(SpadesApiClient), typeof(SpadesGameController));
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

            var pool = servicesGo.GetComponent<CardViewPool>();
            var poolSo = new SerializedObject(pool);
            poolSo.FindProperty("_cardPrefab").objectReferenceValue = cardPrefab;
            poolSo.FindProperty("_poolRoot").objectReferenceValue = poolRoot;
            poolSo.FindProperty("_prewarmCount").intValue = 24;
            poolSo.ApplyModifiedPropertiesWithoutUndo();

            var apiClient = servicesGo.GetComponent<SpadesApiClient>();
            apiClient.SetBaseUrl("https://spades-leaderboard-api.hamdoon-dev.workers.dev");

            // ---------- MENU PANEL ----------
            var menuPanel = CreateRect("MenuPanel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddInlay(menuPanel, true);
            var menuCard = CreateRect("MenuCard", menuPanel, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            SetRect(menuCard, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-460f, -740f), new Vector2(460f, 740f));

            Vector2 middle = Vector2.one * 0.5f;
            var crest = CreateRect("MenuCrest", menuCard, middle, middle,
                new Vector2(-460f, 82f), new Vector2(460f, 1002f));
            AddInlay(crest, false, crest: true);
            var emblem = CreateImage("SpadeEmblem", crest, library.SpadesIcon, GoldAccent);
            emblem.raycastTarget = false;
            SetRect(emblem.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-69f, -69f), new Vector2(69f, 69f));
            emblem.preserveAspect = true;

            var title = CreateText("Title", menuCard, "SPADES", 118, TextAnchor.MiddleCenter, FontStyle.Bold, TextLight);
            SetRect(title.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-422f, 141f), new Vector2(422f, 281f));

            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.015f, 0.045f, 0.1f, 0.9f);
            titleShadow.effectDistance = new Vector2(0, -8);
            var subtitle = CreateText("Subtitle", menuCard, "CLASSIC TO 250   /   QUICK IN 7 TRICKS", 30, TextAnchor.MiddleCenter, FontStyle.Normal, TextMuted);
            SetRect(subtitle.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-410f, 68f), new Vector2(410f, 130f));

            var playBtn = CreateButton("PlayButton", menuCard, "CLASSIC SPADES", ButtonPrimary, TextDark, 40);
            SetRect((RectTransform)playBtn.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-364f, -279f), new Vector2(364f, -157f));

            var quickBtn = CreateButton("QuickButton", menuCard, "QUICK SPADES", ButtonSecondary, TextLight, 28);
            SetRect((RectTransform)quickBtn.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-364f, -413f), new Vector2(-12f, -311f));

            var lbBtn = CreateButton("LeaderboardButton", menuCard, "LEADERBOARD", ButtonSecondary, TextLight, 28);
            SetRect((RectTransform)lbBtn.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(12f, -413f), new Vector2(364f, -311f));

            var namePanel = CreatePanel("LeaderboardName", menuCard, PanelElevated);
            SetRect(namePanel, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-222f, -128f), new Vector2(364f, -28f));
            var nameLabel = CreateText("Label", namePanel, "Name", 24, TextAnchor.MiddleLeft, FontStyle.Bold, GoldAccent);
            SetRect(nameLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 0f), new Vector2(-430f, 0f));
            var nameText = CreateText("Value", namePanel, "", 26, TextAnchor.MiddleLeft, FontStyle.Normal, TextLight);
            SetRect(nameText.rectTransform, Vector2.zero, Vector2.one, new Vector2(120f, 0f), new Vector2(-16f, 0f));
            nameText.supportRichText = false;
            var nameInput = namePanel.gameObject.AddComponent<InputField>();
            nameInput.textComponent = nameText;
            nameInput.targetGraphic = namePanel.GetComponent<Image>();
            nameInput.characterLimit = 20;
            var placeholder = CreateText("Placeholder", namePanel, "2–20 characters", 24, TextAnchor.MiddleLeft, FontStyle.Italic, TextMuted);
            SetRect(placeholder.rectTransform, Vector2.zero, Vector2.one, new Vector2(120f, 0f), new Vector2(-16f, 0f));
            nameInput.placeholder = placeholder;

            var menuMuteBtn = CreateButton("MenuMuteButton", menuCard, "SOUND: ON", ButtonSecondary, TextMuted, 24);
            SetRect((RectTransform)menuMuteBtn.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-167f, -551f), new Vector2(167f, -465f));
            var menuMuteLabel = menuMuteBtn.GetComponentInChildren<Text>();

            var preview = CreatePortrait(menuCard, new Vector2(-306, -62), 112, interactive: true);
            ProfileLabel(menuCard, "CHANGE", -132, 20, -306, 140);
            var profileOverlay = CreateRect("ProfilePicker", menuPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var profiles = profileOverlay.gameObject.AddComponent<ProfilePicker>();
            profiles.color = new Color(.025f, .075f, .14f, .99f);
            var grid = CreatePortrait(profileOverlay, Vector2.zero, 888, grid: true);
            ProfileLabel(profileOverlay, "CHOOSE YOUR PORTRAIT", 536, 48);
            ProfileLabel(profileOverlay, "Tap a portrait to save   /   Tap outside to cancel", -520, 28);
            var profileData = new SerializedObject(profiles);
            profileData.FindProperty("_preview").objectReferenceValue = preview;
            profileData.FindProperty("_grid").objectReferenceValue = grid;
            profileData.ApplyModifiedPropertiesWithoutUndo();
            profileOverlay.gameObject.SetActive(false);

            // ---------- TABLE PANEL ----------
            var tablePanel = CreateRect("TablePanel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top HUD bar
            var hudBar = CreatePanel("TopHudBar", tablePanel, PanelDark);
            SetRect(hudBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -162f), new Vector2(-18f, -16f));

            var teamScoreText = CreateText("TeamScore", hudBar, "US", 26, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            var oppScoreText = CreateText("OppScore", hudBar, "THEM", 26, TextAnchor.MiddleCenter, FontStyle.Bold, TextLight);
            var handProgress = CreateText("HandProgress", hudBar, "HAND 1", 22, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            var left = new Vector2(0, 0.5f);
            SetRect(teamScoreText.rectTransform, left, left, new Vector2(8, -58), new Vector2(224, 58));
            SetRect(oppScoreText.rectTransform, left, left, new Vector2(230, -58), new Vector2(452, 58));
            SetRect(handProgress.rectTransform, left, left, new Vector2(454, -55), new Vector2(636, 55));

            var scoreBtn = CreateButton("ScoreboardButton", hudBar, "SCORES", ButtonSecondary, TextLight, 20);
            SetRect((RectTransform)scoreBtn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-396f, -32f), new Vector2(-268f, 32f));

            var tableMuteBtn = CreateButton("TableMuteButton", hudBar, "SOUND: ON", ButtonSecondary, TextLight, 18);
            SetRect((RectTransform)tableMuteBtn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-258f, -32f), new Vector2(-130f, 32f));
            var tableMuteLabel = tableMuteBtn.GetComponentInChildren<Text>();

            var backBtn = CreateButton("MenuButton", hudBar, "MENU", ButtonSecondary, TextLight, 20);
            SetRect((RectTransform)backBtn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-120f, -32f), new Vector2(-14f, 32f));

            // Center table area
            var centerArea = CreateRect("CenterArea", tablePanel, new Vector2(0f, 0.24f), new Vector2(1f, 0.90f), Vector2.zero, Vector2.zero);

            var tableInlay = AddInlay(centerArea, false);
            var trickContainer = CreateRect("TrickContainer", centerArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, -200f), new Vector2(220f, 200f));
            var deckOrigin = CreateRect("DeckOrigin", centerArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var spadesBrokenText = CreateText("SpadesBroken", centerArea, "SPADES BROKEN", 26, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(spadesBrokenText.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-200f, 248f), new Vector2(200f, 302f));
            spadesBrokenText.gameObject.SetActive(false);

            var timerText = CreateText("TurnTimer", centerArea, "20s", 26, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(timerText.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-62f, -447f), new Vector2(62f, -399f));
            timerText.gameObject.SetActive(false);

            var statusBanner = CreateText("StatusBanner", centerArea, "Welcome to Spades", 32, TextAnchor.MiddleCenter, FontStyle.Bold, TextLight);
            SetRect(statusBanner.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-485f, -564f), new Vector2(485f, -498f));

            // 4 Seat Badges + Origins
            var seatOrigins = new RectTransform[4];
            var seatBadges = new SeatBadgeView[4];
            Vector2[] badgeAnchors =
            {
                new Vector2(0f, -340f),     // South (You)
                new Vector2(-360f, 40f),    // West
                new Vector2(0f, 380f),      // North (Partner)
                new Vector2(360f, 40f)      // East
            };
            Vector2[] originPos =
            {
                new Vector2(0f, -380f),
                new Vector2(-380f, 10f),
                new Vector2(0f, 390f),
                new Vector2(380f, 10f)
            };

            for (int i = 0; i < 4; i++)
            {
                seatOrigins[i] = CreateRect($"SeatOrigin_{i}", centerArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), originPos[i], originPos[i]);
                seatBadges[i] = CreateSeatBadge(centerArea, i, badgeAnchors[i]);
            }

            // Hand container (bottom)
            var handContainer = CreateRect("HandContainer", tablePanel, new Vector2(0f, 0.04f), new Vector2(1f, 0.25f), new Vector2(18f, 0f), new Vector2(-18f, 0f));

            // Preset Emote bar (4 buttons above hand)
            var emoteBar = CreateRect("EmoteBar", tablePanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-330f, 20f), new Vector2(330f, 76f));
            var emoteBtns = new Button[4];
            string[] emoteLabels = { "GL!", "Nice!", "Oops!", "GG!" };
            for (int i = 0; i < 4; i++)
            {
                float x = -291f + i * 194f;
                emoteBtns[i] = CreateButton($"Emote_{i}", emoteBar, emoteLabels[i], ButtonSecondary, TextLight, 20);
                SetRect((RectTransform)emoteBtns[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 89f, -37f), new Vector2(x + 89f, 37f));
            }

            // ---------- OVERLAY MODALS ----------
            var bidPicker = CreateBidPicker(safeArea);
            var scoreboard = CreateScoreboard(safeArea);
            var resultView = CreateResultView(safeArea);
            var leaderboard = CreateLeaderboard(safeArea, apiClient);

            var overlay = CreateRect("TableEffects", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var effects = overlay.gameObject.AddComponent<TableEffects>();
            effects.raycastTarget = false;
            const string materialPath = "Assets/Spades/Art/Effects/StarOverlay.mat";
            var starMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (starMaterial == null || starMaterial.shader == null)
                throw new FileNotFoundException("Missing star overlay material or shader", materialPath);
            effects.material = starMaterial;
            tablePanel.gameObject.SetActive(false);

            // Wire SpadesGameController
            var controller = servicesGo.GetComponent<SpadesGameController>();
            var cso = new SerializedObject(controller);
            CreateLeaveDialog(safeArea, cso);
            cso.FindProperty("_effects").objectReferenceValue = effects;
            cso.FindProperty("_cardSprites").objectReferenceValue = library;
            cso.FindProperty("_cardPool").objectReferenceValue = pool;
            cso.FindProperty("_audio").objectReferenceValue = audio;
            cso.FindProperty("_apiClient").objectReferenceValue = apiClient;

            cso.FindProperty("_menuCrest").objectReferenceValue = crest;
            cso.FindProperty("_profiles").objectReferenceValue = profiles;
            cso.FindProperty("_menuPanel").objectReferenceValue = menuPanel.gameObject;
            cso.FindProperty("_tablePanel").objectReferenceValue = tablePanel.gameObject;
            cso.FindProperty("_bidPicker").objectReferenceValue = bidPicker;
            cso.FindProperty("_scoreboard").objectReferenceValue = scoreboard;
            cso.FindProperty("_resultView").objectReferenceValue = resultView;
            cso.FindProperty("_leaderboard").objectReferenceValue = leaderboard;
            cso.FindProperty("_modeSummary").objectReferenceValue = subtitle;
            cso.FindProperty("_classic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameModeConfig>("Assets/Spades/Configs/Classic.asset");
            cso.FindProperty("_quick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameModeConfig>("Assets/Spades/Configs/Quick.asset");

            cso.FindProperty("_nameInput").objectReferenceValue = nameInput;
            cso.FindProperty("_playButton").objectReferenceValue = playBtn;
            cso.FindProperty("_quickButton").objectReferenceValue = quickBtn;
            cso.FindProperty("_leaderboardButton").objectReferenceValue = lbBtn;
            cso.FindProperty("_menuMuteButton").objectReferenceValue = menuMuteBtn;
            cso.FindProperty("_menuMuteLabel").objectReferenceValue = menuMuteLabel;

            cso.FindProperty("_handProgress").objectReferenceValue = handProgress;
            cso.FindProperty("_teamScoreText").objectReferenceValue = teamScoreText;
            cso.FindProperty("_oppScoreText").objectReferenceValue = oppScoreText;
            cso.FindProperty("_scoreTracks").objectReferenceValue = hudBar.GetComponent<TableSkin>();
            cso.FindProperty("_tableInlay").objectReferenceValue = tableInlay;
            cso.FindProperty("_statusBannerText").objectReferenceValue = statusBanner;
            cso.FindProperty("_spadesBrokenText").objectReferenceValue = spadesBrokenText;
            cso.FindProperty("_timerText").objectReferenceValue = timerText;
            cso.FindProperty("_scoreboardButton").objectReferenceValue = scoreBtn;
            cso.FindProperty("_tableMuteButton").objectReferenceValue = tableMuteBtn;
            cso.FindProperty("_tableMuteLabel").objectReferenceValue = tableMuteLabel;
            cso.FindProperty("_backToMenuButton").objectReferenceValue = backBtn;

            cso.FindProperty("_handContainer").objectReferenceValue = handContainer;
            cso.FindProperty("_trickContainer").objectReferenceValue = trickContainer;
            cso.FindProperty("_deckOrigin").objectReferenceValue = deckOrigin;

            SetObjectArray(cso.FindProperty("_emoteButtons"), emoteBtns);
            SetObjectArray(cso.FindProperty("_seatOrigins"), seatOrigins);
            SetObjectArray(cso.FindProperty("_seatBadges"), seatBadges);
            cso.ApplyModifiedPropertiesWithoutUndo();

            ValidateScene(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.IO.IOException($"Could not save {ScenePath}.");
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(entry => entry.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private RectTransform CreateRect(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private RectTransform CreateBackdrop(string name, RectTransform parent)
        {
            var img = CreateImage(name, parent, null, new Color(0.015f, 0.035f, 0.075f, name == "BidPicker" ? 0.29f : 0.76f));
            SetRect(img.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return img.rectTransform;
        }

        private RectTransform CreatePanel(string name, RectTransform parent, Color color)
        {
            var img = CreateImage(name, parent, _panelSprite, color);
            img.type = Image.Type.Sliced;
            if (name == "Panel" || name == "TopHudBar" || name == "LeaderboardName")
            {
                var style = name == "Panel" ? TableSkin.Style.Sheet :
                    name == "TopHudBar" ? TableSkin.Style.Hud : TableSkin.Style.Input;
                img.gameObject.AddComponent<TableSkin>().Configure(style);
            }
            return img.rectTransform;
        }

        private Image CreateImage(string name, RectTransform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private Text CreateText(string name, RectTransform parent, string text, int size, TextAnchor align, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _defaultFont;
            t.text = text;
            t.fontSize = size;
            if (name == "Body") t.lineSpacing = 1.42f;
            if (name == "History") t.lineSpacing = 1.22f;
            t.alignment = align;
            t.fontStyle = style;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateButton(string name, RectTransform parent, string label, Color bgColor, Color textColor, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _panelSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var style = name switch
            {
                "PlayButton" => TableSkin.Style.Play,
                "QuickButton" => TableSkin.Style.Quick,
                "LeaderboardButton" => TableSkin.Style.Trophy,
                _ => bgColor == ButtonPrimary ? TableSkin.Style.Primary : TableSkin.Style.Button
            };
            go.AddComponent<TableSkin>().Configure(style, btn);
            bool icon = style == TableSkin.Style.Quick || style == TableSkin.Style.Trophy;
            if (icon) fontSize = 26;
            if (name.StartsWith("Bid_")) fontSize = 34;
            if (name.StartsWith("Emote_")) fontSize = 24;
            var txt = CreateText("Label", (RectTransform)go.transform, label, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold, textColor);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(icon ? 70 : 6, 2), new Vector2(icon ? -18 : -6, -2));
            return btn;
        }

        private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private void SetObjectArray<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
