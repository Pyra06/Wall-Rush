#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SplashSceneBuilder
{
    private const string SplashScenePath = "Assets/Scenes/Splash.unity";
    private const string GameScenePath   = "Assets/Scenes/GameScene.unity";
    private const string FramesDir       = "Assets/Splash/Frames";
    private const string AudioPath       = "Assets/Splash/FurryFangAudio.wav";
    private const string LogoPath        = "Assets/Splash/FurryFangLogo.jpg";

    private const int   SheetCount  = 7;
    private const int   GridCols    = 3;
    private const int   GridRows    = 4;
    private const int   TotalFrames = 78;
    private const float Fps         = 24f;

    [MenuItem("Tools/Splash/Build Splash Scene")]
    public static void BuildSplashScene()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1) Configure static fallback logo as Single Sprite
        if (File.Exists(LogoPath))
        {
            if (AssetImporter.GetAtPath(LogoPath) == null)
                AssetDatabase.ImportAsset(LogoPath, ImportAssetOptions.ForceSynchronousImport);

            var logoImp = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
            if (logoImp != null && (logoImp.textureType != TextureImporterType.Sprite ||
                                    logoImp.spriteImportMode != SpriteImportMode.Single))
            {
                logoImp.textureType      = TextureImporterType.Sprite;
                logoImp.spriteImportMode = SpriteImportMode.Single;
                logoImp.mipmapEnabled    = false;
                logoImp.SaveAndReimport();
            }
        }

        Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        if (logoSprite == null)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(LogoPath))
                if (obj is Sprite sp) { logoSprite = sp; break; }
        }

        // 2) Configure & load all flipbook sheets (no mipmaps, Clamp, Crunch compression)
        var sheets = new List<Texture2D>();
        for (int i = 0; i < SheetCount; i++)
        {
            string sheetPath = $"{FramesDir}/sheet_{i}.jpg";
            if (!File.Exists(sheetPath)) continue;

            if (AssetImporter.GetAtPath(sheetPath) == null)
                AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
                if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (imp.mipmapEnabled)                              { imp.mipmapEnabled = false; dirty = true; }
                if (imp.maxTextureSize != 2048)                     { imp.maxTextureSize = 2048; dirty = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp)          { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (imp.filterMode != FilterMode.Bilinear)          { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                if (!imp.crunchedCompression)                       { imp.crunchedCompression = true; dirty = true; }
                if (imp.compressionQuality != 85)                   { imp.compressionQuality = 85; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            if (tex != null) sheets.Add(tex);
        }

        var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);

        string previousScene = SceneManager.GetActiveScene().path;
        bool wasDirty = SceneManager.GetActiveScene().isDirty;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 3) Main Camera (solid black)
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic    = true;
        cam.nearClipPlane   = 0.1f;
        cam.farClipPlane    = 10f;
        camGo.AddComponent<AudioListener>();

        // 4) Canvas (pure black bg + centered flipbook RawImage + fallback logo + fade overlay)
        var canvasGo = new GameObject("SplashCanvas");
        var canvas   = canvasGo.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Solid Black Background
        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRect = bgGo.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color         = Color.black;
        bgImg.raycastTarget = false;

        // Centered stage sized cleanly for portrait phones (86% width, 4:3 logo fit inside)
        var stageGo = new GameObject("SplashStage");
        stageGo.transform.SetParent(canvasGo.transform, false);
        var stageRect = stageGo.AddComponent<RectTransform>();
        stageRect.anchorMin = new Vector2(0.07f, 0.20f);
        stageRect.anchorMax = new Vector2(0.93f, 0.80f);
        stageRect.offsetMin = Vector2.zero;
        stageRect.offsetMax = Vector2.zero;

        // Flipbook Display RawImage + AspectRatioFitter
        var dispGo = new GameObject("FlipbookDisplay");
        dispGo.transform.SetParent(stageGo.transform, false);
        var dispRect = dispGo.AddComponent<RectTransform>();
        dispRect.anchorMin = Vector2.zero;
        dispRect.anchorMax = Vector2.one;
        dispRect.offsetMin = Vector2.zero;
        dispRect.offsetMax = Vector2.zero;
        var dispRaw = dispGo.AddComponent<RawImage>();
        dispRaw.color         = Color.white;
        dispRaw.raycastTarget = false;
        var dispFitter = dispGo.AddComponent<AspectRatioFitter>();
        dispFitter.aspectMode  = AspectRatioFitter.AspectMode.FitInParent;
        dispFitter.aspectRatio = 4f / 3f;
        var dispGroup = dispGo.AddComponent<CanvasGroup>();
        dispGroup.alpha = 0f;

        // Fallback Logo Image (centered, aspect-fit)
        var logoGo = new GameObject("FallbackLogo");
        logoGo.transform.SetParent(canvasGo.transform, false);
        var logoRect = logoGo.AddComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.08f, 0.25f);
        logoRect.anchorMax = new Vector2(0.92f, 0.75f);
        logoRect.offsetMin = Vector2.zero;
        logoRect.offsetMax = Vector2.zero;
        var logoImg = logoGo.AddComponent<Image>();
        logoImg.sprite         = logoSprite;
        logoImg.preserveAspect = true;
        logoImg.raycastTarget  = false;
        var logoGroup = logoGo.AddComponent<CanvasGroup>();
        logoGroup.alpha = 0f;

        // Black Fade Overlay
        var fadeGo = new GameObject("FadeOverlay");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        var fadeRect = fadeGo.AddComponent<RectTransform>();
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;
        var fadeImg = fadeGo.AddComponent<Image>();
        fadeImg.color         = Color.black;
        fadeImg.raycastTarget = false;
        var fadeGroup = fadeGo.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;

        // 5) Splash Controller + AudioSource
        var ctrlGo = new GameObject("SplashController");
        var audio  = ctrlGo.AddComponent<AudioSource>();
        audio.playOnAwake  = false;
        audio.spatialBlend = 0f;

        var ctrl = ctrlGo.AddComponent<SplashController>();
        var so   = new SerializedObject(ctrl);
        so.FindProperty("nextSceneName").stringValue = "GameScene";

        var sheetsProp = so.FindProperty("flipbookSheets");
        sheetsProp.arraySize = sheets.Count;
        for (int i = 0; i < sheets.Count; i++)
            sheetsProp.GetArrayElementAtIndex(i).objectReferenceValue = sheets[i];

        so.FindProperty("columns").intValue                          = GridCols;
        so.FindProperty("rows").intValue                             = GridRows;
        so.FindProperty("totalFrames").intValue                      = TotalFrames;
        so.FindProperty("framesPerSecond").floatValue                = Fps;
        so.FindProperty("audioSource").objectReferenceValue          = audio;
        so.FindProperty("splashAudio").objectReferenceValue          = audioClip;
        so.FindProperty("flipbookDisplay").objectReferenceValue      = dispRaw;
        so.FindProperty("flipbookGroup").objectReferenceValue        = dispGroup;
        so.FindProperty("flipbookAspectFitter").objectReferenceValue = dispFitter;
        so.FindProperty("fallbackLogo").objectReferenceValue         = logoImg;
        so.FindProperty("fallbackGroup").objectReferenceValue        = logoGroup;
        so.FindProperty("fadeOverlay").objectReferenceValue          = fadeGroup;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Save Splash.unity
        Directory.CreateDirectory(Path.GetDirectoryName(SplashScenePath));
        EditorSceneManager.SaveScene(scene, SplashScenePath);

        // Put Splash.unity at Build Index 0, followed by GameScene.unity
        var buildScenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(SplashScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
        };
        foreach (var existing in EditorBuildSettings.scenes)
        {
            if (existing.path == SplashScenePath || existing.path == GameScenePath) continue;
            buildScenes.Add(existing);
        }
        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[SplashSceneBuilder] Built Assets/Scenes/Splash.unity (sheets={sheets.Count}/{SheetCount}, audio={(audioClip != null)}, fallback={(logoSprite != null)}) at Build Index 0 -> GameScene at Index 1.");

        if (!Application.isBatchMode && !string.IsNullOrEmpty(previousScene) && previousScene != SplashScenePath && !wasDirty && File.Exists(previousScene))
        {
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        }
    }
}
#endif
