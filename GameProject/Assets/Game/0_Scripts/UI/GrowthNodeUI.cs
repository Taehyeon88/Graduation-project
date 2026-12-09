using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//스테이지 선택 씬의 공용 트리 화면 (Art/SharedTree 시안): 본부 중심 노드 그물 · 노드 클릭 = 1레벨 구매 · 호버 = 우측 패널에 효과·선행 조건 · 전체 초기화
//슬롯·연결선·패널은 GrowthTreeBuilder가 씬에 만들어 두고, 여기서는 상태에 맞게 스프라이트·색만 바꾼다 (규칙 판단·실행은 GrowthNodeSystem)
public class GrowthNodeUI : MonoBehaviour
{
    private const int NodeHoverSoundId = 3008;   //공용 트리 노드 호버음
    private const string TopStatusName = "DisPlayUI";

    private enum Visual { TAKEN, AVAILABLE, LOCKED }

    [System.Serializable]
    private class LineView
    {
        public Image Image;
        public GrowthNodeSlotUI From;   //null이면 본부
        public GrowthNodeSlotUI To;
        public bool Dashed;             //한쪽이 유물·최종 마름모
    }

    [SerializeField] private Button openButton;   //화면 열기 (항상 표시)
    [SerializeField] private Button[] lockedOpenButtons;   //공용 트리 화면이 열려 있는 동안 비활성화할 다른 화면의 열기 버튼 (영웅 승급)
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button resetButton;

    [Header("좌상단 HUD")]
    [SerializeField] private TMP_Text starsText;        //남은 별
    [SerializeField] private TMP_Text totalStarsText;   //"/ 획득한 별"
    [SerializeField] private Canvas topCanvas;          //유물 칸이 있는 Top Canvas — 열려 있는 동안 패널 위로 올려 유물 칸만 보이게 함
    [SerializeField] private int topCanvasOpenOrder = 92;

    [Header("트리")]
    [SerializeField] private GrowthNodeSlotUI[] slots;
    [SerializeField] private LineView[] lines;

    [Header("노드 틀 (상태별)")]
    [SerializeField] private Sprite nodeTaken;
    [SerializeField] private Sprite nodeAvailable;
    [SerializeField] private Sprite nodeLocked;
    [SerializeField] private Sprite nodeLockedTrait;
    [SerializeField] private Color iconTakenColor = new(0.984f, 0.937f, 0.867f, 1f);       //#FBEFDD
    [SerializeField] private Color iconAvailableColor = new(0.353f, 0.251f, 0.188f, 1f);   //#5A4030
    [SerializeField] private Color iconLockedColor = new(0.243f, 0.255f, 0.231f, 1f);      //#3E413B
    [SerializeField] private Color hoverRingColor = new(0.984f, 0.937f, 0.867f, 1f);       //#FBEFDD — 호버한 노드 테두리 (시안의 금색 선택 테두리와 구분)

    [Header("연결선 (상태별: 찍음 · 찍을 수 있음 · 잠김)")]
    [SerializeField] private Sprite[] lineSolid = new Sprite[3];
    [SerializeField] private Sprite[] lineDashed = new Sprite[3];
    [SerializeField] private float[] lineWidths = { 6f, 5f, 4f };

    [Header("정보 패널 (호버)")]
    [SerializeField] private TMP_Text infoTitle;
    [SerializeField] private RectTransform infoTag;
    [SerializeField] private TMP_Text infoTagText;
    [SerializeField] private GameObject infoIconFrame;
    [SerializeField] private Image infoIcon;
    [SerializeField] private TMP_Text infoDescription;
    [SerializeField] private GameObject infoCostRow;
    [SerializeField] private TMP_Text infoCostText;
    [SerializeField] private GameObject infoPrerequisiteRow;
    [SerializeField] private TMP_Text infoPrerequisiteText;
    [SerializeField] private TMP_Text infoStatusText;
    [SerializeField] private string satisfiedMark = "✓";
    [SerializeField] private float infoTagPadding = 32f;
    [SerializeField] private float infoTitleGap = 8f;

    [Header("초기화 확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button confirmCancelButton;

    public bool IsOpen => panel.activeSelf;

    private GrowthNodeSlotUI hoveredSlot;
    private int topCanvasOriginalOrder;
    private CanvasGroup topStatusGroup;   //Top Canvas의 기본 상단 알약 묶음(DisPlayUI) — 열려 있는 동안 숨김

    private GrowthNodeSystem Growth => GrowthNodeSystem.Instance;

    private void Awake()
    {
        panel.SetActive(false);
        confirmPanel.SetActive(false);
    }

    private void OnEnable()
    {
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        settingsButton.onClick.AddListener(OpenSettings);
        resetButton.onClick.AddListener(OpenConfirm);
        confirmButton.onClick.AddListener(ConfirmReset);
        confirmCancelButton.onClick.AddListener(CloseConfirm);
        foreach (GrowthNodeSlotUI slot in slots)
        {
            slot.Clicked += OnSlotClicked;
            slot.HoverEntered += OnSlotHoverEntered;
            slot.HoverExited += OnSlotHoverExited;
        }
    }

    private void OnDisable()
    {
        openButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        settingsButton.onClick.RemoveListener(OpenSettings);
        resetButton.onClick.RemoveListener(OpenConfirm);
        confirmButton.onClick.RemoveListener(ConfirmReset);
        confirmCancelButton.onClick.RemoveListener(CloseConfirm);
        foreach (GrowthNodeSlotUI slot in slots)
        {
            slot.Clicked -= OnSlotClicked;
            slot.HoverEntered -= OnSlotHoverEntered;
            slot.HoverExited -= OnSlotHoverExited;
        }
        if (IsOpen && Growth != null)   //씬을 나가는 중이면 Growth가 먼저 파괴돼 있을 수 있음 — 복구할 필요도 없음
        {
            Growth.Changed -= Refresh;
            SetLockedOpenButtons(true);
            SetTopHud(false);
        }
    }

    //Publics
    public void Open()
    {
        if (IsOpen) return;

        Growth.Changed += Refresh;
        panel.SetActive(true);
        SetLockedOpenButtons(false);
        SetTopHud(true);
        hoveredSlot = null;
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;

        Growth.Changed -= Refresh;
        CloseConfirm();
        panel.SetActive(false);
        SetLockedOpenButtons(true);
        SetTopHud(false);
    }

    //Privates
    //시안의 초기화 버튼이 영웅 관리 버튼과 같은 자리라, 열려 있는 동안 영웅 관리 버튼은 숨긴다 (닫으면 복구)
    private void SetLockedOpenButtons(bool visible)
    {
        foreach (Button button in lockedOpenButtons) button.gameObject.SetActive(visible);
    }

    //Top Canvas(order 0)는 패널(90)에 가려지므로 열려 있는 동안만 위로 올리고, 상단 알약은 숨겨 유물 칸만 보이게 한다
    private void SetTopHud(bool open)
    {
        if (topCanvas == null) return;

        if (open) topCanvasOriginalOrder = topCanvas.sortingOrder;
        topCanvas.sortingOrder = open ? topCanvasOpenOrder : topCanvasOriginalOrder;
        if (topStatusGroup == null)
        {
            Transform display = topCanvas.transform.Find(TopStatusName);
            if (display == null) return;
            topStatusGroup = display.GetComponent<CanvasGroup>();
            if (topStatusGroup == null) topStatusGroup = display.gameObject.AddComponent<CanvasGroup>();
        }

        topStatusGroup.alpha = open ? 0f : 1f;
        topStatusGroup.blocksRaycasts = !open;
    }

    private void OpenSettings()
    {
        SettingUI.Instance.OpenFromHUD();
    }

    private void Refresh()
    {
        starsText.SetText(Growth.AvailableStars.ToString());
        totalStarsText.SetText($"/ {GameSystem.Instance.Stars}");
        resetButton.interactable = Growth.SpentStars > 0;

        foreach (GrowthNodeSlotUI slot in slots)
        {
            Visual visual = GetVisual(slot.Node);
            slot.SetView(GetFrame(slot, visual), GetIconColor(slot, visual));
        }

        foreach (LineView line in lines)
        {
            int state = (int)GetLineState(line);
            line.Image.sprite = (line.Dashed ? lineDashed : lineSolid)[state];
            line.Image.rectTransform.sizeDelta = new Vector2(line.Image.rectTransform.sizeDelta.x, lineWidths[state]);
        }

        RefreshInfo();
    }

    private Visual GetVisual(GrowthNodeData node)
    {
        if (Growth.GetLevel(node) > 0) return Visual.TAKEN;

        GrowthNodeState state = Growth.GetState(node);
        return state is GrowthNodeState.PURCHASABLE or GrowthNodeState.NOT_ENOUGH_STARS ? Visual.AVAILABLE : Visual.LOCKED;
    }

    //유물·최종은 시안에 잠김 틀만 있어 틀은 그대로 둔다
    private Sprite GetFrame(GrowthNodeSlotUI slot, Visual visual)
    {
        if (slot.Shape is GrowthSlotShape.RELIC or GrowthSlotShape.FINAL) return null;

        return visual switch
        {
            Visual.TAKEN => nodeTaken,
            Visual.AVAILABLE => nodeAvailable,
            _ => slot.IsTrait ? nodeLockedTrait : nodeLocked,
        };
    }

    private Color GetIconColor(GrowthNodeSlotUI slot, Visual visual)
    {
        if (slot.Shape is GrowthSlotShape.RELIC or GrowthSlotShape.FINAL) return iconLockedColor;

        return visual switch
        {
            Visual.TAKEN => iconTakenColor,
            Visual.AVAILABLE => iconAvailableColor,
            _ => iconLockedColor,
        };
    }

    //양 끝이 모두 찍힘 = 찍음 / 한쪽만 = 찍을 수 있음 / 둘 다 아님 = 잠김 (본부는 항상 찍힘)
    private Visual GetLineState(LineView line)
    {
        bool fromTaken = line.From == null || Growth.GetLevel(line.From.Node) > 0;
        bool toTaken = Growth.GetLevel(line.To.Node) > 0;
        if (fromTaken && toTaken) return Visual.TAKEN;
        return fromTaken || toTaken ? Visual.AVAILABLE : Visual.LOCKED;
    }

    private void RefreshInfo()
    {
        bool hasNode = hoveredSlot != null;
        infoTag.gameObject.SetActive(hasNode);
        infoIconFrame.SetActive(hasNode);
        infoIcon.gameObject.SetActive(hasNode);
        infoCostRow.SetActive(hasNode);
        infoPrerequisiteRow.SetActive(hasNode);

        if (!hasNode)
        {
            infoTitle.SetText("--- 확인 불가 ---");
            infoTitle.rectTransform.sizeDelta = new Vector2(340f, infoTitle.rectTransform.sizeDelta.y);
            infoDescription.SetText(string.Empty);
            infoStatusText.SetText(string.Empty);
            return;
        }

        GrowthNodeData node = hoveredSlot.Node;
        int level = Growth.GetLevel(node);
        GrowthNodeState state = Growth.GetState(node);

        infoTitle.SetText(node.Title);
        infoTagText.SetText(GetTagText(hoveredSlot));
        infoTagText.ForceMeshUpdate();
        infoTag.sizeDelta = new Vector2(infoTagText.preferredWidth + infoTagPadding, infoTag.sizeDelta.y);
        RectTransform titleRect = infoTitle.rectTransform;   //제목은 태그 왼쪽까지만 쓴다
        titleRect.sizeDelta = new Vector2(infoTag.anchoredPosition.x - infoTag.sizeDelta.x - infoTitleGap - titleRect.anchoredPosition.x, titleRect.sizeDelta.y);
        infoIcon.sprite = hoveredSlot.InfoIcon;
        infoIcon.SetNativeSize();
        infoDescription.SetText(GrowthNodeSystem.GetEffectText(node, Mathf.Max(level, 1)));
        infoCostText.SetText(node.Cost.ToString());
        infoPrerequisiteText.SetText(GetPrerequisiteText(node));
        infoStatusText.SetText(GetStateMessage(state, node.Cost));
    }

    private string GetPrerequisiteText(GrowthNodeData node)
    {
        if (node.Prerequisites.Count == 0) return "본부";

        StringBuilder sb = new();
        foreach (GrowthNodePrerequisite prerequisite in node.Prerequisites)
        {
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(prerequisite.Node.Title);
            if (Growth.IsSatisfied(prerequisite)) sb.Append($" <color=#3F7BDE>{satisfiedMark}</color>");   //아직 안 찍었으면 표시 없음 (시안)
        }
        return sb.ToString();
    }

    private static string GetTagText(GrowthNodeSlotUI slot)
    {
        string branch = slot.Node.Branch switch
        {
            GrowthBranchType.TACTICS => "전술·자원",
            GrowthBranchType.DEALER => "딜러",
            GrowthBranchType.TANK => "탱커",
            GrowthBranchType.SUPPORTER => "서포터",
            _ => "유물",
        };
        return slot.IsTrait ? $"{branch} · 특성 강화" : branch;
    }

    private void OnSlotClicked(GrowthNodeSlotUI slot)
    {
        Growth.Purchase(slot.Node);   //성공하면 Changed로 갱신
    }

    private void OnSlotHoverEntered(GrowthNodeSlotUI slot)
    {
        hoveredSlot = slot;
        slot.SetHovered(true, hoverRingColor);
        SoundSystem.Instance.PlaySound(NodeHoverSoundId);
        if (IsOpen) RefreshInfo();
    }

    private void OnSlotHoverExited(GrowthNodeSlotUI slot)
    {
        slot.SetHovered(false, hoverRingColor);
        if (hoveredSlot != slot) return;
        hoveredSlot = null;
        if (IsOpen) RefreshInfo();
    }

    private void OpenConfirm()
    {
        if (Growth.SpentStars == 0) return;

        confirmText.SetText($"공용 트리를 초기화합니다.\n\n쓴 별 {Growth.SpentStars}개를 모두 돌려받고\n모든 노드가 레벨 0이 됩니다.");
        confirmPanel.SetActive(true);
    }

    private void CloseConfirm()
    {
        confirmPanel.SetActive(false);
    }

    private void ConfirmReset()
    {
        CloseConfirm();
        Growth.ResetAll();   //Changed로 갱신
    }

    private static string GetStateMessage(GrowthNodeState state, int cost) => state switch
    {
        GrowthNodeState.NOT_IMPLEMENTED => "효과 준비 중 — 아직 구매할 수 없습니다",
        GrowthNodeState.LOCKED => "선행 조건을 모두 채우면 열립니다",
        GrowthNodeState.MAX => "이미 찍은 노드입니다",
        GrowthNodeState.NOT_ENOUGH_STARS => $"별이 부족합니다 (필요 {cost})",
        _ => $"클릭하면 별 {cost}개로 구매합니다",
    };
}
