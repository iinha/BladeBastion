using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Tools > Dựng màn Menu: dựng MenuCanvas (Menu + Loading) trong scene đang mở.
public static class MenuSceneBuilder
{
    const string Ui = "Assets/Tiny Swords/UI Elements/";
    const string FontFolder = "Assets/Art/Fonts/Grenze_Gotisch/static/";
    const string WarriorRun = "Assets/Tiny Swords/Units/Blue Units/Warrior/Warrior_Run.png";
    const string GlowPath = "Assets/Art/UI/WoodTable_Glow.png";
    const string ShadePath = "Assets/Art/UI/MenuShade.png";
    const string UndoName = "Dựng màn Menu";
    const float WoodScale = 3f;
    static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
    static readonly Color TitleRed = new Color32(0x6B, 0x14, 0x16, 0xFF);
    static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
    static readonly Color Sand = new Color32(0xE8, 0xDC, 0xC8, 0xFF);

    static TMP_FontAsset font;

    [MenuItem("Tools/Dựng màn Menu")]
    static void Build()
    {
        if (Application.isPlaying) return;
        if (Object.FindAnyObjectByType<Hud>() != null)
        {
            Debug.LogError("Đây là màn chơi. Mở scene Menu rồi chạy lại.");
            return;
        }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "GrenzeGotisch-Bold SDF.asset");
        TMP_FontAsset titleFont = TitleFont();
        Material titleLook = titleFont.material;
        titleLook.EnableKeyword("OUTLINE_ON");
        titleLook.SetColor("_OutlineColor", Color.white);
        titleLook.SetFloat("_OutlineWidth", 0.2f);
        titleLook.SetFloat("_FaceDilate", 0.15f);
        EditorUtility.SetDirty(titleLook);
        Material recordLook = FontMaterial("GrenzeGotisch-Bold Record", m =>
        {
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor("_OutlineColor", new Color(0.16f, 0.1f, 0.08f));
            m.SetFloat("_OutlineWidth", 0.25f);
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
            m.SetFloat("_UnderlayOffsetY", -0.5f);
        });
        Material shadowLook = FontMaterial("GrenzeGotisch-Bold Shadow", m =>
        {
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.23f, 0.12f, 0.07f));
            m.SetFloat("_UnderlayOffsetY", -0.6f);
        });
        Sprite glow = GlowSprite();

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        GameObject old = GameObject.Find("MenuCanvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        Undo.RegisterCreatedObjectUndo(canvasGo, UndoName);
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        Transform canvas = canvasGo.transform;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), UndoName);

        RectTransform menu = Node("MenuPanel", canvas);
        Stretch(menu);
        Image background = Picture("Background", menu, FirstSprite("Assets/Art/Background/background.png"));
        var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;

        Image shade = Picture("Shade", menu, ShadeSprite());
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = new Vector2(1f, 0.45f);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        TMP_Text title = Label("Title", menu, "Blade & Bastion", 190, TitleRed);
        title.font = titleFont;
        title.fontSharedMaterial = titleLook;
        title.characterSpacing = 6f;
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -155), new Vector2(1800, 320));
        Set(title.gameObject.AddComponent<CurvedText>(), so => so.FindProperty("radius").floatValue = 850f);
        title.gameObject.AddComponent<TitlePulse>();

        Button newGame = WoodButton("NewGameButton", menu, "Chơi mới", -246f, glow, shadowLook);
        Button cont = WoodButton("ContinueButton", menu, "Tiếp tục", 246f, glow, shadowLook);
        TMP_Text record = Label("RecordText", menu, "Kỷ lục: 12 ngày", 56, Color.white);
        record.fontSharedMaterial = recordLook;
        Place(record.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 84), new Vector2(800, 60));

        RectTransform loading = Node("LoadingPanel", canvas);
        Stretch(loading);
        loading.gameObject.AddComponent<Image>().color = Color.black;
        Image logo = Picture("Logo", loading, FirstSprite("Assets/Art/Background/logogame.png"));
        logo.preserveAspect = true;
        Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -348), new Vector2(720, 480));

        Image bar = Picture("Bar", loading, Load(Ui + "Bars/BigBar_Base.png"));
        bar.type = Image.Type.Sliced;
        Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 276), new Vector2(960, 96));
        RectTransform track = Node("Track", bar.transform);
        Stretch(track);
        track.offsetMin = new Vector2(75, 0);
        track.offsetMax = new Vector2(-75, 0);
        Image fill = Picture("Fill", track, Load(Ui + "Bars/BigBar_Fill.png"));
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

        Sprite[] run = AssetDatabase.LoadAllAssetsAtPath(WarriorRun).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        Image runner = Picture("Runner", track, run[0]);
        RectTransform r = runner.rectTransform;
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0, 45);
        r.sizeDelta = new Vector2(159, 159);
        Set(runner.gameObject.AddComponent<UiFlipbook>(), so =>
        {
            SerializedProperty frames = so.FindProperty("frames");
            frames.arraySize = run.Length;
            for (int i = 0; i < run.Length; i++) frames.GetArrayElementAtIndex(i).objectReferenceValue = run[i];
        });

        TMP_Text loadingText = Label("Text", loading, "Đang tải...", 42, Sand);
        Place(loadingText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 174), new Vector2(600, 60));

        LoadingScreen screen = loading.gameObject.AddComponent<LoadingScreen>();
        Set(screen, so =>
        {
            so.FindProperty("fill").objectReferenceValue = fill.rectTransform;
            so.FindProperty("runner").objectReferenceValue = r;
        });
        Set(canvasGo.AddComponent<MainMenu>(), so =>
        {
            so.FindProperty("menuPanel").objectReferenceValue = menu.gameObject;
            so.FindProperty("newGameButton").objectReferenceValue = newGame;
            so.FindProperty("continueButton").objectReferenceValue = cont;
            so.FindProperty("recordText").objectReferenceValue = record;
            so.FindProperty("loading").objectReferenceValue = screen;
        });

        EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Selection.activeObject = canvasGo;
        Debug.Log("Đã dựng màn Menu. Bấm Ctrl+S để lưu scene.");
    }

    static Button WoodButton(string name, Transform parent, string text, float x, Sprite glow, Material look)
    {
        RectTransform root = Node(name, parent);
        Place(root, new Vector2(0.5f, 0f), new Vector2(x, 216), new Vector2(450, 174));
        Image halo = Picture("Glow", root, glow);
        Image wood = Picture("Wood", root, Load(Ui + "Wood Table/WoodTable.png"));
        foreach (Image image in new[] { halo, wood })
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = WoodScale;
            Stretch(image.rectTransform);
        }
        halo.color = Gold;
        wood.raycastTarget = true;
        TMP_Text label = Label("Text", root, text, 63, Cream);
        label.fontSharedMaterial = look;
        Stretch(label.rectTransform);
        Button button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = wood;
        ColorBlock colors = button.colors;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        button.colors = colors;
        return button;
    }

    static TMP_FontAsset TitleFont()
    {
        const string path = FontFolder + "GrenzeGotisch-Bold Title SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + "GrenzeGotisch-Bold.ttf");
        var asset = TMP_FontAsset.CreateFontAsset(ttf, 120, 24, GlyphRenderMode.SDFAA, 1024, 1024);
        asset.TryAddCharacters("Blade&Bastion ");
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTexture.name = asset.name + " Atlas";
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static Sprite ShadeSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(ShadePath);
        if (existing != null) return existing;

        const int height = 64;
        var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            texture.SetPixel(0, y, new Color(0f, 0f, 0f, 0.35f * (1f - y / (height - 1f))));
        Directory.CreateDirectory(Path.GetDirectoryName(ShadePath));
        File.WriteAllBytes(ShadePath, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(ShadePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(ShadePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ShadePath);
    }

    static Sprite GlowSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath);
        if (existing != null) return existing;

        var source = new Texture2D(2, 2);
        source.LoadImage(File.ReadAllBytes(Ui + "Wood Table/WoodTable.png"));
        int w = source.width, h = source.height, grow = 8;
        Color32[] from = source.GetPixels32();
        var to = new Color32[from.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                to[y * w + x] = Near(from, w, h, x, y, grow) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
        result.SetPixels32(to);
        Directory.CreateDirectory(Path.GetDirectoryName(GlowPath));
        File.WriteAllBytes(GlowPath, result.EncodeToPNG());
        AssetDatabase.ImportAsset(GlowPath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(GlowPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64;
        importer.spriteBorder = new Vector4(128, 128, 128, 128);
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath);
    }

    static bool Near(Color32[] pixels, int w, int h, int x, int y, int grow)
    {
        for (int dy = -grow; dy <= grow; dy++)
            for (int dx = -grow; dx <= grow; dx++)
            {
                int px = x + dx, py = y + dy;
                if (dx * dx + dy * dy > grow * grow || px < 0 || py < 0 || px >= w || py >= h) continue;
                if (pixels[py * w + px].a > 128) return true;
            }
        return false;
    }

    static Material FontMaterial(string name, System.Action<Material> setup)
    {
        string path = FontFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        setup(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    static Sprite FirstSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();

    static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static Image Picture(string name, Transform parent, Sprite sprite)
    {
        Image image = Node(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Label(string name, Transform parent, string text, float size, Color color)
    {
        var label = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void Set(Object target, System.Action<SerializedObject> edit)
    {
        var so = new SerializedObject(target);
        edit(so);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
