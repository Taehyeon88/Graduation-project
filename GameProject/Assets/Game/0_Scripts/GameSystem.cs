using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSystem : Singleton<GameSystem>
{
    private const string StageSceneName = "StageScene";

    public int CurrentStageLevel { get; private set; } = 1;                      //지금 플레이하는(마지막으로 들어간) 스테이지 번호 (스테이지 선택 순서, 1부터)
    public bool IsGameClear { get; private set; }                           //게임 클리어
    public bool IsGameOver { get; private set; }                            //게임 오버
    public bool IsTutorial { get; set; } = false;                            //튜토리얼                               //카드 덱

    [SerializeField] private List<HeroData> startingDeck;                    //초기 덱 (인스펙터 설정)
    [SerializeField] private StructureData tutorialStructure;                //새 게임이 바로 진입하는 튜토리얼 스테이지 구조물 (비우면 스테이지 선택 씬으로)
    public List<Hero> Deck { get; private set; } = new();                    //보유 영웅 카드 (씬 전환 후에도 유지, 영웅별 가변 상태 보유)
    public List<Hero> BattleDeck { get; private set; } = new();              //이번 전투의 시작 덱 = 기본 제공 카드 + 선택 카드
    public IReadOnlyList<Hero> BaseHeroes => baseHeroes;                     //시작 덱 중 스테이지 기본 제공 카드 (진입마다 새로 생성)
    [field: SerializeField] public List<PerkData> Perks { get; private set; } //유저 소유 유물 (씬 전환 후에도 유지)

    public StructureData CurrentStructure { get; private set; }   //스테이지 선택 씬에서 고른 구조물
    public StageData CurrentStageData => CurrentStructure.StageData;
    public StageProgress CurrentProgress => GetProgress(CurrentStructure);
    public TutorialBattleData TutorialBattle => CurrentStructure != null ? CurrentStageData.TutorialBattle : null;   //튜토리얼 전투 시나리오 (일반 스테이지는 null)

    public int Stars { get; private set; }       //획득한 별 총량 (공용 트리 재화)
    public int Insignias { get; private set; }   //획득한 휘장 총량 (영웅 승급 재화)

    public IReadOnlyList<bool> LastAchievedStars { get; private set; } = new bool[StageProgress.StarCount];   //마지막 승리 판의 ★1~★3 충족 여부 (승리 UI 표시용)
    public int LastGainedStars { get; private set; }       //마지막 승리로 새로 얻은 별
    public int LastGainedInsignias { get; private set; }   //마지막 승리로 얻은 휘장

    [field: SerializeField] public HeroCaptainData HeroCaptainData { get; private set; }   //용병대장(아군 코어) 초기 데이터
    [field: SerializeField] public EnemyFlagData EnemyFlagData { get; private set; }       //적 세력 깃발(적 코어) 데이터

    public static event System.Action ProgressChanged;   //진행 기록이 바뀐 직후 (클리어·덱·트리 변경, 저장용 — 씬을 넘나드는 구독자를 위해 정적)

    public IReadOnlyDictionary<StructureData, StageProgress> Progresses => progresses;     //저장용 읽기 전용 뷰
    public IReadOnlyDictionary<HeroData, HeroPromotion> Promotions => promotions;
    public IReadOnlyDictionary<GrowthNodeData, int> NodeLevels => nodeLevels;

    private readonly List<Hero> baseHeroes = new();
    private readonly Dictionary<StructureData, StageProgress> progresses = new();   //구조물별 진행 기록
    private readonly Dictionary<HeroData, HeroPromotion> promotions = new();        //영웅 종류별 승급 상태 (보유 영웅만)
    private readonly Dictionary<GrowthNodeData, int> nodeLevels = new();            //공용 트리 노드별 구매 레벨 (1레벨 이상만)


    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        InitializeGameData();  //게임 데이터 초기화
    }

    private void OnEnable()
    {
        if (Instance != this) return;   //첫 인스턴스만 체인처리

        ActionSystem.AttachPerformer<GameClearGA>(GameClearGAPerformer);
        ActionSystem.AttachPerformer<GameOverGA>(GameOverGAPerformer);
    }

    private void OnDisable()
    {
        if (Instance != this) return;

        ActionSystem.DetachPerformer<GameClearGA>();
        ActionSystem.DetachPerformer<GameOverGA>();
    }

    //Publics
    //보상으로 선택한 용병을 덱에 추가
    public void AddHeroToDeck(HeroData heroData)
    {
        if (heroData != null)
        {
            Deck.Add(new Hero(heroData, GetPromotion(heroData)));
            ProgressChanged?.Invoke();
        }
    }

    //영웅 종류의 승급 상태 (없으면 새로 만듦) — 같은 종류의 보유 카드는 모두 이 상태를 공유
    public HeroPromotion GetPromotion(HeroData heroData)
    {
        if (!promotions.TryGetValue(heroData, out HeroPromotion promotion))
        {
            promotion = new HeroPromotion(heroData);
            promotions.Add(heroData, promotion);
        }
        return promotion;
    }

    //휘장 사용 (부족하면 쓰지 않고 false)
    public bool TrySpendInsignias(int amount)
    {
        if (amount < 0 || Insignias < amount) return false;
        Insignias -= amount;
        return true;
    }

    //승급 확정: 휘장 차감과 승급 적용을 한 번에 끝낸 뒤 저장 (중간 상태가 저장되면 휘장 유실, 저장이 빠지면 환급으로 승급 재선택이 가능해짐). 규칙 판단은 PromotionSystem
    public bool ApplyPromotion(HeroData heroData, PromotionOption option, int cost)
    {
        if (!TrySpendInsignias(cost)) return false;

        GetPromotion(heroData).Apply(option);
        ProgressChanged?.Invoke();
        return true;
    }

    //공용 트리 노드 구매 레벨 (규칙 판단은 GrowthNodeSystem)
    public int GetNodeLevel(GrowthNodeData node)
        => node != null && nodeLevels.TryGetValue(node, out int level) ? level : 0;

    public void AddNodeLevel(GrowthNodeData node)
    {
        nodeLevels[node] = GetNodeLevel(node) + 1;
        ProgressChanged?.Invoke();
    }

    public void ClearNodeLevels()
    {
        nodeLevels.Clear();
        ProgressChanged?.Invoke();
    }

    //구매한 노드에 쓴 별 합 (레벨 × 비용)
    public int TotalNodeCost => nodeLevels.Sum(pair => pair.Value * pair.Key.Cost);

    //해당 효과를 가진 노드들의 레벨 × 레벨당 효과량 합 (전투 시작 시 각 적용 지점이 조회)
    public int GetGrowthBonus(GrowthNodeType type)
        => nodeLevels.Where(pair => pair.Key.Type == type).Sum(pair => pair.Value * pair.Key.AmountPerLevel);

    //역할 가지 노드의 효과량 합 (해당 역할 영웅에게만 적용)
    public int GetRoleBonus(GrowthNodeType type, HeroRole role)
    {
        GrowthBranchType? branch = role switch
        {
            HeroRole.DEALER => GrowthBranchType.DEALER,
            HeroRole.TANK => GrowthBranchType.TANK,
            HeroRole.SUPPORTER => GrowthBranchType.SUPPORTER,
            _ => null,
        };
        return nodeLevels.Where(pair => pair.Key.Type == type && pair.Key.Branch == branch).Sum(pair => pair.Value * pair.Key.AmountPerLevel);
    }

    public StageProgress GetProgress(StructureData structure)
    {
        if (!progresses.TryGetValue(structure, out StageProgress progress))
        {
            progress = new StageProgress();
            progresses.Add(structure, progress);
        }
        return progress;
    }

    //선택 슬롯 수 = 스테이지 덱 크기 - 기본 제공 카드 수 + 공용 트리 덱 슬롯 (상한은 미정)
    public int GetSelectSlotCount(StageData stage)
        => Mathf.Max(0, stage.DeckSize - (stage.BaseHeroes?.Length ?? 0)) + GetGrowthBonus(GrowthNodeType.DECK_SLOT);

    //실제로 채워야 하는 슬롯 수 = 선택 슬롯 수와 보유 카드 수 중 작은 쪽 (보유가 모자라 진입이 막히는 것 방지)
    public int GetEffectiveSlotCount(StageData stage)
        => Mathf.Min(GetSelectSlotCount(stage), Deck.Count);

    //지난 선택(없으면 보유 카드 앞에서부터)으로 슬롯을 채운 선택 — 디버그 실행 등 팝업을 거치지 않는 진입용
    public List<Hero> GetAutoSelection(StructureData structure)
    {
        StageData stage = structure.StageData;
        if (stage == null) return new List<Hero>();

        IReadOnlyList<Hero> last = GetProgress(structure).LastSelection;
        IEnumerable<Hero> source = last.Count > 0 ? last : Deck;
        return source.Where(hero => Deck.Contains(hero))
                     .Take(GetSelectSlotCount(stage))
                     .ToList();
    }

    //구조물 진입 준비 (씬 이동은 호출한 쪽에서) — 전투 구조물이면 시작 덱 구성·지난 선택 기록
    public void EnterStage(StructureData structure, int stageNumber, IReadOnlyList<Hero> selection)
    {
        CurrentStructure = structure;
        CurrentStageLevel = stageNumber;
        IsGameClear = false;
        IsGameOver = false;

        baseHeroes.Clear();
        BattleDeck.Clear();
        if (structure.StageData == null) return;

        if (structure.StageData.BaseHeroes != null)
            baseHeroes.AddRange(structure.StageData.BaseHeroes.Where(data => data != null).Select(data => new Hero(data)));

        BattleDeck.AddRange(baseHeroes);
        BattleDeck.AddRange(selection);
        GetProgress(structure).SetLastSelection(selection);
    }

    //패배 후 같은 스테이지·같은 선택으로 재도전
    public void RetryStage()
    {
        List<Hero> selection = new(CurrentProgress.LastSelection);
        EnterStage(CurrentStructure, CurrentStageLevel, selection);
        FadeSystem.Instance.LoadSceneWithFade(CurrentStructure.SceneName);
    }

    public bool OpenStagePrepOnEnter { get; private set; }   //스테이지 선택 진입 직후 현재 스테이지의 준비 화면(정보 팝업)을 바로 열지 (패배 후 덱 바꾸기용, 한 번 읽으면 꺼짐)

    public bool ConsumeOpenStagePrep()
    {
        bool open = OpenStagePrepOnEnter;
        OpenStagePrepOnEnter = false;
        return open;
    }

    //패배 후 덱 바꾸기 — 스테이지 선택으로 돌아가 현재 스테이지의 준비 화면까지 바로 연다
    public void ReturnToStagePrep()
    {
        OpenStagePrepOnEnter = true;
        ReturnToStageSelect();
    }

    public void ReturnToStageSelect()
    {
        IsGameClear = false;
        IsGameOver = false;
        FadeSystem.Instance.LoadSceneWithFade(StageSceneName);
    }

    //비전투 구조물(주점 등)을 마쳤을 때 — 별 없이 클리어 처리해 다음 해금
    public void MarkCurrentCleared()
    {
        CurrentProgress.MarkCleared();
        ProgressChanged?.Invoke();
    }

    //저장된 진행으로 상태 복원 (씬 이동은 호출한 쪽에서) — 스테이지별 기록·영웅 소문은 이어서 GetProgress·Deck으로 채움
    public void RestoreState(int stars, int insignias, int stageLevel, StructureData currentStructure,
        IReadOnlyList<HeroData> deckHeroes, IReadOnlyDictionary<HeroData, HeroPromotion> restoredPromotions, IReadOnlyDictionary<GrowthNodeData, int> restoredNodeLevels)
    {
        InitializeGameData();

        Stars = stars;
        Insignias = insignias;
        CurrentStageLevel = stageLevel;
        CurrentStructure = currentStructure;

        promotions.Clear();
        foreach (var pair in restoredPromotions)
            promotions.Add(pair.Key, pair.Value);
        Deck = deckHeroes.Select(data => new Hero(data, GetPromotion(data))).ToList();

        nodeLevels.Clear();
        foreach (var pair in restoredNodeLevels)
            if (pair.Value > 0) nodeLevels.Add(pair.Key, pair.Value);
    }

    public void StartFromScratch()
    {
        InitializeGameData();

        //새 게임은 스테이지 선택·준비를 거치지 않고 튜토리얼 스테이지로 바로 진입 (튜토리얼은 기본 제공 카드만 쓰므로 선택할 카드가 없음)
        if (tutorialStructure != null)
        {
            EnterStage(tutorialStructure, 1, new List<Hero>());
            FadeSystem.Instance.LoadSceneWithFade(tutorialStructure.SceneName);
            return;
        }
        FadeSystem.Instance.LoadSceneWithFade(StageSceneName);
    }

    //게임 내, 저장된 모든 데이터 초기화
    public void InitializeGameData()
    {
        CurrentStageLevel = 1;
        CurrentStructure = null;
        IsGameOver = false;
        IsGameClear = false;
        promotions.Clear();
        Deck = startingDeck.Where(d => d != null).Select(d => new Hero(d, GetPromotion(d))).ToList();
        BattleDeck.Clear();
        baseHeroes.Clear();
        progresses.Clear();
        nodeLevels.Clear();
        Stars = 0;
        Insignias = 0;
        TutorialSystem.ResetProgress();   //진행 데이터가 초기화되면 튜토리얼도 처음부터 (도중 이탈 후 새 게임 시 숨김 UI 잔존 방지)
    }

    //Privates
    //승리 기록: 클리어 처리, 새로 달성한 별만 지급, 휘장은 첫 클리어 1회
    private void RecordClear(bool[] achievedStars)
    {
        StageProgress progress = CurrentProgress;
        progress.MarkCleared();

        LastAchievedStars = achievedStars;
        LastGainedStars = progress.RecordStars(achievedStars);
        bool firstClear = progress.TryGiveInsignia();   //휘장과 보상 영웅은 같은 '첫 클리어 1회' 기준
        LastGainedInsignias = firstClear ? CurrentStageData.InsigniaReward : 0;

        Stars += LastGainedStars;
        Insignias += LastGainedInsignias;
        if (firstClear) AddHeroToDeck(CurrentStageData.RewardHero);        ProgressChanged?.Invoke();
    }

    //Performers
    private IEnumerator GameClearGAPerformer(GameClearGA gameClearGA)
    {
        IsGameClear = true;

        //클리어 기록 (별·휘장·해금) — 재화는 승리 UI가 뜨기 전에 바로 반영
        bool[] achievedStars = StarSystem.Instance != null
            ? StarSystem.Instance.EvaluateStars()
            : new[] { true, false, false };   //StarSystem이 없는 씬이면 ★1(승리)만
        RecordClear(achievedStars);

        //영웅·몬스터 배치 가능 구역 VG 제거
        VisualGridCreator.Instance.RemoveVisualGrid(HeroSystem.Instance.gameObject.GetInstanceID(), "Zone_Hero");
        VisualGridCreator.Instance.RemoveVisualGrid(EnemySystem.Instance.gameObject.GetInstanceID(), "Zone_Enemy");

        //그리드 위 모든 토큰(영웅, 몬스터, 장애물)과 지형지물 제거
        TokenSystem.Instance.Main.ClearAllTokens();
        TokenSystem.Instance.Setup.ClearTerrains();

        if (UISystem.Instance != null)
        {
            UISystem.Instance.OnGameClearUI();
        }

        yield return null;
    }

    private IEnumerator GameOverGAPerformer(GameOverGA gameOverGA)
    {
        IsGameOver = true;

        if (UISystem.Instance != null)
        {
            UISystem.Instance.OnGameOverUI(gameOverGA.IsTroopsExhausted);
        }
        yield return null;
    }
}
