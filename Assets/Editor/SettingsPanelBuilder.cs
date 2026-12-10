using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Dựng bảng Cài đặt: dựng lại toàn bộ con của SettingsPanel và nối vào SettingsMenu trên Canvas.
public static class SettingsPanelBuilder
{
    const string Ui = "Assets/Tiny Swords/UI Elements/";
    const string FontPath = "Assets/Art/Fonts/Grenze_Gotisch/static/GrenzeGotisch-Bold SDF.asset";
    const string UndoName = "Dựng bảng Cài đặt";

    static TMP_FontAsset font;

    [MenuItem("Tools/Dựng bảng Cài đặt")]
    static void Build()
    {
        if (Application.isPlaying) return;
        Hud hud = Object.FindAnyObjectByType<Hud>();
        Transform canvas = hud != null ? hud.transform : null;
        Transform panel = canvas != null ? canvas.Find("SettingsPanel") : null;
        Transform openButton = canvas != null ? canvas.Find("SettingsButton") : null;
        if (panel == null || openButton == null || !openButton.TryGetComponent(out Button open))
        {
            Debug.LogError("Không thấy Canvas/SettingsPanel hoặc Canvas/SettingsButton (có Button).");
            return;
        }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        for (int i = panel.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(panel.GetChild(i).gameObject);

        var panelRect = (RectTransform)panel;
        Undo.RecordObject(panelRect, UndoName);
        Stretch(panelRect, 0f, 0f);
        if (!panel.TryGetComponent(out Image dim)) dim = Undo.AddComponent<Image>(panel.gameObject);
        Undo.RecordObject(dim, UndoName);
        dim.sprite = null;
        dim.color = new Color(0f, 0f, 0f, 0.59f);
        dim.raycastTarget = true;

        Image board = Picture("Board", panel, "Banners/Banner.png", Vector2.zero, new Vector2(680, 600), true);
        Undo.RegisterCreatedObjectUndo(board.gameObject, UndoName);

        Image ribbon = Picture("Ribbon", board.transform, "Ribbons/BigRibbons 2.png", new Vector2(0, 244), new Vector2(540, 128), true);
        Label("Title", ribbon.transform, "Cài đặt", 48, new Vector2(0, 0), new Vector2(360, 80));

        Button close = MakeButton(Picture("CloseButton", board.transform, "Buttons/TinyRoundRedButton.png", new Vector2(292, 216), new Vector2(96, 96)));
        Picture("Icon", close.transform, "Icons/Icon_09.png", new Vector2(0, 2), new Vector2(64, 64));

        Button musicIcon = MakeButton(Picture("MusicIcon", board.transform, "Icons/Icon_12.png", new Vector2(-188, 90), new Vector2(96, 96)));
        Slider musicSlider = MakeSlider("MusicSlider", board.transform, new Vector2(73, 90));
        Button sfxIcon = MakeButton(Picture("SfxIcon", board.transform, "Icons/Icon_05.png", new Vector2(-188, -45), new Vector2(96, 96)));
        Slider sfxSlider = MakeSlider("SfxSlider", board.transform, new Vector2(73, -45));

        Button restart = MakeButton(Picture("RestartButton", board.transform, "Buttons/BigBlueButton_Regular.png", new Vector2(-137, -175), new Vector2(262, 128), true));
        Picture("Icon", restart.transform, "Icons/Icon_08.png", new Vector2(-72, 6), new Vector2(52, 52));
        Label("Text", restart.transform, "Chơi lại", 36, new Vector2(22, 8), new Vector2(150, 64));

        Button resume = MakeButton(Picture("ResumeButton", board.transform, "Buttons/BigBlueButton_Regular.png", new Vector2(141, -175), new Vector2(262, 128), true));
        Label("Text", resume.transform, "Tiếp tục", 36, new Vector2(-22, 8), new Vector2(150, 64));
        Picture("Icon", resume.transform, "Icons/Icon_07.png", new Vector2(72, 6), new Vector2(52, 52));

        if (!canvas.TryGetComponent(out SettingsMenu menu)) menu = Undo.AddComponent<SettingsMenu>(canvas.gameObject);
        var so = new SerializedObject(menu);
        so.FindProperty("openButton").objectReferenceValue = open;
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("resumeButton").objectReferenceValue = resume;
        so.FindProperty("restartButton").objectReferenceValue = restart;
        so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        so.FindProperty("musicIcon").objectReferenceValue = musicIcon;
        so.FindProperty("sfxIcon").objectReferenceValue = sfxIcon;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = board.gameObject;
        Debug.Log("Đã dựng bảng Cài đặt. Bấm Ctrl+S để lưu scene.");
    }

    static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static Image Picture(string name, Transform parent, string sprite, Vector2 position, Vector2 size, bool sliced = false)
    {
        Image image = Node(name, parent, position, size).gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ui + sprite);
        if (image.sprite == null) Debug.LogWarning("Không thấy sprite " + sprite);
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    static Button MakeButton(Image image)
    {
        image.raycastTarget = true;
        return image.gameObject.AddComponent<Button>();
    }

    static void Label(string name, Transform parent, string text, float size, Vector2 position, Vector2 box)
    {
        var label = Node(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
    }

    static Slider MakeSlider(string name, Transform parent, Vector2 position)
    {
        RectTransform root = Node(name, parent, position, new Vector2(370, 64));
        Image bar = Picture("Background", root, "Bars/BigBar_Base.png", Vector2.zero, Vector2.zero, true);
        bar.raycastTarget = true;
        Stretch(bar.rectTransform, 0f, 0f);

        RectTransform fillArea = Node("Fill Area", root, Vector2.zero, Vector2.zero);
        Stretch(fillArea, 50f, 50f);
        Image fill = Picture("Fill", fillArea, "Bars/BigBar_Fill.png", Vector2.zero, Vector2.zero);
        Stretch(fill.rectTransform, 0f, 0f);

        RectTransform slideArea = Node("Handle Slide Area", root, Vector2.zero, Vector2.zero);
        Stretch(slideArea, 50f, 50f);
        Image handle = Picture("Handle", slideArea, "Buttons/TinyRoundBlueButton.png", Vector2.zero, new Vector2(56, -8));
        handle.raycastTarget = true;

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    static void Stretch(RectTransform rect, float left, float right)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(-right, 0f);
    }
}
