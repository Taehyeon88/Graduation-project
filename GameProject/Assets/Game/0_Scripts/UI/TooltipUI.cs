using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//공용 툴팁 한 개 (카드형 / 한 줄 라벨형). 대상 화면 영역을 기준으로 위치·화살표 방향을 정하고, 매 프레임 다시 맞춘다
public class TooltipUI : MonoBehaviour
{
    [Header("구성")]
    [SerializeField] private RectTransform body;
    [SerializeField] private Image bodyImage;
    [SerializeField] private Image arrow;
    [SerializeField] private LayoutElement bodyLayout;
    [SerializeField] private VerticalLayoutGroup bodyGroup;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text tagText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image[] starImages;

    [Header("카드 스킨")]
    [SerializeField] private Sprite cardBody;
    [SerializeField] private Sprite arrowDown;    //위쪽 배치(몸통 아래 가장자리) 화살표
    [SerializeField] private Sprite arrowUp;
    [SerializeField] private Sprite arrowLeft;
    [SerializeField] private Sprite arrowRight;
    [SerializeField] private float cardWidth = 300f;
    [SerializeField] private float cardShadow = 5f;   //몸통 스프라이트 아래쪽 그림자 두께 (보이는 영역에서 제외)
    [SerializeField] private RectOffset cardPadding;
    [SerializeField] private Color cardTextColor = new Color32(0x5A, 0x40, 0x30, 255);
    [SerializeField] private Color tagColor = new Color32(0x8A, 0x6A, 0x52, 255);

    [Header("라벨 스킨")]
    [SerializeField] private Sprite labelBody;
    [SerializeField] private Sprite labelArrow;
    [SerializeField] private RectOffset labelPadding;
    [SerializeField] private Color labelTextColor = new Color32(0xFB, 0xEF, 0xDD, 255);
    [SerializeField] private float labelDelay = 0.4f;

    [Header("공통")]
    [SerializeField] private Sprite filledStar;
    [SerializeField] private Sprite emptyStar;
    [SerializeField] private Color goodColor = new Color32(0x2A, 0x5D, 0xB2, 255);
    [SerializeField] private Color badColor = new Color32(0xB8, 0x32, 0x2D, 255);
    [SerializeField] private float gap = 12f;           //대상 가장자리 ~ 몸통 가장자리 간격 (화살표 포함)
    [SerializeField] private float arrowMargin = 22f;   //화살표가 몸통 모서리에서 최소한 떨어지는 거리
    [SerializeField] private float screenMargin = 8f;   //화면 가장자리 여백

    private Func<Rect> targetProvider;
    private TooltipSide side;
    private TooltipAlign align;
    private bool isLabel;
    private float showTime;

    private void LateUpdate()
    {
        if (targetProvider == null) return;

        canvasGroup.alpha = isLabel && Time.unscaledTime - showTime < labelDelay ? 0f : 1f;   //라벨은 지연 후 표시
        Place();
    }

    //target: 대상의 화면 영역(px, 아래쪽이 yMin)을 돌려주는 함수 — 매 프레임 다시 호출됨
    public void Show(Func<Rect> target, TooltipContent content, TooltipSide side, TooltipAlign align)
    {
        targetProvider = target;
        this.side = side;
        this.align = align;
        isLabel = content.IsLabel;
        showTime = Time.unscaledTime;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();   //같은 캔버스의 상시 말풍선 등 다른 툴팁보다 항상 위에 그림
        Apply(content);
        LayoutRebuilder.ForceRebuildLayoutImmediate(body);
        canvasGroup.alpha = isLabel ? 0f : 1f;
        Place();
    }

    public void Hide()
    {
        targetProvider = null;
        gameObject.SetActive(false);
    }

    private void Apply(TooltipContent content)
    {
        bodyImage.sprite = isLabel ? labelBody : cardBody;
        bodyGroup.padding = isLabel ? labelPadding : cardPadding;
        bodyLayout.preferredWidth = isLabel ? -1f : cardWidth;
        Color textColor = isLabel ? labelTextColor : cardTextColor;

        SetText(titleText, isLabel ? null : content.Title, textColor);
        SetText(tagText, isLabel ? null : content.Tag, tagColor);
        SetText(descriptionText, isLabel ? (string.IsNullOrEmpty(content.Description) ? content.Title : content.Description) : content.Description, textColor);
        SetText(statusText, isLabel ? null : content.Status, content.StatusIsGood ? goodColor : badColor);

        bool showStars = !isLabel && content.Stars != null;
        starImages[0].transform.parent.gameObject.SetActive(showStars);
        for (int i = 0; i < starImages.Length; i++)
        {
            bool filled = showStars && i < content.Stars.Length && content.Stars[i];
            starImages[i].sprite = filled ? filledStar : emptyStar;
        }
    }

    private void SetText(TMP_Text text, string value, Color color)
    {
        bool has = !string.IsNullOrEmpty(value);
        text.gameObject.SetActive(has);
        if (!has) return;

        text.color = color;
        text.SetText(RichTextFormatter.Format(value));
    }

    private void Place()
    {
        Rect target = targetProvider();
        float k = bodyImage.canvas.rootCanvas.scaleFactor;
        float shadow = isLabel ? 0f : cardShadow * k;
        float g = gap * k;
        float margin = screenMargin * k;
        float arrowInset = arrowMargin * k;

        Vector2 size = body.rect.size * k;
        float visibleHeight = size.y - shadow;   //그림자를 뺀 눈에 보이는 높이
        Vector2 visibleSize = new Vector2(size.x, visibleHeight);

        TooltipSide resolved = side;
        if (resolved == TooltipSide.Auto)
            resolved = target.yMax + g + visibleHeight + margin <= Screen.height ? TooltipSide.Above : TooltipSide.Below;

        //보이는 영역의 왼쪽 아래 모서리
        Vector2 min;
        bool vertical = resolved == TooltipSide.Above || resolved == TooltipSide.Below;
        if (vertical)
        {
            min.x = align == TooltipAlign.Start ? target.xMin
                  : align == TooltipAlign.End ? target.xMax - visibleSize.x
                  : target.center.x - visibleSize.x * 0.5f;
            min.y = resolved == TooltipSide.Above ? target.yMax + g : target.yMin - g - visibleHeight;
        }
        else
        {
            min.y = align == TooltipAlign.Start ? target.yMax - visibleHeight
                  : align == TooltipAlign.End ? target.yMin
                  : target.center.y - visibleHeight * 0.5f;
            min.x = resolved == TooltipSide.Left ? target.xMin - g - visibleSize.x : target.xMax + g;
        }
        min.x = Mathf.Clamp(min.x, margin, Mathf.Max(margin, Screen.width - visibleSize.x - margin));
        min.y = Mathf.Clamp(min.y, margin, Mathf.Max(margin, Screen.height - visibleHeight - margin));
        Rect visible = new Rect(min, visibleSize);

        transform.position = new Vector3(visible.center.x, visible.center.y - shadow * 0.5f, 0f);   //몸통(그림자 포함) 중심

        //화살표는 대상 가운데를 가리키되 몸통 모서리에서 떨어지게 (중심은 가장자리 1px 바깥)
        float edge = 1f * k;
        Vector2 arrowPos;
        switch (resolved)
        {
            case TooltipSide.Above:
                arrow.sprite = isLabel ? labelArrow : arrowDown;
                arrowPos = new Vector2(Mathf.Clamp(target.center.x, visible.xMin + arrowInset, visible.xMax - arrowInset), visible.yMin - edge);
                break;
            case TooltipSide.Below:
                arrow.sprite = isLabel ? labelArrow : arrowUp;
                arrowPos = new Vector2(Mathf.Clamp(target.center.x, visible.xMin + arrowInset, visible.xMax - arrowInset), visible.yMax + edge);
                break;
            case TooltipSide.Left:
                arrow.sprite = isLabel ? labelArrow : arrowRight;
                arrowPos = new Vector2(visible.xMax + edge, Mathf.Clamp(target.center.y, visible.yMin + arrowInset, visible.yMax - arrowInset));
                break;
            default:
                arrow.sprite = isLabel ? labelArrow : arrowLeft;
                arrowPos = new Vector2(visible.xMin - edge, Mathf.Clamp(target.center.y, visible.yMin + arrowInset, visible.yMax - arrowInset));
                break;
        }
        arrow.transform.position = new Vector3(arrowPos.x, arrowPos.y, 0f);
    }
}
