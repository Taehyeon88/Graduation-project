using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//스테이지 준비 창: 용병대장·적 깃발 체력, 별 조건, 등장 몬스터, 맵 미리보기, 출전 덱(기본 제공 + 고른 카드) 구성 → 출전
//반복 요소(몬스터 칩·맵 칸·카드·빈 자리)는 비활성 템플릿을 복제해 채운다
public class StageInfoPopupUI : MonoBehaviour
{
    private const string MonsterIconName = "PortraitIcon";   //몬스터 칩 템플릿의 초상 이미지 이름
    private const float MonsterChipPadding = 65f;            //칩 폭 = 이름 왼쪽 여백 + 글자 폭 + 오른쪽 여백 (가이드 115/152 칩에서 역산)

    [SerializeField] private GameObject panel;

    [Header("스테이지 정보")]
    [SerializeField] private TMP_Text stageTagText;        //"스테이지 N"
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text captainHealthText;   //숫자만
    [SerializeField] private TMP_Text flagHealthText;      //숫자만

    [Header("등장 몬스터")]
    [SerializeField] private RectTransform monsterContent;
    [SerializeField] private Image monsterTemplate;        //몬스터 칩 템플릿 (자식 TMP_Text에 이름, 자식 "PortraitIcon" 이미지에 초상)

    [Header("별 조건 (★1~★3 순서)")]
    [SerializeField] private TMP_Text[] starTexts;
    [SerializeField] private Image[] starMarks;            //달성 여부 표시
    [SerializeField] private Sprite filledStarSprite;
    [SerializeField] private Sprite emptyStarSprite;
    [SerializeField] private GameObject baseOnlyWarningTag;   //★3이 "기본 제공 카드만"일 때 보유 카드를 넣으면 표시
    [SerializeField] private TMP_Text baseOnlyWarningText;
    [SerializeField] private GameObject baseOnlyHint;         //★3이 "기본 제공 카드만"일 때 하단 안내 문장

    [Header("맵 미리보기")]
    [SerializeField] private StageMapPreviewUI mapPreview;   //스테이지 데이터로 판을 그림 (배치 구역·중립지대·장애물·발판)

    [Header("출전 덱 · 보유 카드")]
    [SerializeField] private RectTransform baseCardContent;     //덱 받침의 기본 제공 카드 (고정)
    [SerializeField] private RectTransform pickedCardContent;   //덱 받침의 고른 카드 + 빈 자리
    [SerializeField] private RectTransform ownedCardContent;    //보유 카드 (선택)
    [SerializeField] private HeroCardSlotUI cardSlotTemplate;
    [SerializeField] private GameObject emptySlotTemplate;      //덱 받침의 빈 자리
    [SerializeField] private TMP_Text slotText;                 //"n / m" (고른 카드 알약)
    [SerializeField] private TMP_Text warningText;              //빈 슬롯 경고 (출전 버튼 위)

    [Header("버튼")]
    [SerializeField] private Button enterButton;
    [SerializeField] private GraphicTinter enterTinter;         //출전 불가일 때 어둡게
    [SerializeField] private Button closeButton;
    [SerializeField] private Button dimButton;                  //어두운 막 (누르면 닫기)

    public bool IsOpen => panel.activeSelf;

    private readonly List<GameObject> spawned = new();
    private readonly List<GameObject> pickedItems = new();   //덱 받침의 고른 카드·빈 자리 (선택이 바뀔 때마다 다시 만듦)
    private readonly List<(Image chip, TMP_Text label)> chips = new();   //몬스터 칩과 이름 라벨
    private readonly List<HeroCardSlotUI> ownedSlots = new();
    private readonly List<Hero> selection = new();
    private StageData currentStage;
    private int slotCount;
    private Action<List<Hero>> entered;

    private void Awake()
    {
        panel.SetActive(false);
        monsterTemplate.gameObject.SetActive(false);
        cardSlotTemplate.gameObject.SetActive(false);
        emptySlotTemplate.SetActive(false);
    }

    private void OnEnable()
    {
        enterButton.onClick.AddListener(Enter);
        closeButton.onClick.AddListener(Close);
        dimButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        enterButton.onClick.RemoveListener(Enter);
        closeButton.onClick.RemoveListener(Close);
        dimButton.onClick.RemoveListener(Close);
    }

    //Publics
    //전투 구조물 정보를 채워 열기. 진입 시 선택한 영웅 카드를 onEnter로 넘긴다
    public void Open(StructureData structure, int stageNumber, Action<List<Hero>> onEnter)
    {
        GameSystem game = GameSystem.Instance;
        StageData stage = structure.StageData;
        StageProgress progress = game.GetProgress(structure);

        Clear();
        entered = onEnter;
        currentStage = stage;

        stageTagText.SetText($"스테이지 {stageNumber}");
        titleText.SetText(structure.name);
        captainHealthText.SetText((stage.HeroCaptainHealth + game.GetGrowthBonus(GrowthNodeType.CAPTAIN_HEALTH)).ToString());   //공용 트리 보너스 포함
        flagHealthText.SetText(stage.EnemyCoreHealth.ToString());

        FillMonsters(stage);
        FillStars(stage, progress);
        mapPreview.Build(stage);
        FillCards(game, stage, progress);

        panel.SetActive(true);
        FitMonsterChips();
    }

    public void Close()
    {
        panel.SetActive(false);
        Clear();
        entered = null;
    }

    //Privates
    private void FillMonsters(StageData stage)
    {
        if (stage.waveData == null || stage.waveData.EnemyDatas == null) return;

        foreach (EnemyData enemy in stage.waveData.EnemyDatas.Where(e => e != null).Distinct())
        {
            Image chip = Spawn(monsterTemplate, monsterContent);
            chip.raycastTarget = true;
            chip.gameObject.AddComponent<TooltipHoverUI>().SetUp(BuildMonsterContent(enemy, stage));

            Transform iconTransform = chip.transform.Find(MonsterIconName);
            if (iconTransform != null)
            {
                Image icon = iconTransform.GetComponent<Image>();
                icon.sprite = enemy.Sprite;
                icon.preserveAspect = true;
                icon.enabled = enemy.Sprite != null;
            }

            TMP_Text label = chip.GetComponentInChildren<TMP_Text>(true);   //팝업이 아직 닫힌 상태에서 채우므로 비활성 포함
            if (label == null) continue;

            label.SetText(enemy.Name);
            chips.Add((chip, label));
        }
    }

    //몬스터 툴팁: 이름·"적" 태그, 공/체/속, 특성(카드 툴팁과 같은 "이름: 설명" 형식), 처음 등장하는 라운드
    private TooltipContent BuildMonsterContent(EnemyData enemy, StageData stage)
    {
        StringBuilder description = new();
        description.Append($"공 {enemy.Damage} · 체 {enemy.Health} · 속 {enemy.Speed}");
        if (enemy.Traits != null)
        {
            foreach (TraitData trait in enemy.Traits.Where(t => t != null))
                description.Append($"\n{trait.name}: {trait.Description}");
        }

        int round = GetFirstSpawnRound(enemy, stage.waveData);
        return new TooltipContent
        {
            Title = enemy.Name,
            Tag = "적",
            Description = description.ToString(),
            Status = round <= 0 ? "전투 시작 시 등장" : $"{round}라운드에 등장",
            StatusIsGood = false,
        };
    }

    //몬스터가 처음 생성되는 라운드. WaveSystem과 같은 계산: 1웨이브 = 0라운드, 이후 웨이브 = 이전 웨이브 + max(1, 간격). 웨이브마다 EnemyDatas를 WavePerEnemyCount만큼 순서대로 소비
    private static int GetFirstSpawnRound(EnemyData enemy, WaveData wave)
    {
        int round = 0;
        int offset = 0;
        for (int w = 0; w < wave.WavePerEnemyCount.Length; w++)
        {
            if (w > 0) round += Mathf.Max(1, wave.WaveTurnIntervals[w]);

            for (int i = 0; i < wave.WavePerEnemyCount[w] && offset + i < wave.EnemyDatas.Length; i++)
            {
                if (wave.EnemyDatas[offset + i] == enemy) return round;
            }
            offset += wave.WavePerEnemyCount[w];
        }
        return 0;
    }

    //이름 길이에 맞춰 칩을 가로로 늘림. 창이 켜진 뒤에야 TMP가 글자 폭을 계산하므로 Open 마지막에 호출
    private void FitMonsterChips()
    {
        foreach ((Image chip, TMP_Text label) in chips)
        {
            label.ForceMeshUpdate();
            chip.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, MonsterChipPadding + label.preferredWidth);
        }
    }

    private void FillStars(StageData stage, StageProgress progress)
    {
        for (int i = 0; i < starTexts.Length && i < StageProgress.StarCount; i++)
        {
            starTexts[i].SetText(StarSystem.GetStarDescription(stage, i));
            starMarks[i].sprite = progress.HasStar(i) ? filledStarSprite : emptyStarSprite;
        }
    }

    private void FillCards(GameSystem game, StageData stage, StageProgress progress)
    {
        slotCount = game.GetEffectiveSlotCount(stage);

        if (stage.BaseHeroes != null)
        {
            foreach (HeroData data in stage.BaseHeroes.Where(d => d != null))
                Spawn(cardSlotTemplate, baseCardContent).SetUp(new Hero(data), true, null);
        }

        foreach (Hero hero in game.Deck)
        {
            HeroCardSlotUI slot = Spawn(cardSlotTemplate, ownedCardContent);
            slot.SetUp(hero, !game.CanSelect(stage, hero), ToggleSelect);
            slot.gameObject.AddComponent<TutorialTarget>().Configure($"stage_hero_{hero.Data.Id}", false);   //튜토리얼이 특정 영웅 카드를 지목할 수 있게 (Open마다 재생성)
            ownedSlots.Add(slot);
        }

        //지난 선택 미리 채움 (보유 중이고 선택 가능한 것만, 슬롯 수까지)
        foreach (Hero hero in progress.LastSelection)
        {
            if (selection.Count >= slotCount) break;
            if (!game.Deck.Contains(hero) || !game.CanSelect(stage, hero)) continue;
            selection.Add(hero);
        }
        RefreshSelection();
    }

    private void ToggleSelect(HeroCardSlotUI slot)
    {
        if (selection.Contains(slot.Hero))
            selection.Remove(slot.Hero);
        else if (selection.Count < slotCount)
            selection.Add(slot.Hero);

        RefreshSelection();
    }

    private void RefreshSelection()
    {
        foreach (HeroCardSlotUI slot in ownedSlots)
            slot.SetSelected(selection.Contains(slot.Hero));

        RebuildPickedItems();

        slotText.SetText($"{selection.Count} / {slotCount}");

        bool isBaseOnlyStage = currentStage.SpecialStarCondition is BaseHeroesOnlyStarCondition;
        baseOnlyHint.SetActive(isBaseOnlyStage);
        bool showBaseOnlyWarning = isBaseOnlyStage && selection.Count > 0;
        baseOnlyWarningTag.SetActive(showBaseOnlyWarning);
        if (showBaseOnlyWarning) baseOnlyWarningText.SetText($"보유 카드 {selection.Count}장 넣음");

        int emptySlots = slotCount - selection.Count;
        warningText.gameObject.SetActive(emptySlots > 0);
        warningText.SetText($"슬롯을 모두 채워야 출전할 수 있습니다 (빈 슬롯 {emptySlots}개)");

        enterButton.interactable = emptySlots <= 0;   //슬롯을 모두 채워야 진입
        enterTinter.SetDisabled(emptySlots > 0);
    }

    //덱 받침의 고른 카드(체크 배지) + 남은 빈 자리를 선택 순서대로 다시 채움
    private void RebuildPickedItems()
    {
        foreach (GameObject item in pickedItems)
            Destroy(item);
        pickedItems.Clear();

        foreach (Hero hero in selection)
        {
            HeroCardSlotUI slot = Instantiate(cardSlotTemplate, pickedCardContent);
            slot.gameObject.SetActive(true);
            slot.SetUp(hero, false, null);
            slot.SetPicked();
            pickedItems.Add(slot.gameObject);
        }

        for (int i = selection.Count; i < slotCount; i++)
        {
            GameObject empty = Instantiate(emptySlotTemplate, pickedCardContent);
            empty.SetActive(true);
            pickedItems.Add(empty);
        }
    }

    private void Enter()
    {
        if (selection.Count < slotCount) return;

        Action<List<Hero>> onEnter = entered;
        List<Hero> chosen = new(selection);
        Close();
        onEnter?.Invoke(chosen);
    }

    private T Spawn<T>(T template, RectTransform parent) where T : Component
    {
        T instance = Instantiate(template, parent);
        instance.gameObject.SetActive(true);
        spawned.Add(instance.gameObject);
        return instance;
    }

    private void Clear()
    {
        foreach (GameObject go in spawned)
            Destroy(go);
        spawned.Clear();
        foreach (GameObject go in pickedItems)
            Destroy(go);
        pickedItems.Clear();
        mapPreview.Clear();
        chips.Clear();
        ownedSlots.Clear();
        selection.Clear();
    }
}
