using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

//공용 트리 화면을 Art/SharedTree 시안(README·layout.json) 좌표로 StageScene에 만드는 도구 — GrowthTreeBuilder.Build가 호출
//좌표는 모두 1920×1080 화면의 왼쪽 위 기준 (이미지는 2x를 PPU 200으로 임포트해 1x 크기로 보임)
public static class GrowthTreeScreenBuilder
{
    private const string SpriteRoot = "Assets/Game/4_Medias/UI/SharedTree";
    private const string FontPath = "Assets/TextMesh Pro/Fonts/NotoSansKR-Bold SDF.asset";
    private const string TitleMaterialPath = "Assets/TextMesh Pro/Fonts/NotoSansKR-Bold SDF - TreeTitle.mat";
    private const string OutlineMaterialSource = "Assets/TextMesh Pro/Fonts/NotoSansKR-Bold SDF - PromoteButtonOutline.mat";

    private static TMP_FontAsset font;
    private static readonly Color Brown = Hex("#5A4030");
    private static readonly Color LightBrown = Hex("#8A6A52");
    private static readonly Color Cream = Hex("#FBEFDD");

    public static void Build(GrowthNodeUI ui, string[] codes, GrowthNodeData[] assets, bool hideUntilRevealed)
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        SerializedObject uiObject = new(ui);
        GameObject panel = (GameObject)uiObject.FindProperty("panel").objectReferenceValue;
        GameObject confirmPanel = (GameObject)uiObject.FindProperty("confirmPanel").objectReferenceValue;

        //확인 팝업만 남기고 기존 화면 요소(옛 닫기 버튼 포함)를 지운다
        foreach (Transform child in panel.transform.Cast<Transform>().ToList())
            if (child.gameObject != confirmPanel) Object.DestroyImmediate(child.gameObject);

        Image panelImage = panel.GetComponent<Image>() ?? panel.AddComponent<Image>();
        panelImage.sprite = null;
        panelImage.color = Hex("#41443E");
        panelImage.raycastTarget = true;   //뒤쪽 월드 입력을 막는다

        RectTransform screen = Rect("Screen", panel.transform, 0, 0, 1920, 1080);
        screen.SetSiblingIndex(0);

        RectTransform lineRoot = Rect("Lines", screen, 0, 0, 1920, 1080);
        RectTransform nodeRoot = Rect("Nodes", screen, 0, 0, 1920, 1080);

        Dictionary<string, GrowthNodeSlotUI> slotById = BuildNodes(nodeRoot, codes, assets, hideUntilRevealed);
        LineViewData[] lines = BuildLines(lineRoot, slotById);

        BuildBranchTags(screen);
        TMP_Text title = Text(screen, "Title", "공용 트리", 857, 14, 206, 75, 52, Cream, 40);
        title.fontSharedMaterial = TitleMaterial();

        InfoPanel info = BuildInfoPanel(screen);
        BuildLegend(screen);
        Hud hud = BuildHud(screen);
        Button resetButton = BuildResetButton(screen);
        Button exitButton = BuildExitButton(screen);

        confirmPanel.transform.SetAsLastSibling();

        //GrowthNodeUI 연결
        uiObject.FindProperty("settingsButton").objectReferenceValue = hud.Settings;
        uiObject.FindProperty("resetButton").objectReferenceValue = resetButton;
        uiObject.FindProperty("closeButton").objectReferenceValue = exitButton;
        uiObject.FindProperty("starsText").objectReferenceValue = hud.Stars;
        uiObject.FindProperty("totalStarsText").objectReferenceValue = hud.TotalStars;
        WireTopCanvas(uiObject);

        GrowthTreeBuilder.WriteArray(uiObject.FindProperty("slots"), slotById.Values.Where(slot => slot != null).ToArray());
        SerializedProperty lineArray = uiObject.FindProperty("lines");
        lineArray.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            SerializedProperty element = lineArray.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("Image").objectReferenceValue = lines[i].Image;
            element.FindPropertyRelative("From").objectReferenceValue = lines[i].From;
            element.FindPropertyRelative("To").objectReferenceValue = lines[i].To;
            element.FindPropertyRelative("Dashed").boolValue = lines[i].Dashed;
        }

        uiObject.FindProperty("nodeTaken").objectReferenceValue = Load("Nodes", "node_taken");
        uiObject.FindProperty("nodeAvailable").objectReferenceValue = Load("Nodes", "node_available");
        uiObject.FindProperty("nodeLocked").objectReferenceValue = Load("Nodes", "node_locked");
        uiObject.FindProperty("nodeLockedTrait").objectReferenceValue = Load("Nodes", "node_locked_trait");
        string[] states = { "taken", "available", "locked" };
        for (int i = 0; i < 3; i++)
        {
            uiObject.FindProperty("lineSolid").GetArrayElementAtIndex(i).objectReferenceValue = Load("Lines", $"line_{states[i]}");
            uiObject.FindProperty("lineDashed").GetArrayElementAtIndex(i).objectReferenceValue = Load("Lines", $"line_{states[i]}_dashed_tile");
        }

        uiObject.FindProperty("infoTitle").objectReferenceValue = info.Title;
        uiObject.FindProperty("infoTag").objectReferenceValue = info.Tag;
        uiObject.FindProperty("infoTagText").objectReferenceValue = info.TagText;
        uiObject.FindProperty("infoIconFrame").objectReferenceValue = info.IconFrame;
        uiObject.FindProperty("infoIcon").objectReferenceValue = info.Icon;
        uiObject.FindProperty("infoDescription").objectReferenceValue = info.Description;
        uiObject.FindProperty("infoCostRow").objectReferenceValue = info.CostRow;
        uiObject.FindProperty("infoCostText").objectReferenceValue = info.CostText;
        uiObject.FindProperty("infoPrerequisiteRow").objectReferenceValue = info.PrerequisiteRow;
        uiObject.FindProperty("infoPrerequisiteText").objectReferenceValue = info.PrerequisiteText;
        uiObject.FindProperty("infoStatusText").objectReferenceValue = info.Status;
        //폰트에 체크 기호가 없으면 글자로 대신 표시
        uiObject.FindProperty("satisfiedMark").stringValue = font != null && font.HasCharacter('✓', true) ? "✓" : "(충족)";
        uiObject.ApplyModifiedPropertiesWithoutUndo();
    }

    //Nodes
    private static Dictionary<string, GrowthNodeSlotUI> BuildNodes(RectTransform root, string[] codes, GrowthNodeData[] assets, bool hideUntilRevealed)
    {
        Dictionary<string, GrowthNodeSlotUI> slotById = new();
        foreach (GrowthTreeLayout.NodeLayout node in GrowthTreeLayout.Nodes)
        {
            if (node.Shape == "hq")
            {
                BuildHeadquarters(root, node);
                slotById.Add(node.Id, null);
                continue;
            }

            int index = System.Array.IndexOf(codes, node.Id);
            GrowthSlotShape shape = node.Shape switch { "diamond" => GrowthSlotShape.RELIC, "final" => GrowthSlotShape.FINAL, _ => GrowthSlotShape.SQUARE };
            int frameOffset = shape switch { GrowthSlotShape.RELIC => -9, GrowthSlotShape.FINAL => -12, _ => -1 };
            string frameName = shape switch { GrowthSlotShape.RELIC => "node_relic_locked", GrowthSlotShape.FINAL => "node_final_locked", _ => node.Trait ? "node_locked_trait" : "node_locked" };

            GameObject slotObject = new($"Node_{node.Id}", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = (RectTransform)slotObject.transform;
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(node.Size, node.Size);
            rect.anchoredPosition = new Vector2(node.X + node.Size * 0.5f, -(node.Y + node.Size * 0.5f));

            Image hit = slotObject.GetComponent<Image>();
            hit.color = Color.clear;   //클릭·호버를 받는 노드 상자
            Button button = slotObject.GetComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            Image frame = Picture($"Frame", rect, Load("Nodes", frameName), node.X + frameOffset, node.Y + frameOffset, node.X, node.Y);
            Image icon = Picture("Icon", rect, Load("Icons", node.IconAsset), node.IconX, node.IconY, node.X, node.Y);
            icon.color = Hex("#3E413B");
            if (node.TierAsset != null) Picture("Tier", rect, Load("Nodes", node.TierAsset), node.TierX, node.TierY, node.X, node.Y);
            if (node.Trait) Picture("TraitDot", rect, Load("Nodes", "node_trait_dot"), node.DotX, node.DotY, node.X, node.Y);

            //호버 테두리: 사각 노드만 (시안 선택 테두리 규칙 — 노드 상자 기준 -10, -10). 평소엔 꺼 둔다
            Image ring = null;
            if (shape == GrowthSlotShape.SQUARE)
            {
                ring = Picture("HoverRing", rect, Load("Nodes", "node_hover_ring"), node.X - 10, node.Y - 10, node.X, node.Y);
                ring.gameObject.SetActive(false);
            }

            GrowthNodeSlotUI slot = slotObject.AddComponent<GrowthNodeSlotUI>();
            SerializedObject slotSerialized = new(slot);
            slotSerialized.FindProperty("node").objectReferenceValue = assets[index];
            slotSerialized.FindProperty("button").objectReferenceValue = button;
            slotSerialized.FindProperty("frame").objectReferenceValue = frame;
            slotSerialized.FindProperty("icon").objectReferenceValue = icon;
            slotSerialized.FindProperty("shape").enumValueIndex = (int)shape;
            slotSerialized.FindProperty("isTrait").boolValue = node.Trait;
            slotSerialized.FindProperty("hoverRing").objectReferenceValue = ring;
            slotSerialized.FindProperty("infoIcon").objectReferenceValue = Load("Icons", node.IconAsset.Substring(0, node.IconAsset.LastIndexOf('_')) + "_44");
            slotSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (node.Id is "K1" or "K2")
            {
                SerializedObject target = new(slotObject.AddComponent<TutorialTarget>());
                target.FindProperty("id").stringValue = $"growth_node_{node.Id.ToLowerInvariant()}";
                target.FindProperty("hideUntilRevealed").boolValue = hideUntilRevealed;
                target.ApplyModifiedPropertiesWithoutUndo();
            }
            slotById.Add(node.Id, slot);
        }
        return slotById;
    }

    private static void BuildHeadquarters(RectTransform root, GrowthTreeLayout.NodeLayout node)
    {
        RectTransform rect = Rect("Headquarters", root, node.X, node.Y, node.Size, node.Size);
        Picture("Frame", rect, Load("Nodes", "node_hq_taken"), node.X - 1, node.Y - 1, node.X, node.Y);
        Image icon = Picture("Icon", rect, Load("Icons", node.IconAsset), node.IconX, node.IconY, node.X, node.Y);
        icon.color = Cream;
    }

    //Lines — 선 끝은 노드 가운데까지 가고 노드에 가려진다. 최종 노드(X)는 선 없이 태그로 조건을 알린다
    private struct LineViewData
    {
        public Image Image;
        public GrowthNodeSlotUI From, To;
        public bool Dashed;
    }

    private static LineViewData[] BuildLines(RectTransform root, Dictionary<string, GrowthNodeSlotUI> slotById)
    {
        Dictionary<string, GrowthTreeLayout.NodeLayout> layoutById = GrowthTreeLayout.Nodes.ToDictionary(node => node.Id);
        List<LineViewData> result = new();
        foreach ((string from, string to) in GrowthTreeLayout.Lines)
        {
            GrowthTreeLayout.NodeLayout a = layoutById[from], b = layoutById[to];
            bool dashed = a.Shape is "diamond" or "final" || b.Shape is "diamond" or "final";
            Vector2 start = new(a.X + a.Size * 0.5f, a.Y + a.Size * 0.5f);
            Vector2 end = new(b.X + b.Size * 0.5f, b.Y + b.Size * 0.5f);
            Vector2 delta = new(end.x - start.x, -(end.y - start.y));   //화면 아래 방향이 +y라 뒤집는다

            GameObject lineObject = new($"Line_{from}_{to}", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)lineObject.transform;
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2((start.x + end.x) * 0.5f, -(start.y + end.y) * 0.5f);
            rect.sizeDelta = new Vector2(delta.magnitude, 4f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

            Image image = lineObject.GetComponent<Image>();
            image.sprite = Load("Lines", dashed ? "line_locked_dashed_tile" : "line_locked");
            image.type = dashed ? Image.Type.Tiled : Image.Type.Sliced;
            image.raycastTarget = false;
            result.Add(new LineViewData { Image = image, From = slotById[from], To = slotById[to], Dashed = dashed });
        }
        return result.ToArray();
    }

    //Tags
    private static void BuildBranchTags(RectTransform screen)
    {
        (string label, int x, int y, int width, int textX, int textY, int textW)[] tags =
        {
            ("전술·자원", 862, 186, 122, 881, 190, 85),
            ("딜러", 1095, 357, 74, 1114, 361, 37),
            ("탱커", 208, 373, 74, 227, 377, 37),
            ("서포터", 877, 875, 92, 896, 879, 55),
        };
        foreach (var tag in tags)
        {
            Image image = Picture($"Tag_{tag.label}", screen, Load("Frames", "tag_branch"), tag.x, tag.y, 0, 0, tag.width);
            Text(screen, $"TagText_{tag.label}", tag.label, tag.textX, tag.textY, tag.textW, 29, 20, Brown);
        }

        Picture("Tag_Relics", screen, Load("Frames", "tag_dark"), 1081, 141, 0, 0);
        Text(screen, "TagText_Relics", "유물 3개를 모두 열면", 1095, 144, 141, 24, 16, Cream);
    }

    //Info panel (호버한 노드)
    private class InfoPanel
    {
        public TMP_Text Title, TagText, Description, CostText, PrerequisiteText, Status;
        public RectTransform Tag;
        public GameObject IconFrame, CostRow, PrerequisiteRow;
        public Image Icon;
    }

    private static InfoPanel BuildInfoPanel(RectTransform screen)
    {
        InfoPanel info = new();
        Picture("InfoPanel", screen, Load("Frames", "panel_info"), 1503, 111, 0, 0);

        info.Title = Text(screen, "InfoTitle", "공용 트리", 1527, 122, 340, 54, 30, Brown, 0, TextAlignmentOptions.MidlineLeft);
        info.Title.enableAutoSizing = true;
        info.Title.fontSizeMin = 18f;
        info.Title.fontSizeMax = 30f;

        //머리띠 태그: 오른쪽 끝(1874)을 고정하고 글자 폭에 맞춰 왼쪽으로 늘린다 (폭은 GrowthNodeUI가 정함)
        Image tag = Picture("InfoTag", screen, Load("Frames", "tag_info_header"), 1732, 134, 0, 0);
        tag.rectTransform.pivot = new Vector2(1f, 1f);
        tag.rectTransform.anchoredPosition = new Vector2(1874f, -134f);
        info.Tag = tag.rectTransform;
        info.TagText = Text(tag.rectTransform, "TagText", "딜러 · 특성 강화", 0, 0, 142, 33, 16, Brown, 0);
        Stretch(info.TagText.rectTransform);

        Image iconFrame = Picture("InfoIconFrame", screen, Load("Frames", "info_icon_frame"), 1526, 203, 0, 0);
        info.IconFrame = iconFrame.gameObject;
        info.Icon = Picture("InfoIcon", screen, Load("Icons", "icon_charge_44"), 1551, 219, 0, 0);
        info.Icon.color = Brown;
        info.Icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);   //크기가 다른 아이콘을 칸 가운데(1565, 240)에 맞춘다
        info.Icon.rectTransform.anchoredPosition = new Vector2(1565f, -240f);
        info.Icon.preserveAspect = true;

        info.Description = Text(screen, "InfoDescription", "", 1619, 214, 251, 82, 18, Brown, 0, TextAlignmentOptions.TopLeft);
        info.Description.textWrappingMode = TextWrappingModes.Normal;
        info.Description.enableAutoSizing = true;
        info.Description.fontSizeMin = 13f;
        info.Description.fontSizeMax = 18f;

        RectTransform costRow = Rect("InfoCostRow", screen, 1527, 311, 200, 32);
        info.CostRow = costRow.gameObject;
        Text(costRow, "Label", "비용", 0, 3, 33, 26, 18, LightBrown, 0);
        Picture("Star", costRow, Load("Icons", "icon_star_filled_26"), 1591, 314, 1527, 311);
        info.CostText = Text(costRow, "Value", "1", 94, 0, 13, 32, 22, Brown, 0, TextAlignmentOptions.MidlineLeft);

        RectTransform prerequisiteRow = Rect("InfoPrerequisiteRow", screen, 1527, 353, 350, 28);
        info.PrerequisiteRow = prerequisiteRow.gameObject;
        Text(prerequisiteRow, "Label", "선행", 0, 1, 33, 26, 18, LightBrown, 0);
        info.PrerequisiteText = Text(prerequisiteRow, "Value", "", 64, 0, 285, 28, 17, Brown, 0, TextAlignmentOptions.MidlineLeft);
        info.PrerequisiteText.enableAutoSizing = true;
        info.PrerequisiteText.fontSizeMin = 12f;
        info.PrerequisiteText.fontSizeMax = 17f;

        //시안의 "찍기" 버튼 자리 — 클릭 구매라 버튼 대신 안내 문구
        info.Status = Text(screen, "InfoStatus", "", 1526, 398, 348, 79, 20, LightBrown, 0);
        info.Status.textWrappingMode = TextWrappingModes.Normal;
        info.Status.enableAutoSizing = true;
        info.Status.fontSizeMin = 14f;
        info.Status.fontSizeMax = 20f;
        return info;
    }

    //Legend
    private static void BuildLegend(RectTransform screen)
    {
        Picture("LegendPanel", screen, Load("Frames", "panel_legend"), 1503, 639, 0, 0);
        Picture("LegendTaken", screen, Load("Frames", "legend_taken"), 1528, 661, 0, 0);
        Picture("LegendAvailable", screen, Load("Frames", "legend_available"), 1704, 661, 0, 0);
        Picture("LegendLocked", screen, Load("Frames", "legend_locked"), 1528, 704, 0, 0);
        Picture("LegendRelic", screen, Load("Frames", "legend_relic"), 1705, 705, 0, 0);
        Picture("LegendTrait", screen, Load("Frames", "legend_trait"), 1532, 751, 0, 0);
        Text(screen, "LegendTakenText", "찍음", 1567, 661, 37, 29, 20, Brown);
        Text(screen, "LegendAvailableText", "찍을 수 있음", 1743, 661, 103, 29, 20, Brown);
        Text(screen, "LegendLockedText", "잠김", 1567, 704, 37, 29, 20, Brown);
        Text(screen, "LegendRelicText", "유물 (별 3)", 1743, 704, 93, 29, 20, Brown);
        Text(screen, "LegendTraitText", "특성 강화 (영웅이 덱에 있을 때)", 1567, 747, 264, 29, 20, Brown);
    }

    //HUD
    private class Hud
    {
        public Button Settings;
        public TMP_Text Stars, TotalStars;
    }

    private static Hud BuildHud(RectTransform screen)
    {
        Hud hud = new();
        Image settings = Picture("SettingsButton", screen, Load("Buttons", "btn_settings"), 19, 29, 0, 0);
        settings.raycastTarget = true;
        hud.Settings = AddButton(settings);

        Picture("StarPill", screen, Load("Frames", "pill_topbar_tree"), 87, 29, 0, 0);
        Picture("StarIcon", screen, Load("Icons", "icon_star_filled_38"), 104, 40, 0, 0);
        hud.Stars = Text(screen, "StarsText", "0", 147, 40, 15, 37, 26, Brown, 6, TextAlignmentOptions.MidlineLeft);
        hud.TotalStars = Text(screen, "TotalStarsText", "/ 0", 168, 45, 33, 26, 18, LightBrown, 6, TextAlignmentOptions.MidlineLeft);
        hud.TotalStars.textWrappingMode = TextWrappingModes.NoWrap;
        return hud;
    }

    private static Button BuildResetButton(RectTransform screen)
    {
        Image image = Picture("ResetButton", screen, Load("Buttons", "btn_reset"), 25, 959, 0, 0);
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;
        Button button = AddButton(image);
        ColorBlock colors = button.colors;
        colors.disabledColor = Hex("#9A9A9A");
        button.colors = colors;

        Picture("ResetIcon", image.rectTransform, Load("Icons", "icon_reset_40"), 47, 982, 25, 959);
        Text(image.rectTransform, "Label", "초기화", 95 - 25, 976 - 959, 88, 46, 32, Brown);
        Image free = Picture("FreeTag", image.rectTransform, Load("Frames", "tag_free"), 194 - 25, 985 - 959, 0, 0);
        Text(free.rectTransform, "Label", "무료", 206 - 194, 988 - 985, 28, 21, 15, Brown);
        return button;
    }

    //나가기 버튼 — 시안에 없어 초기화 버튼과 같은 틀(btn_reset)을 오른쪽 옆에 두고 글자만 넣는다
    private static Button BuildExitButton(RectTransform screen)
    {
        const float x = 25f + 238f + 16f;
        Image image = Picture("ExitButton", screen, Load("Buttons", "btn_reset"), x, 959, 0, 0);
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;
        Button button = AddButton(image);
        Text(image.rectTransform, "Label", "나가기", 0, 17, 238, 46, 32, Brown, 0);
        return button;
    }

    private static void WireTopCanvas(SerializedObject uiObject)
    {
        GameObject top = GameObject.Find("Top Canvas");
        if (top == null)
        {
            Debug.LogWarning("[GrowthTree] Top Canvas를 찾지 못해 유물 칸 노출을 연결하지 않았습니다.");
            return;
        }

        uiObject.FindProperty("topCanvas").objectReferenceValue = top.GetComponent<Canvas>();
    }

    //Helpers
    private static Sprite Load(string folder, string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteRoot}/{folder}/{name}.png");
        if (sprite == null) Debug.LogError($"[GrowthTree] 스프라이트를 찾지 못했습니다: {folder}/{name}");
        return sprite;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    //왼쪽 위 기준 좌표로 놓는 빈 칸 (부모 안 상대 좌표)
    private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        GameObject go = new(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    //스프라이트를 1x 크기(2x 이미지의 절반)로 놓는다. 좌표는 화면 기준이고 originX/Y만큼 빼서 부모 안 상대 좌표로 바꾼다 (width > 0이면 가로를 늘림, 9-slice용)
    private static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float originX, float originY, float width = 0f)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x - originX, -(y - originY));
        Vector2 size = sprite.rect.size * 0.5f;
        rect.sizeDelta = new Vector2(width > 0f ? width : size.x, size.y);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    //박스 가운데에 글자를 놓는다 (측정 박스가 글자에 딱 붙어 있어 좌우로 padding을 넉넉히 줌). 줄바꿈은 끄고 넘치면 그대로 보여 준다
    private static TMP_Text Text(Transform parent, string name, string text, float x, float y, float width, float height, float size, Color color,
        float padding = 20f, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        RectTransform rect = Rect(name, parent, x - padding, y, width + padding * 2f, height);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Button AddButton(Image image)
    {
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        SerializedObject interaction = new(image.gameObject.AddComponent<ButtonInteractionUI>());
        interaction.FindProperty("button").objectReferenceValue = button;
        interaction.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    //제목 "공용 트리": 크림색 글자 + 갈색 외곽선 + 아래 그림자 (버튼 글자용 외곽선 재질을 복사해 색만 바꾼다)
    private static Material TitleMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
        if (material == null)
        {
            AssetDatabase.CopyAsset(OutlineMaterialSource, TitleMaterialPath);
            material = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
        }
        material.SetColor("_FaceColor", Cream);
        material.SetColor("_OutlineColor", Brown);
        material.SetFloat("_OutlineWidth", 0.2f);
        material.SetColor("_UnderlayColor", Brown);
        material.SetFloat("_UnderlayOffsetY", -0.2f);
        EditorUtility.SetDirty(material);
        return material;
    }
}
