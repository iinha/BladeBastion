using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Tools > Dựng bảng Guide: dựng lại GuidePanel ở màn chơi (Canvas có Hud) hoặc màn Menu (Menu Panel), rồi nối vào GuideMenu.
// Toạ độ lấy theo mockup 2340x1080, gốc ở góc trên-trái. Trong trận, mỗi thứ bám mép trái (L), giữa (C) hoặc phải (R) như HUD.
public static class GuidePanelBuilder
{
    const string Ui = "Assets/Tiny Swords/UI Elements/";
    const string Art = "Assets/Art/UI/Guide/";
    const string Fonts = "Assets/Art/Fonts/Texturina/static/";
    const string FontPath = Fonts + "Texturina_18pt-SemiBold SDF.asset";
    const string LookPath = Fonts + "Texturina_18pt-SemiBold Guide.mat";
    const string UndoName = "Dựng bảng Guide";
    const float MockWidth = 2340f;
    const float BoardX = 330f, BoardY = 74f;

    static readonly Color White = Color.white;
    const int ArrowSegments = 16;
    static readonly Color Ink = new Color32(0x2B, 0x1D, 0x12, 0xFF);

    static TMP_FontAsset font;
    static Material look;
    static Sprite[] corners;

    class Space
    {
        public RectTransform root;
        public bool screen;
        public float ox, oy;
    }

    [MenuItem("Tools/Dựng bảng Guide")]
    static void Build()
    {
        if (Application.isPlaying) return;
        Hud hud = Object.FindAnyObjectByType<Hud>();
        MainMenu mainMenu = hud == null ? Object.FindAnyObjectByType<MainMenu>() : null;
        bool inGame = hud != null;
        Transform owner = inGame ? hud.transform : mainMenu != null ? mainMenu.transform : null;
        Transform root = inGame ? owner : MenuPanelOf(mainMenu);
        if (root == null)
        {
            Debug.LogError("Không thấy Canvas có Hud (màn chơi) hoặc MainMenu có Menu Panel (màn Menu).");
            return;
        }
        if (!PrepareAssets()) return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        Transform old = root.Find("GuidePanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        RectTransform panel = Node("GuidePanel", root);
        Stretch(panel);
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.04f, 0.07f, 0.85f);

        RectTransform front = Node("Front", panel);
        Stretch(front);
        Canvas layer = front.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true;
        layer.sortingOrder = 20;
        front.gameObject.AddComponent<GraphicRaycaster>();
        var screen = new Space { root = front, screen = true };

        var pages = new List<GameObject>
        {
            HudPage(front, "Status", "Thanh trạng thái", "Guide_Status.png", StatusNotes),
            HudPage(front, "Controls", "Điều khiển", "Guide_Controls.png", ControlNotes),
            BoardPage(front, "Map", "Bản đồ", "Guide_Map.png", new Vector2(1480, 600), MapNotes),
            BoardPage(front, "Buildings", "Công trình", "Guide_Buildings.png", new Vector2(1480, 560), BuildingNotes),
        };

        Button prev = ArrowButton(screen, "PrevButton", 1030, 970, false);
        Button next = ArrowButton(screen, "NextButton", 1310, 970, true);
        var dots = new Image[pages.Count];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = Picture("Dot", front, Ui + "Buttons/TinyRoundRedButton.png", new Vector2(30, 30));
            Place(dots[i].rectTransform, screen, 'C', 1110 + i * 40, 970, new Vector2(0.5f, 0.5f));
        }
        Image closeImage = Picture("CloseButton", front, Ui + "Buttons/TinyRoundRedButton.png", new Vector2(104, 104));
        Place(closeImage.rectTransform, screen, 'C', 1915, 165, new Vector2(0.5f, 0.5f));
        Picture("Icon", closeImage.transform, Ui + "Icons/Icon_09.png", new Vector2(72, 72));
        closeImage.raycastTarget = true;
        Button close = closeImage.gameObject.AddComponent<Button>();

        if (owner.GetComponentInParent<CanvasScaler>() is CanvasScaler scaler && !Mathf.Approximately(scaler.referencePixelsPerUnit, 64f))
        {
            float factor = scaler.referencePixelsPerUnit / 64f;
            foreach (Image image in panel.GetComponentsInChildren<Image>(true))
                if (image.type == Image.Type.Sliced) image.pixelsPerUnitMultiplier *= factor;
        }
        Undo.RegisterCreatedObjectUndo(panel.gameObject, UndoName);

        if (!owner.TryGetComponent(out GuideMenu guide)) guide = Undo.AddComponent<GuideMenu>(owner.gameObject);
        var so = new SerializedObject(guide);
        so.FindProperty("inGame").boolValue = inGame;
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        SerializedProperty list = so.FindProperty("pages");
        list.arraySize = pages.Count;
        for (int i = 0; i < pages.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pages[i];
        so.FindProperty("prevButton").objectReferenceValue = prev;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("closeButton").objectReferenceValue = close;
        SerializedProperty dotList = so.FindProperty("dots");
        dotList.arraySize = dots.Length;
        for (int i = 0; i < dots.Length; i++) dotList.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
        so.ApplyModifiedProperties();
        LinkOpenButtons();

        if (inGame && Object.FindAnyObjectByType<Tutorial>(FindObjectsInactive.Include) is Tutorial tutorial)
        {
            var t = new SerializedObject(tutorial);
            t.FindProperty("guide").objectReferenceValue = guide;
            t.ApplyModifiedProperties();
        }

        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = panel.gameObject;
        Debug.Log("Đã dựng bảng Guide. Bấm Ctrl+S để lưu scene.");
    }

    // Nút mở Guide: trong trận nằm ở góc trái bảng Cài đặt, ở Menu nằm cạnh nút Cài đặt. Bảng Cài đặt dựng lại cũng gọi hàm này.
    internal static void LinkOpenButtons()
    {
        GuideMenu guide = Object.FindAnyObjectByType<GuideMenu>(FindObjectsInactive.Include);
        if (guide == null) return;
        var so = new SerializedObject(guide);
        bool inGame = so.FindProperty("inGame").boolValue;
        Transform parent = inGame
            ? guide.transform.Find("SettingsPanel/Board")
            : MenuPanelOf(Object.FindAnyObjectByType<MainMenu>());
        if (parent == null) return;

        // Trong trận: nút tròn đỏ đối xứng với nút X. Ở Menu: icon trần cạnh nút Cài đặt.
        Transform found = parent.Find("GuideButton");
        Button button = found != null ? found.GetComponent<Button>() : null;
        if (button == null)
        {
            Image image = inGame
                ? Picture("GuideButton", parent, Ui + "Buttons/TinyRoundRedButton.png", new Vector2(96, 96))
                : Picture("GuideButton", parent, Ui + "Icons/Icon_11.png", new Vector2(128, 128));
            if (inGame) Picture("Icon", image.transform, Ui + "Icons/Icon_11.png", new Vector2(64, 64)).rectTransform.anchoredPosition = new Vector2(0, 2);
            image.raycastTarget = true;
            button = image.gameObject.AddComponent<Button>();
            Undo.RegisterCreatedObjectUndo(image.gameObject, UndoName);
        }
        RectTransform rect = (RectTransform)button.transform;
        Undo.RecordObject(rect, UndoName);
        if (inGame)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-292, 216);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-160, -30);
        }
        so.FindProperty("hideWhileOpen").objectReferenceValue = inGame ? parent.parent.gameObject : null;
        SerializedProperty buttons = so.FindProperty("openButtons");
        buttons.arraySize = 1;
        buttons.GetArrayElementAtIndex(0).objectReferenceValue = button;
        so.ApplyModifiedProperties();
    }

    // Trang HUD: ảnh chụp màn chơi thu nhỏ trong bảng, nhãn ghi theo toạ độ màn 2340x1080 rồi thu cùng tỉ lệ.
    static GameObject HudPage(RectTransform front, string name, string title, string art, Action<Space> notes)
    {
        RectTransform page = Node(name, front);
        Stretch(page);
        RectTransform board = Board(page, title);
        var boardSpace = new Space { root = board, ox = BoardX, oy = BoardY };
        const float height = 600f, scale = height / 1080f, left = 1170f - MockWidth * scale / 2f;
        Image shot = Picture("Picture", board, Art + art, new Vector2(MockWidth * scale, height));
        Place(shot.rectTransform, boardSpace, 'C', left, 190, new Vector2(0f, 1f));
        RectTransform frame = Node("Notes", board);
        frame.sizeDelta = new Vector2(MockWidth, 1080);
        frame.localScale = Vector3.one * scale;
        Place(frame, boardSpace, 'C', left, 190, new Vector2(0f, 1f));
        notes(new Space { root = frame });
        return page.gameObject;
    }

    static GameObject BoardPage(RectTransform front, string name, string title, string art, Vector2 size, Action<Space> notes)
    {
        RectTransform page = Node(name, front);
        Stretch(page);
        RectTransform board = Board(page, title);
        var space = new Space { root = board, ox = BoardX, oy = BoardY };
        Image shot = Picture("Picture", board, Art + art, size);
        Place(shot.rectTransform, space, 'C', 430, 190, new Vector2(0f, 1f));
        notes(space);
        return page.gameObject;
    }

    static RectTransform Board(RectTransform page, string title)
    {
        Image board = Picture("Board", page, Ui + "Banners/Banner.png", new Vector2(1680, 820));
        board.type = Image.Type.Sliced;
        Place(board.rectTransform, new Space { root = page, screen = true }, 'C', 1170, BoardY, new Vector2(0.5f, 1f));
        Ribbon(board.rectTransform, new Space { root = board.rectTransform, ox = BoardX, oy = BoardY }, 'C', 1170, 22, 700, title);
        return board.rectTransform;
    }

    static void Ribbon(RectTransform parent, Space space, char zone, float x, float y, float width, string title)
    {
        Image ribbon = Picture("Ribbon", parent, Ui + "Ribbons/BigRibbons 2.png", new Vector2(width, 128));
        ribbon.type = Image.Type.Sliced;
        Place(ribbon.rectTransform, space, zone, x, y, new Vector2(0.5f, 1f));
        TextMeshProUGUI label = Label(ribbon.rectTransform, title, 54, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        label.rectTransform.anchoredPosition = new Vector2(0, 6);
    }

    static void StatusNotes(Space s)
    {
        Arrow(s, 'L', 705, 232, 'L', 600, 112, -0.2f);
        Arrow(s, 'L', 510, 440, 'L', 440, 200, -0.15f);
        Arrow(s, 'L', 195, 560, 'L', 115, 370, 0.15f);
        Arrow(s, 'C', 1330, 415, 'C', 1300, 178, 0.08f);
        Arrow(s, 'C', 1680, 415, 'C', 1570, 170, 0.12f);
        Arrow(s, 'R', 2060, 295, 'R', 1990, 162, 0.1f);
        Frame(s, 'L', 150, 40, 480, 104);
        Frame(s, 'L', 150, 140, 520, 50);
        Frame(s, 'L', 38, 212, 144, 144);
        Frame(s, 'C', 822, 20, 596, 150);
        Frame(s, 'C', 1416, 26, 268, 136);
        Frame(s, 'R', 1826, 30, 328, 122);
        Note(s, 'L', 720, 240, "Máu của bạn", "Gục thì hồi sinh\nở Nhà chính", -1);
        Note(s, 'L', 520, 450, "Máu Nhà chính", "Hết máu là thua, sáng hồi đầy", -1);
        Note(s, 'L', 200, 600, "Gọi đêm", "Cho đêm tới sớm hơn", -1);
        Note(s, 'C', 1330, 460, "Gỗ và vàng", "Dùng để thuê và xây", 0);
        Note(s, 'C', 1720, 460, "Đồng hồ", "Còn bao lâu\ntới đêm / sáng", 0);
        Note(s, 'R', 2080, 330, "Ngày đã trụ", null, 0);
        ThreatBadge(s, 1170, 985);
        Frame(s, 'C', 1100, 915, 140, 140);
        Note(s, 'C', 1170, 760, "Phe ta bị đánh", "Icon chỉ hướng có giao tranh", 0);
    }

    // Giống AlarmSign trong trận, nghiêng sẵn cho ra dáng đang rung.
    static void AlarmBadge(Space s, float x, float y)
    {
        Image badge = Picture("AlarmBadge", s.root, Ui + "Buttons/TinyRoundRedButton.png", new Vector2(128, 128));
        Place(badge.rectTransform, s, 'L', x, y, new Vector2(0.5f, 0.5f));
        badge.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f);
        Image home = Picture("Icon", badge.transform, "Assets/Tiny Swords/Buildings/Blue Buildings/Monastery.png", new Vector2(96, 150));
        home.rectTransform.anchoredPosition = new Vector2(0, 12);
    }

    // Giống ThreatPointer trong trận, nằm sát mép dưới nên mũi tên chỉ xuống.
    static void ThreatBadge(Space s, float x, float y)
    {
        Image arrow = Picture("ThreatArrow", s.root, Ui + "Icons/Icon_08.png", new Vector2(60, 60));
        Place(arrow.rectTransform, s, 'C', x, y + 62, new Vector2(0.5f, 0.5f));
        arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
        Image badge = Picture("ThreatBadge", s.root, Ui + "Buttons/TinyRoundRedButton.png", new Vector2(110, 110));
        Place(badge.rectTransform, s, 'C', x, y, new Vector2(0.5f, 0.5f));
        Picture("Icon", badge.transform, Ui + "Icons/Icon_05.png", new Vector2(70, 70));
    }

    static void ControlNotes(Space s)
    {
        Arrow(s, 'L', 430, 640, 'L', 340, 740, -0.2f);
        Arrow(s, 'R', 1870, 640, 'R', 1970, 750, 0.2f);
        Arrow(s, 'R', 2060, 420, 'R', 2120, 540, 0.15f);
        Arrow(s, 'R', 2150, 190, 'R', 2200, 110, -0.2f);
        Frame(s, 'L', 97, 731, 272, 272);
        Frame(s, 'R', 1935, 731, 272, 272);
        Frame(s, 'R', 2103, 514, 176, 176);
        Frame(s, 'R', 2190, 26, 140, 140);
        Note(s, 'L', 440, 620, "Cần điều khiển", "Kéo để di chuyển", -1);
        Note(s, 'R', 1860, 620, "Nút kiếm", "Chém kẻ địch", 1);
        Note(s, 'R', 2050, 400, "Nút búa", "Xây Nhà lính, Tháp", 1);
        Note(s, 'R', 2140, 210, "Cài đặt", "Âm lượng, chơi lại, hướng dẫn", 1);
        AlarmBadge(s, 110, 464);
        Frame(s, 'L', 38, 392, 144, 144);
        Note(s, 'L', 210, 445, "Nhà chính bị đánh", "Rung tới khi yên 2 giây", -1);
    }

    static void MapNotes(Space s)
    {
        Arrow(s, 'C', 520, 340, 'C', 580, 470, 0.1f);
        Arrow(s, 'C', 840, 250, 'C', 790, 280, -0.3f);
        Arrow(s, 'C', 975, 650, 'C', 1070, 578, -0.3f);
        Arrow(s, 'C', 795, 668, 'C', 828, 620, 0.15f);
        Arrow(s, 'C', 1560, 340, 'C', 1560, 400, 0f);
        Note(s, 'C', 470, 250, "Đồi", "Chặn đường đi", -1);
        Note(s, 'C', 850, 250, "Cây", "Thợ rìu đốn gỗ", -1);
        Note(s, 'C', 1150, 650, "Lối qua sông", "Đêm cạn, địch tràn qua", 0);
        Note(s, 'C', 1560, 250, "Trại địch", "Đập nhà để lấy gỗ, vàng", 0);
        Note(s, 'C', 700, 702, "Mỏ vàng", "Thợ cuốc đào vàng", -1);
    }

    static void BuildingNotes(Space s)
    {
        Note(s, 'C', 650, 310, "Nhà chính", "Chạm để thuê thợ", 0);
        Note(s, 'C', 1150, 370, "Nhà lính", "Thuê lính giáo", 0);
        Note(s, 'C', 1620, 358, "Tháp", "Thuê cung thủ", 0);
        TextMeshProUGUI hint = Label(s.root, "Xây thêm bằng nút búa, cần gỗ và vàng", 40, TextAlignmentOptions.Midline);
        Place(hint.rectTransform, s, 'C', 1170, 716, new Vector2(0.5f, 0.5f));
    }

    static void Note(Space s, char zone, float x, float y, string title, string sub, int align)
    {
        var pivot = new Vector2(align < 0 ? 0f : align == 0 ? 0.5f : 1f, 0.5f);
        TextAlignmentOptions how = align < 0 ? TextAlignmentOptions.MidlineLeft
            : align == 0 ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineRight;
        Place(Label(s.root, title, 52, how).rectTransform, s, zone, x, y, pivot);
        if (string.IsNullOrEmpty(sub)) return;
        int lines = sub.Split('\n').Length;
        RectTransform rect = Label(s.root, sub, 36, how).rectTransform;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, lines * 50f);
        Place(rect, s, zone, x, y + 31 + lines * 25, pivot);
    }

    // Mũi tên cong dựng từ các đoạn Image thẳng: lớp viền tối trước, lõi trắng sau. Hai đầu cùng bám một mép.
    static void Arrow(Space s, char fromZone, float x1, float y1, char toZone, float x2, float y2, float bend)
    {
        RectTransform group = Node("Arrow", s.root);
        group.sizeDelta = Vector2.zero;
        Place(group, s, fromZone, 0f, 0f, new Vector2(0.5f, 0.5f));

        var a = new Vector2(x1, y1);
        var b = new Vector2(x2, y2);
        Vector2 d = b - a;
        Vector2 q = (a + b) * 0.5f + new Vector2(-d.y, d.x) * bend;
        var points = new List<Vector2>();
        for (int i = 0; i <= ArrowSegments; i++)
        {
            float t = (float)i / ArrowSegments;
            points.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * q + t * t * b);
        }
        Vector2 back = (q - b).normalized;
        Vector2 left = b + Turn(back, 0.5f) * 30f;
        Vector2 right = b + Turn(back, -0.5f) * 30f;

        foreach ((float size, Color tint) in new[] { (13f, Ink), (6f, White) })
        {
            for (int i = 0; i < points.Count - 1; i++) Line(group, points[i], points[i + 1], size, tint);
            Line(group, left, b, size, tint);
            Line(group, right, b, size, tint);
        }
    }

    static void Line(RectTransform group, Vector2 p0, Vector2 p1, float size, Color tint)
    {
        Vector2 d = p1 - p0;
        if (d.sqrMagnitude < 0.01f) return;
        Image line = Node("Line", group).gameObject.AddComponent<Image>();
        line.color = tint;
        line.raycastTarget = false;
        RectTransform rect = line.rectTransform;
        rect.anchoredPosition = new Vector2((p0.x + p1.x) * 0.5f, -(p0.y + p1.y) * 0.5f);
        rect.sizeDelta = new Vector2(d.magnitude + size, size);
        rect.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    static Vector2 Turn(Vector2 v, float radians)
    {
        float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    static void Frame(Space s, char zone, float x, float y, float width, float height)
    {
        RectTransform frame = Node("Frame", s.root);
        frame.sizeDelta = new Vector2(width, height);
        Place(frame, s, zone, x, y, new Vector2(0f, 1f));
        Vector2[] spots = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
        for (int i = 0; i < spots.Length && i < corners.Length; i++)
        {
            var corner = Node(corners[i].name, frame).gameObject.AddComponent<Image>();
            corner.sprite = corners[i];
            corner.raycastTarget = false;
            RectTransform rect = corner.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = spots[i];
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(48, 48);
        }
    }

    // Icon_08 chỉ sang trái, nút Tiếp lật ngang.
    static Button ArrowButton(Space s, string name, float x, float y, bool flip)
    {
        Image image = Picture(name, s.root, Ui + "Icons/Icon_08.png", new Vector2(112, 112));
        Place(image.rectTransform, s, 'C', x, y, new Vector2(0.5f, 0.5f));
        if (flip) image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        image.raycastTarget = true;
        return image.gameObject.AddComponent<Button>();
    }

    // Trong trận: bám mép L/C/R như HUD, luôn tính từ mép trên vì Canvas giữ chiều cao 1080.
    // Trong bảng: toạ độ tính từ góc trên-trái của khung (ox, oy là góc khung trong mockup).
    static void Place(RectTransform rect, Space s, char zone, float x, float y, Vector2 pivot)
    {
        rect.pivot = pivot;
        if (s.screen)
        {
            float side = zone == 'L' ? 0f : zone == 'C' ? 0.5f : 1f;
            rect.anchorMin = rect.anchorMax = new Vector2(side, 1f);
            rect.anchoredPosition = new Vector2(x - side * MockWidth, -y);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x - s.ox, -(y - s.oy));
        }
    }

    static bool PrepareAssets()
    {
        AssetDatabase.Refresh();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        corners = AssetDatabase.LoadAllAssetsAtPath(Ui + "Cursors/Cursor_04.png").OfType<Sprite>().OrderBy(x => x.name).ToArray();
        foreach (string art in new[] { "Guide_Status.png", "Guide_Controls.png", "Guide_Map.png", "Guide_Buildings.png" })
            if (!MakeSprite(Art + art)) return false;

        if (font == null)
        {
            Debug.LogError("Không thấy " + FontPath);
            return false;
        }
        look = AssetDatabase.LoadAssetAtPath<Material>(LookPath);
        if (look == null)
        {
            look = new Material(font.material);
            look.EnableKeyword("OUTLINE_ON");
            look.SetFloat("_OutlineWidth", 0.2f);
            look.SetColor("_OutlineColor", Ink);
            look.EnableKeyword("UNDERLAY_ON");
            look.SetFloat("_UnderlayOffsetY", -0.6f);
            look.SetColor("_UnderlayColor", Ink);
            AssetDatabase.CreateAsset(look, LookPath);
        }
        return font != null;
    }

    static bool MakeSprite(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
        {
            Debug.LogError("Không thấy ảnh " + path);
            return false;
        }
        if (importer.textureType == TextureImporterType.Sprite && importer.filterMode == FilterMode.Point
            && importer.textureCompression == TextureImporterCompression.Uncompressed) return true;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return true;
    }

    static Transform MenuPanelOf(MainMenu mainMenu)
    {
        if (mainMenu == null) return null;
        var menuPanel = new SerializedObject(mainMenu).FindProperty("menuPanel").objectReferenceValue as GameObject;
        return menuPanel != null ? menuPanel.transform : null;
    }

    static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static Image Picture(string name, Transform parent, string path, Vector2 size)
    {
        Image image = Node(name, parent).gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (image.sprite == null) Debug.LogWarning("Không thấy sprite " + path);
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions alignment)
    {
        var label = Node(text, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        if (look != null) label.fontSharedMaterial = look;
        label.text = text;
        label.fontSize = size;
        label.color = White;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.rectTransform.sizeDelta = new Vector2(900, size * 1.4f);
        return label;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
