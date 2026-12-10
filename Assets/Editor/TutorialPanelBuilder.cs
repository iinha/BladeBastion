using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Dựng bảng Hướng dẫn: dựng lại TutorialPanel, TutorialArrow trên Canvas và nối vào Tutorial.
public static class TutorialPanelBuilder
{
    const string Ui = "Assets/Tiny Swords/UI Elements/";
    const string FontPath = "Assets/Art/Fonts/Grenze_Gotisch/static/GrenzeGotisch-Bold SDF.asset";
    const string UndoName = "Dựng bảng Hướng dẫn";
    static readonly Color Ink = new Color(0.24f, 0.18f, 0.16f);

    static TMP_FontAsset font;

    [MenuItem("Tools/Dựng bảng Hướng dẫn")]
    static void Build()
    {
        if (Application.isPlaying) return;
        Hud hud = Object.FindAnyObjectByType<Hud>();
        Transform canvas = hud != null ? hud.transform : null;
        var player = Object.FindAnyObjectByType<PlayerController>();
        var buildMenu = Object.FindAnyObjectByType<BuildMenu>();
        var joystick = Object.FindAnyObjectByType<Joystick>();
        var attack = Object.FindAnyObjectByType<AttackButton>();
        var home = Object.FindAnyObjectByType<TownHall>();
        Transform hammer = canvas != null ? canvas.Find("HammerButton") : null;
        Transform callNight = canvas != null ? canvas.Find("CallNightButton") : null;
        Object dayNight = hud != null ? new SerializedObject(hud).FindProperty("dayNight").objectReferenceValue : null;

        var missing = new List<string>();
        if (canvas == null) missing.Add("Canvas có Hud");
        if (dayNight == null) missing.Add("Hud.dayNight");
        if (player == null) missing.Add("PlayerController");
        if (buildMenu == null) missing.Add("BuildMenu");
        if (joystick == null) missing.Add("Joystick");
        if (attack == null) missing.Add("AttackButton");
        if (home == null) missing.Add("TownHall (Monastery)");
        if (hammer == null) missing.Add("Canvas/HammerButton");
        if (callNight == null) missing.Add("Canvas/CallNightButton");
        if (missing.Count > 0)
        {
            Debug.LogError("Không dựng được bảng Hướng dẫn, thiếu: " + string.Join(", ", missing));
            return;
        }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        Remove(canvas, "TutorialPanel");
        Remove(canvas, "TutorialArrow");
        Remove(canvas, "TutorialFrame");

        Image paper = Picture("TutorialPanel", canvas, "Papers/RegularPaper.png", Vector2.zero, Vector2.zero, true);
        paper.raycastTarget = true;
        Place(paper.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(1150, 280));
        Undo.RegisterCreatedObjectUndo(paper.gameObject, UndoName);

        TextMeshProUGUI text = Label("Text", paper.transform, "Kéo cần điều khiển để di chuyển", 40, new Vector2(-95, 0), new Vector2(750, 200));
        text.color = Ink;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 28;
        text.fontSizeMax = 40;

        Button next = MakeButton(Picture("NextButton", paper.transform, "Buttons/BigBlueButton_Regular.png", new Vector2(420, 62), new Vector2(240, 112), true));
        Label("Text", next.transform, "Tiếp", 36, new Vector2(0, 8), new Vector2(200, 64));
        Button skip = MakeButton(Picture("SkipButton", paper.transform, "Buttons/BigRedButton_Regular.png", new Vector2(420, -62), new Vector2(240, 112), true));
        Label("Text", skip.transform, "Bỏ qua", 36, new Vector2(0, 8), new Vector2(200, 64));

        RectTransform frame = Frame(canvas);
        Undo.RegisterCreatedObjectUndo(frame.gameObject, UndoName);

        Image arrow = Picture("TutorialArrow", canvas, "Cursors/Cursor_02.png", Vector2.zero, new Vector2(96, 96));
        arrow.rectTransform.pivot = new Vector2(0.38f, 0.73f);
        arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
        Undo.RegisterCreatedObjectUndo(arrow.gameObject, UndoName);

        int index = BelowOverlays(canvas);
        paper.transform.SetSiblingIndex(index);
        frame.SetSiblingIndex(index + 1);
        arrow.transform.SetSiblingIndex(index + 2);

        if (!canvas.TryGetComponent(out Tutorial tutorial)) tutorial = Undo.AddComponent<Tutorial>(canvas.gameObject);
        var so = new SerializedObject(tutorial);
        so.FindProperty("dayNight").objectReferenceValue = dayNight;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("buildMenu").objectReferenceValue = buildMenu;
        so.FindProperty("monastery").objectReferenceValue = home.transform;
        so.FindProperty("joystick").objectReferenceValue = joystick.transform;
        Transform sword = attack.transform.Find("Sword");
        so.FindProperty("attackButton").objectReferenceValue = sword != null ? sword : attack.transform;
        so.FindProperty("hammerButton").objectReferenceValue = hammer;
        so.FindProperty("callNightButton").objectReferenceValue = callNight;
        so.FindProperty("panel").objectReferenceValue = paper.gameObject;
        so.FindProperty("text").objectReferenceValue = text;
        so.FindProperty("arrow").objectReferenceValue = arrow.rectTransform;
        so.FindProperty("frame").objectReferenceValue = frame;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("skipButton").objectReferenceValue = skip;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeObject = paper.gameObject;
        Debug.Log("Đã dựng bảng Hướng dẫn. Bấm Ctrl+S để lưu scene.");
    }

    static void Remove(Transform canvas, string name)
    {
        Transform old = canvas.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    static int BelowOverlays(Transform canvas)
    {
        int index = canvas.childCount;
        foreach (string name in new[] { "SettingsPanel", "ResultPanel" })
        {
            Transform overlay = canvas.Find(name);
            if (overlay != null) index = Mathf.Min(index, overlay.GetSiblingIndex());
        }
        return Mathf.Min(index, canvas.childCount - 3);
    }

    static RectTransform Frame(Transform canvas)
    {
        RectTransform frame = Node("TutorialFrame", canvas, Vector2.zero, new Vector2(200, 200));
        var sprites = new Dictionary<string, Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(Ui + "Cursors/Cursor_04.png"))
            if (asset is Sprite s) sprites[s.name] = s;
        Corner(frame, sprites, "Cursor_04_0", new Vector2(0, 1));
        Corner(frame, sprites, "Cursor_04_1", new Vector2(1, 1));
        Corner(frame, sprites, "Cursor_04_2", new Vector2(0, 0));
        Corner(frame, sprites, "Cursor_04_3", new Vector2(1, 0));
        return frame;
    }

    static void Corner(RectTransform frame, Dictionary<string, Sprite> sprites, string name, Vector2 corner)
    {
        Image image = Node(name, frame, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        if (!sprites.TryGetValue(name, out Sprite sprite)) Debug.LogWarning("Không thấy sprite " + name);
        image.sprite = sprite;
        image.raycastTarget = false;
        Place(image.rectTransform, corner, Vector2.zero, new Vector2(48, 48));
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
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

    static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Vector2 position, Vector2 box)
    {
        var label = Node(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }
}
