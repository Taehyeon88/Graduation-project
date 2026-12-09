using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//스테이지 선택 씬의 영웅 승급 화면 (Art/HeroPromote 시안): 보유 영웅 목록 → 영웅 상세(수치·승급 단계 칸) → 승급 2택1 → 되돌릴 수 없음 확인
//반복 요소(영웅 목록·선택지)는 비활성 템플릿을 복제해 채운다 (규칙 판단·실행은 PromotionSystem)
public class PromotionUI : MonoBehaviour
{
    private const int HeroChangeSoundId = 3009;   //보유 영웅 변경음

    [Serializable]
    private class TraitSlotView   //승급 단계 1개의 특성 칸 (완료 / 열림 / 잠김)
    {
        public GameObject root;
        public Image frame;
        public Image iconBox;
        public GameObject questionMark;   //열림일 때만 표시
        public GameObject lockIcon;       //잠김일 때만 표시
        public TMP_Text titleText;
        public TMP_Text descriptionText;
    }

    [SerializeField] private Button openButton;   //화면 열기 (항상 표시)
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button[] lockedOpenButtons;   //승급 화면이 열려 있는 동안 비활성화할 다른 화면의 열기 버튼 (공용 트리)
    [SerializeField] private TMP_Text insigniaText;   //보유 휘장 숫자

    [Header("보유 영웅 목록")]
    [SerializeField] private RectTransform heroListContent;
    [SerializeField] private Button heroButtonTemplate;   //targetGraphic = 줄 틀 Image(몸통 크기에 맞춰 늘어나는 자식), 자식 TMP_Text에 이름
    [SerializeField] private Sprite heroNormalSprite;
    [SerializeField] private Sprite heroSelectedSprite;
    [SerializeField] private float heroNormalFramePadding = 1f;     //줄 몸통 바깥으로 튀어나오는 틀 크기 (기본 틀 442×94 ↔ 몸통 440×92)
    [SerializeField] private float heroSelectedFramePadding = 5f;   //(선택 틀 450×102, 바깥 파란 빛 포함)

    [Header("영웅 상세")]
    [SerializeField] private Image heroPortraitImage;   //큰 초상 칸 안의 그림 (그림이 없으면 숨김)
    [SerializeField] private TMP_Text heroNameText;
    [SerializeField] private TMP_Text heroRoleText;   //상세 영역 영웅 이름 위 역할 글자 (딜러/탱커/서포터)
    [SerializeField] private TMP_Text levelText;    //"n/2"
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text completionBonusText;

    [Header("승급 특성 (승급 1, 승급 2)")]
    [SerializeField] private TraitSlotView[] traitSlots;
    [SerializeField] private Sprite traitFrameOpen;
    [SerializeField] private Sprite traitFrameLocked;
    [SerializeField] private Sprite traitIconBoxOpen;
    [SerializeField] private Sprite traitIconBoxLocked;
    [SerializeField] private Color traitTitleColor = new(0.353f, 0.251f, 0.188f, 1f);        //#5A4030
    [SerializeField] private Color traitDescriptionColor = new(0.541f, 0.416f, 0.322f, 1f);  //#8A6A52
    [SerializeField] private Color traitLockedColor = new(0.627f, 0.529f, 0.439f, 1f);       //#A08770

    [Header("승급 버튼")]
    [SerializeField] private Button promoteButton;
    [SerializeField] private GameObject promoteCostRoot;   //버튼 안 비용 알약 (최대 단계에서는 숨김)
    [SerializeField] private TMP_Text promoteCostText;
    [SerializeField] private GameObject warningRoot;       //경고 아이콘 + 문장
    [SerializeField] private TMP_Text promoteStateText;    //승급할 수 없는 이유

    [Header("승급 선택 (2택1)")]
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private RectTransform optionContent;
    [SerializeField] private Button optionTemplate;       //자식 TMP_Text에 선택지 설명
    [SerializeField] private Button choiceCancelButton;

    [Header("확인")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button confirmCancelButton;

    private const string RowPortraitArtPath = "Portrait/Art";   //영웅 줄 템플릿 안: 초상 칸의 그림
    private const string RowQuestionPath = "Question";          //영웅 줄 템플릿 안: 그림이 없을 때 "?"
    private const string RowRolePath = "Role";                  //영웅 줄 템플릿 안: 이름 아래 역할 글자

    public bool IsOpen => panel.activeSelf;

    private readonly List<Button> heroButtons = new();     //복제한 영웅 버튼 (리스너는 ClearSpawned에서 해제)
    private readonly List<Button> optionButtons = new();   //복제한 선택지 버튼 (〃)
    private HeroData selectedHero;
    private PromotionOption pendingOption;

    private PromotionSystem Promotion => PromotionSystem.Instance;
    private GameSystem Game => GameSystem.Instance;

    private void Awake()
    {
        panel.SetActive(false);
        choicePanel.SetActive(false);
        confirmPanel.SetActive(false);
        heroButtonTemplate.gameObject.SetActive(false);
        optionTemplate.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        promoteButton.onClick.AddListener(OpenChoice);
        choiceCancelButton.onClick.AddListener(CloseChoice);
        confirmButton.onClick.AddListener(ConfirmPromote);
        confirmCancelButton.onClick.AddListener(CloseConfirm);
    }

    private void OnDisable()
    {
        openButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        promoteButton.onClick.RemoveListener(OpenChoice);
        choiceCancelButton.onClick.RemoveListener(CloseChoice);
        confirmButton.onClick.RemoveListener(ConfirmPromote);
        confirmCancelButton.onClick.RemoveListener(CloseConfirm);
        if (IsOpen)
        {
            Promotion.Promoted -= OnPromoted;
            SetLockedOpenButtons(true);
        }
    }

    //Publics
    public void Open()
    {
        if (IsOpen) return;

        Promotion.Promoted += OnPromoted;
        selectedHero = Promotion.GetOwnedHeroes().FirstOrDefault();
        panel.SetActive(true);
        SetLockedOpenButtons(false);
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;

        Promotion.Promoted -= OnPromoted;
        CloseConfirm();
        CloseChoice();
        ClearSpawned(heroButtons);
        panel.SetActive(false);
        SetLockedOpenButtons(true);
    }

    //Privates
    private void SetLockedOpenButtons(bool interactable)
    {
        foreach (Button button in lockedOpenButtons) button.interactable = interactable;
    }

    private void Refresh()
    {
        insigniaText.SetText(Game.Insignias.ToString());
        RefreshHeroList();
        RefreshDetail();
    }

    private void RefreshHeroList()
    {
        ClearSpawned(heroButtons);
        foreach (HeroData heroData in Promotion.GetOwnedHeroes())
        {
            Button button = Spawn(heroButtonTemplate, heroListContent, heroButtons);
            button.GetComponentInChildren<TMP_Text>(true).SetText(heroData.Name);

            Image art = button.transform.Find(RowPortraitArtPath).GetComponent<Image>();
            art.sprite = heroData.Sprite;
            art.enabled = heroData.Sprite != null;
            button.transform.Find(RowQuestionPath).gameObject.SetActive(heroData.Sprite == null);

            Transform roleRoot = button.transform.Find(RowRolePath);   //에디터에서 아직 안 만들었으면 건너뜀
            if (roleRoot != null)
            {
                string roleLabel = heroData.Role.ToLabel();
                roleRoot.gameObject.SetActive(roleLabel.Length > 0);
                roleRoot.GetComponent<TMP_Text>().SetText(roleLabel);
            }

            bool isSelected = heroData == selectedHero;
            Image frame = (Image)button.targetGraphic;
            float padding = isSelected ? heroSelectedFramePadding : heroNormalFramePadding;
            frame.sprite = isSelected ? heroSelectedSprite : heroNormalSprite;
            frame.rectTransform.offsetMin = new Vector2(-padding, -padding);
            frame.rectTransform.offsetMax = new Vector2(padding, padding);

            button.onClick.AddListener(() => SelectHero(heroData));
            button.gameObject.AddComponent<TutorialTarget>().Configure($"hero_{heroData.Id}", false);   //튜토리얼이 특정 영웅 버튼을 지목할 수 있게 (목록이 재생성되므로 생성 때마다 부여)
        }
    }

    private void SelectHero(HeroData heroData)
    {
        if (selectedHero != heroData) SoundSystem.Instance.PlaySound(HeroChangeSoundId);
        selectedHero = heroData;
        RefreshHeroList();
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        Hero hero = selectedHero != null ? Game.Deck.FirstOrDefault(h => h.Data == selectedHero) : null;
        if (hero == null)
        {
            heroPortraitImage.enabled = false;
            heroNameText.SetText("보유 영웅 없음");
            heroRoleText?.SetText("");
            levelText.SetText("");
            attackText.SetText("");
            healthText.SetText("");
            speedText.SetText("");
            costText.SetText("");
            completionBonusText.SetText("");
            foreach (TraitSlotView slot in traitSlots) slot.root.SetActive(false);
            promoteButton.interactable = false;
            promoteCostRoot.SetActive(false);
            warningRoot.SetActive(false);
            return;
        }

        HeroPromotion promotion = Game.GetPromotion(selectedHero);
        heroPortraitImage.sprite = selectedHero.Sprite;
        heroPortraitImage.enabled = selectedHero.Sprite != null;
        heroNameText.SetText(selectedHero.Name);
        heroRoleText?.SetText(selectedHero.Role.ToLabel());
        levelText.SetText($"{promotion.Level}/{PromotionSystem.MaxLevel}");
        attackText.SetText(hero.Damage.ToString());
        healthText.SetText(hero.MaxHealth.ToString());
        speedText.SetText(hero.Speed.ToString());
        costText.SetText(selectedHero.APCost.ToString());
        completionBonusText.SetText(DescribeCompletionBonus(selectedHero, promotion));

        for (int i = 0; i < traitSlots.Length; i++)
            RefreshTraitSlot(traitSlots[i], i, promotion);

        bool isMax = Promotion.IsMaxLevel(selectedHero);
        int cost = Promotion.GetCost(selectedHero);
        promoteButton.interactable = Promotion.CanPromote(selectedHero);
        promoteCostRoot.SetActive(!isMax);
        promoteCostText.SetText(cost.ToString());

        string reason = GetBlockedReason(isMax, cost);
        warningRoot.SetActive(reason.Length > 0);
        promoteStateText.SetText(reason);
    }

    //승급 단계 칸: 이미 마친 단계 = 고른 특성 / 다음 단계 = 열림 / 그 뒤 = 잠김
    private void RefreshTraitSlot(TraitSlotView slot, int index, HeroPromotion promotion)
    {
        slot.root.SetActive(true);
        string title = $"승급 {index + 1} 특성";

        if (index < promotion.Level)
        {
            PromotionOption chosen = index < promotion.History.Count ? promotion.History[index] : null;   //기록 도입 전 세이브는 기록이 없음
            ApplyTraitSlotState(slot, false, false);   //완료 칸은 시안에 따로 없어 점선(고를 수 있음)과 구분되는 실선 틀 + 빈 아이콘 상자
            slot.iconBox.sprite = traitIconBoxOpen;
            slot.titleText.SetText(chosen != null ? GetOptionTitle(chosen) : title);
            slot.descriptionText.SetText(chosen != null ? chosen.After.Description : "승급 완료");
            slot.titleText.color = traitTitleColor;
            slot.descriptionText.color = traitDescriptionColor;
            return;
        }

        bool isOpen = index == promotion.Level;
        ApplyTraitSlotState(slot, isOpen, isOpen);
        slot.titleText.SetText(title);
        slot.descriptionText.SetText(isOpen ? "승급하면 두 특성 중 하나를 고릅니다" : $"승급 {index}을 마치면 열립니다");
        slot.titleText.color = isOpen ? traitTitleColor : traitLockedColor;
        slot.descriptionText.color = isOpen ? traitDescriptionColor : traitLockedColor;
        slot.lockIcon.SetActive(!isOpen);
    }

    private void ApplyTraitSlotState(TraitSlotView slot, bool open, bool showQuestionMark)
    {
        slot.frame.sprite = open ? traitFrameOpen : traitFrameLocked;
        slot.iconBox.sprite = open ? traitIconBoxOpen : traitIconBoxLocked;
        slot.questionMark.SetActive(showQuestionMark);
        slot.lockIcon.SetActive(false);
    }

    private string GetBlockedReason(bool isMax, int cost)
    {
        if (isMax) return "더 이상 승급할 수 없습니다";
        if (Promotion.GetOptions(selectedHero).Count == 0) return "고를 수 있는 선택지가 없습니다";
        if (Game.Insignias < cost) return $"휘장이 {cost - Game.Insignias}개 부족합니다";
        return "";
    }

    private void OpenChoice()
    {
        if (!Promotion.CanPromote(selectedHero)) return;

        ClearSpawned(optionButtons);
        foreach (PromotionOption option in Promotion.GetOptions(selectedHero))
        {
            Button button = Spawn(optionTemplate, optionContent, optionButtons);
            button.GetComponentInChildren<TMP_Text>(true).SetText(DescribeOption(option));
            button.onClick.AddListener(() => OpenConfirm(option));
        }
        choicePanel.SetActive(true);
    }

    private void CloseChoice()
    {
        ClearSpawned(optionButtons);
        choicePanel.SetActive(false);
    }

    private void OpenConfirm(PromotionOption option)
    {
        pendingOption = option;
        confirmText.SetText($"{selectedHero.Name} 승급 {Promotion.GetLevel(selectedHero) + 1}단계\n{GetOptionTitle(option)}\n\n휘장 {Promotion.GetCost(selectedHero)}개를 사용합니다.\n되돌릴 수 없습니다. 승급할까요?");
        confirmPanel.SetActive(true);
    }

    private void CloseConfirm()
    {
        pendingOption = null;
        confirmPanel.SetActive(false);
    }

    private void ConfirmPromote()
    {
        PromotionOption option = pendingOption;
        CloseConfirm();
        CloseChoice();
        if (option != null) Promotion.Promote(selectedHero, option);   //성공하면 Promoted로 갱신
    }

    private void OnPromoted(HeroData heroData)
    {
        Refresh();
    }

    private static string DescribeCompletionBonus(HeroData heroData, HeroPromotion promotion)
    {
        string stat = heroData.CompletionBonusStat switch
        {
            StatType.HEALTH => "체력",
            StatType.DAMAGE => "공격력",
            _ => "속도",
        };
        string state = promotion.Level >= PromotionSystem.MaxLevel ? "적용 중" : $"승급 {PromotionSystem.MaxLevel}에서 적용";
        return $"완성 보너스: {stat} +{heroData.CompletionBonusAmount} ({state})";
    }

    private static string GetOptionTitle(PromotionOption option)
        => option.IsEnhance ? $"[특성 강화] {option.Before.name} → {option.After.name}" : $"[새 특성] {option.After.name}";

    private static string DescribeOption(PromotionOption option)
        => $"{GetOptionTitle(option)}\n\n<size=85%>{option.After.Description}</size>";

    private Button Spawn(Button template, RectTransform parent, List<Button> spawned)
    {
        Button instance = Instantiate(template, parent);
        instance.gameObject.SetActive(true);
        spawned.Add(instance);
        return instance;
    }

    //Spawn 후 붙인 onClick 리스너를 해제하고 제거 (등록·해제 대칭)
    private static void ClearSpawned(List<Button> spawned)
    {
        foreach (Button button in spawned)
        {
            button.onClick.RemoveAllListeners();
            Destroy(button.gameObject);
        }
        spawned.Clear();
    }
}
