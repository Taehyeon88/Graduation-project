using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//상태효과 툴팁: 효과마다 카드 한 장(구분 띠 + 아이콘·이름·중첩 칩·태그 + 본문 + 점선 + 꼬리 줄)을 위아래로 쌓아 상태 아이콘 옆에 붙임.
//카드 구조는 코드로 만들고 스프라이트·폰트만 인스펙터에서 받음 (Tooltip Canvas 아래에 둠)
public class StatusTooltipUI : MonoBehaviour
{
    public readonly struct Entry
    {
        public readonly StatusEffectData Data;
        public readonly int Stack;

        public Entry(StatusEffectData data, int stack)
        {
            Data = data;
            Stack = stack;
        }
    }

    public const int MaxCards = 3;   //넘으면 "외 N개" 줄

    private const float MaxWidth = 310f;
    private const float MinWidth = 190f;
    private const float CardSpacing = 6f;
    private const float CardShadow = 5f;      //카드 스프라이트 아래쪽 그림자 두께 (보이는 영역에서 제외)
    private const float Gap = 12f;            //대상 가장자리 ~ 카드 가장자리 간격 (화살표 포함)
    private const float ArrowInset = 22f;     //화살표가 카드 모서리에서 최소한 떨어지는 거리
    private const float ScreenMargin = 8f;
    private const float TrailSpacing = 38f;   //카드와 먼 아이콘을 잇는 화살표 머리 간격 (화살 24 + 틈 14)
    private const float BandWidth = 6f;
    private const float BorderInset = 3f;     //카드 테두리 두께 (띠가 안쪽에 놓이도록)
    private const float HighlightScale = 34f / 24f;   //강조 링 스프라이트: 아이콘 지름 24 대비 전체 34
    private const float ShowFade = 0.1f;
    private const float HideFade = 0.08f;

    private static RectOffset CardPadding => new(20, 14, 12, 12 + (int)CardShadow);   // 필드 초기화는 MonoBehaviour 생성자 시점에 실행돼 RectOffset을 못 쓰므로 프로퍼티로
    private static readonly Color BuffColor = new Color32(0x4A, 0x7B, 0xD0, 255);
    private static readonly Color DebuffColor = new Color32(0xE8, 0x57, 0x4A, 255);
    private static readonly Color BodyColor = new Color32(0x3A, 0x27, 0x23, 255);
    private static readonly Color FooterColor = new Color32(0x8A, 0x6A, 0x52, 255);
    private static readonly Color ChipTextColor = new Color32(0xF2, 0xB3, 0x3D, 255);

    [Header("Skin")]
    [SerializeField] private Sprite cardSprite;        //tooltip_card (9-slice)
    [SerializeField] private Sprite bandSprite;        //tooltip_band_left (흰색, 색은 코드로)
    [SerializeField] private Sprite chipSprite;        //chip_stack
    [SerializeField] private Sprite tagSprite;         //tag_pill (흰색, 색은 코드로)
    [SerializeField] private Sprite dividerSprite;     //divider_dotted (타일링)
    [SerializeField] private Sprite highlightSprite;   //icon_status_highlight
    [SerializeField] private Sprite arrowLeft;         //카드가 대상 오른쪽에 있을 때 (화살표가 왼쪽을 가리킴)
    [SerializeField] private Sprite arrowRight;        //카드가 대상 왼쪽에 있을 때
    [SerializeField] private TMP_FontAsset font;       //NotoSansKR-Bold SDF
    [SerializeField] private TMP_FontAsset numberFont; //NotoSansKR-Black SDF (중첩 칩 숫자, 비우면 font)

    [Header("Text Size")]
    [SerializeField] private float titleSize = 17f;
    [SerializeField] private float bodySize = 15f;
    [SerializeField] private float footerSize = 12f;
    [SerializeField] private float chipSize = 12f;
    [SerializeField] private float iconSize = 22f;

    private class Card
    {
        public RectTransform Root;
        public LayoutElement Layout;
        public Image Band;
        public Image Icon;
        public TMP_Text Title;
        public GameObject Chip;
        public TMP_Text ChipText;
        public Image TagImage;
        public TMP_Text TagText;
        public TMP_Text Description;
        public GameObject Divider;
        public TMP_Text Footer;
    }

    private readonly List<Card> cards = new();
    private RectTransform stack;
    private RectTransform moreCard;
    private TMP_Text moreText;
    private Image arrow;
    private RectTransform trailRoot;
    private readonly List<Image> trail = new();
    private RectTransform highlight;
    private CanvasGroup group;
    private Canvas canvas;

    private Func<Rect?> targetProvider;
    private Func<Rect> avoidProvider;
    private bool highlightTarget;
    private bool isVisible;
    private bool isBuilt;

    private void OnDisable()
    {
        if (group != null) group.DOKill();
        isVisible = false;
        targetProvider = null;
        avoidProvider = null;
    }

    private void LateUpdate()
    {
        if (targetProvider != null) Place();
    }

    //Publics
    //entries 앞쪽 MaxCards장만 그리고, extraCount > 0이면 "외 N개" 줄을 붙임.
    //target: 대상(상태 아이콘)의 화면 영역을 돌려주는 함수 — 매 프레임 호출, null을 돌려주면 숨김. highlightIcon: 대상에 주황 강조 링
    //avoid: 카드가 가리면 안 되는 영역(그리드 전체) — 카드는 이 영역 바깥 왼쪽(자리가 없으면 오른쪽)에 놓임
    public void Show(IReadOnlyList<Entry> entries, int extraCount, Func<Rect?> target, Func<Rect> avoid, bool highlightIcon)
    {
        Build();

        targetProvider = target;
        avoidProvider = avoid;
        highlightTarget = highlightIcon;

        int count = Mathf.Min(entries.Count, MaxCards);
        float width = 0f;
        for (int i = 0; i < count; i++)
        {
            while (i >= cards.Count) cards.Add(CreateCard());
            Card card = cards[i];
            Fill(card, entries[i]);
            card.Root.gameObject.SetActive(true);
            width = Mathf.Max(width, MeasureWidth(card));
        }
        for (int i = count; i < cards.Count; i++)
            cards[i].Root.gameObject.SetActive(false);

        width = Mathf.Clamp(width, MinWidth, MaxWidth);
        for (int i = 0; i < count; i++)
            cards[i].Layout.preferredWidth = width;

        moreCard.gameObject.SetActive(extraCount > 0);
        if (extraCount > 0) moreText.SetText($"외 {extraCount}개");

        highlight.gameObject.SetActive(highlightTarget && highlightSprite != null);

        bool wasVisible = isVisible;
        isVisible = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();   //같은 캔버스의 다른 툴팁보다 위에 그림
        LayoutRebuilder.ForceRebuildLayoutImmediate(stack);

        group.DOKill();
        if (!wasVisible)
        {
            group.alpha = 0f;
            group.DOFade(1f, ShowFade).SetUpdate(true);
        }
        else
        {
            group.alpha = 1f;   //내용만 바뀔 때는 사라짐 없이 교체
        }

        Place();
    }

    public void Hide()
    {
        if (!isVisible) return;

        isVisible = false;
        targetProvider = null;
        group.DOKill();
        group.DOFade(0f, HideFade).SetUpdate(true).OnComplete(() =>
        {
            if (!isVisible) gameObject.SetActive(false);
        });
    }

    //Privates
    private void Build()
    {
        if (isBuilt) return;
        isBuilt = true;

        canvas = GetComponentInParent<Canvas>().rootCanvas;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;   //호버를 가로채지 않음
        group.interactable = false;

        stack = NewRect("Stack", transform);
        stack.anchorMin = Vector2.zero;
        stack.anchorMax = Vector2.zero;
        stack.pivot = Vector2.zero;
        VerticalLayoutGroup stackGroup = stack.gameObject.AddComponent<VerticalLayoutGroup>();
        stackGroup.spacing = CardSpacing;
        stackGroup.childAlignment = TextAnchor.UpperLeft;
        stackGroup.childControlWidth = true;
        stackGroup.childControlHeight = true;
        stackGroup.childForceExpandWidth = false;
        stackGroup.childForceExpandHeight = false;
        ContentSizeFitter fitter = stack.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        moreCard = NewRect("More", stack);
        NewImage(moreCard, cardSprite, Image.Type.Sliced, Color.white);
        HorizontalLayoutGroup moreGroup = moreCard.gameObject.AddComponent<HorizontalLayoutGroup>();
        moreGroup.padding = new RectOffset(16, 14, 8, 8 + (int)CardShadow);
        moreGroup.childControlWidth = true;
        moreGroup.childControlHeight = true;
        moreGroup.childForceExpandWidth = false;
        moreGroup.childForceExpandHeight = false;
        moreText = NewText("Text", moreCard, footerSize, FooterColor, font, TextWrappingModes.NoWrap);

        trailRoot = NewRect("Trail", transform);

        arrow = NewImage(NewRect("Arrow", transform), arrowRight, Image.Type.Simple, Color.white);
        if (arrowRight != null) arrow.SetNativeSize();

        highlight = NewRect("Highlight", transform);
        NewImage(highlight, highlightSprite, Image.Type.Simple, Color.white);
    }

    private Card CreateCard()
    {
        Card card = new();

        card.Root = NewRect("Card", stack);
        NewImage(card.Root, cardSprite, Image.Type.Sliced, Color.white);
        VerticalLayoutGroup body = card.Root.gameObject.AddComponent<VerticalLayoutGroup>();
        body.padding = CardPadding;
        body.spacing = 6f;
        body.childAlignment = TextAnchor.UpperLeft;
        body.childControlWidth = true;
        body.childControlHeight = true;
        body.childForceExpandWidth = true;
        body.childForceExpandHeight = false;
        card.Layout = card.Root.gameObject.AddComponent<LayoutElement>();
        card.Root.SetSiblingIndex(moreCard.GetSiblingIndex());   //"외 N개"는 항상 맨 아래

        //왼쪽 구분 띠 (레이아웃에서 제외, 테두리 안쪽에 맞춤)
        RectTransform band = NewRect("Band", card.Root);
        card.Band = NewImage(band, bandSprite, Image.Type.Sliced, Color.white);
        band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        band.anchorMin = new Vector2(0f, 0f);
        band.anchorMax = new Vector2(0f, 1f);
        band.pivot = new Vector2(0f, 0.5f);
        band.sizeDelta = new Vector2(BandWidth, -(BorderInset + BorderInset + CardShadow));
        band.anchoredPosition = new Vector2(BorderInset, (CardShadow) * 0.5f);

        //제목 줄: 아이콘 + 이름 + 중첩 칩 + 태그
        RectTransform titleRow = NewRect("TitleRow", card.Root);
        HorizontalLayoutGroup row = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 6f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        RectTransform iconRect = NewRect("Icon", titleRow);
        card.Icon = NewImage(iconRect, null, Image.Type.Simple, Color.white);
        card.Icon.preserveAspect = true;
        LayoutElement iconLayout = iconRect.gameObject.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = iconSize;
        iconLayout.preferredHeight = iconSize;

        card.Title = NewText("Title", titleRow, titleSize, BodyColor, font, TextWrappingModes.NoWrap);
        card.Title.fontStyle = FontStyles.Bold;
        card.Title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        RectTransform chip = NewRect("Chip", titleRow);
        card.Chip = chip.gameObject;
        NewImage(chip, chipSprite, Image.Type.Sliced, Color.white);
        HorizontalLayoutGroup chipGroup = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        chipGroup.padding = new RectOffset(8, 8, 2, 2);
        chipGroup.childControlWidth = true;
        chipGroup.childControlHeight = true;
        chipGroup.childForceExpandWidth = false;
        chipGroup.childForceExpandHeight = false;
        card.ChipText = NewText("Text", chip, chipSize, ChipTextColor, numberFont != null ? numberFont : font, TextWrappingModes.NoWrap);

        RectTransform tag = NewRect("Tag", titleRow);
        card.TagImage = NewImage(tag, tagSprite, Image.Type.Sliced, Color.white);
        HorizontalLayoutGroup tagGroup = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        tagGroup.padding = new RectOffset(9, 9, 2, 2);
        tagGroup.childControlWidth = true;
        tagGroup.childControlHeight = true;
        tagGroup.childForceExpandWidth = false;
        tagGroup.childForceExpandHeight = false;
        card.TagText = NewText("Text", tag, chipSize, Color.white, font, TextWrappingModes.NoWrap);

        card.Description = NewText("Description", card.Root, bodySize, BodyColor, font, TextWrappingModes.Normal);

        RectTransform divider = NewRect("Divider", card.Root);
        card.Divider = divider.gameObject;
        NewImage(divider, dividerSprite, Image.Type.Tiled, Color.white);
        divider.gameObject.AddComponent<LayoutElement>().preferredHeight = 2f;

        card.Footer = NewText("Footer", card.Root, footerSize, FooterColor, font, TextWrappingModes.Normal);
        return card;
    }

    private void Fill(Card card, Entry entry)
    {
        StatusEffectData data = entry.Data;
        Color accent = data.IsDebuff ? DebuffColor : BuffColor;

        card.Band.color = accent;
        card.Icon.sprite = data.spriteImage;
        card.Icon.enabled = data.spriteImage != null;
        card.Title.SetText(data.name);

        card.Chip.SetActive(entry.Stack > 0);
        card.ChipText.SetText($"x{entry.Stack}");

        card.TagImage.color = accent;
        card.TagText.SetText(data.IsDebuff ? "디버프" : "버프");

        card.Description.SetText(RichTextFormatter.Format(data.Discription));

        bool hasFooter = !string.IsNullOrEmpty(data.ExpireText);
        card.Divider.SetActive(hasFooter);
        card.Footer.gameObject.SetActive(hasFooter);
        if (hasFooter) card.Footer.SetText(data.ExpireText);
    }

    //카드 내용에 맞는 폭 (제목 줄, 본문, 꼬리 줄 중 가장 긴 것 + 좌우 여백, 최대 폭까지)
    private float MeasureWidth(Card card)
    {
        float inner = MaxWidth - CardPadding.left - CardPadding.right;

        float title = card.Title.GetPreferredValues(card.Title.text).x;
        float titleRow = iconSize + 6f + title;
        if (card.Chip.activeSelf) titleRow += 6f + card.ChipText.GetPreferredValues(card.ChipText.text).x + 16f;
        titleRow += 6f + card.TagText.GetPreferredValues(card.TagText.text).x + 18f;

        float description = card.Description.GetPreferredValues(card.Description.text, inner, 0f).x;
        float footer = card.Footer.gameObject.activeSelf ? card.Footer.GetPreferredValues(card.Footer.text, inner, 0f).x : 0f;

        return Mathf.Max(titleRow, description, footer) + CardPadding.left + CardPadding.right;
    }

    //가로: 그리드(avoid) 바깥 왼쪽, 자리가 모자라면 오른쪽 — 유닛을 가리지 않음. 세로: 아이콘 줄 높이에 맞추되 화면 안으로 밀고 화살표만 대상을 따라감
    private void Place()
    {
        Rect? provided = targetProvider();
        if (!provided.HasValue)
        {
            Hide();
            return;
        }

        Rect target = provided.Value;
        Rect avoid = avoidProvider();
        float k = canvas.scaleFactor;
        float shadow = CardShadow * k;
        float gap = Gap * k;
        float margin = ScreenMargin * k;
        float arrowInset = ArrowInset * k;

        Vector2 size = stack.rect.size * k;
        float visibleHeight = size.y - shadow;

        bool onLeft = avoid.xMin - gap - size.x >= margin;
        float x = onLeft ? avoid.xMin - gap - size.x : avoid.xMax + gap;
        x = Mathf.Clamp(x, margin, Mathf.Max(margin, Screen.width - size.x - margin));
        float visibleMinY = Mathf.Clamp(target.center.y - visibleHeight * 0.5f, margin, Mathf.Max(margin, Screen.height - visibleHeight - margin));

        stack.position = new Vector3(x, visibleMinY - shadow, 0f);

        float arrowY = Mathf.Clamp(target.center.y, visibleMinY + arrowInset, visibleMinY + visibleHeight - arrowInset);
        arrow.sprite = onLeft ? arrowRight : arrowLeft;
        arrow.transform.position = new Vector3(onLeft ? x + size.x + k : x - k, arrowY, 0f);

        //카드가 아이콘에서 멀면 화살표 끝에서 아이콘까지 같은 화살표 머리를 점점이 이어 놓음
        float tipX = onLeft ? x + size.x + gap : x - gap;
        float endX = onLeft ? target.xMin - 4f * k : target.xMax + 4f * k;
        float length = onLeft ? endX - tipX : tipX - endX;
        float spacing = TrailSpacing * k;
        float headHalf = arrow.rectTransform.sizeDelta.x * 0.5f * k;
        int trailCount = length > 0f ? Mathf.Max(0, Mathf.FloorToInt((length - headHalf) / spacing)) : 0;
        while (trail.Count < trailCount)
        {
            Image head = NewImage(NewRect("Head", trailRoot), arrow.sprite, Image.Type.Simple, Color.white);
            head.rectTransform.sizeDelta = arrow.rectTransform.sizeDelta;
            trail.Add(head);
        }
        for (int i = 0; i < trail.Count; i++)
        {
            bool used = i < trailCount;
            trail[i].gameObject.SetActive(used);
            if (!used) continue;

            trail[i].sprite = arrow.sprite;
            trail[i].transform.position = new Vector3(tipX + (onLeft ? 1f : -1f) * spacing * (i + 0.5f), arrowY, 0f);
        }

        if (highlight.gameObject.activeSelf)
        {
            float side = Mathf.Max(target.width, target.height) * HighlightScale / k;
            highlight.sizeDelta = new Vector2(side, side);
            highlight.position = new Vector3(target.center.x, target.center.y, 0f);
        }
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image NewImage(RectTransform rect, Sprite sprite, Image.Type type, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, float size, Color color, TMP_FontAsset fontAsset, TextWrappingModes wrapping)
    {
        TextMeshProUGUI text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = fontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = wrapping;
        text.raycastTarget = false;
        return text;
    }
}
