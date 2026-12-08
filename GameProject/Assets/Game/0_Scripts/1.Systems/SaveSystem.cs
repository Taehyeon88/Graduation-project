using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class SaveSystem : Singleton<SaveSystem>   //GAMEMASTER 하위에서 씬을 넘나듦: 진행 기록 파일 저장·불러오기 (진행 상태 보관은 GameSystem)
{
    private const int SaveVersion = 1;
    private const int TreeVersion = 2;   //공용 트리 구성 버전 (다르면 노드 구매만 버리고 별은 환급)
    private const string FileName = "save.json";

    [SerializeField] private SaveCatalog catalog;

    private string heroStructureName = string.Empty;   //대장이 서 있는 스테이지 (마지막으로 클리어한 스테이지, 저장 파일에 기록)
    private int heroStageLevel;
    private bool isRestoring;

    private string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    //읽을 수 있는 세이브가 있음 (손상됐으면 없는 것으로 취급)
    public bool HasSave => TryRead(out _);

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
    }

    private void OnEnable()
    {
        if (Instance != this) return;

        GameSystem.ProgressChanged += Save;
    }

    private void OnDisable()
    {
        if (Instance != this) return;

        GameSystem.ProgressChanged -= Save;
    }

    //Publics
    //처음부터 다시: 세이브를 지우고 새 게임
    public void StartNewGame()
    {
        DeleteSave();
        heroStructureName = string.Empty;
        heroStageLevel = 0;
        GameSystem.Instance.StartFromScratch();
    }

    //세이브로 계속하기 (읽기·복원에 실패하면 새 게임)
    public void ContinueGame()
    {
        if (!TryRead(out SaveData data))
        {
            StartNewGame();
            return;
        }

        isRestoring = true;
        try
        {
            Restore(data);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[SaveSystem] 세이브를 복원하지 못해 새 게임으로 시작합니다: {exception.Message}");
            isRestoring = false;
            StartNewGame();
            return;
        }
        isRestoring = false;

        GameSystem.Instance.ReturnToStageSelect();
    }

    //이어하기 팝업용 요약 (읽을 수 있는 세이브가 없으면 false)
    public bool TryGetSummary(out SaveSummary summary)
    {
        summary = default;
        if (!TryRead(out SaveData data)) return false;

        DateTime? savedAt = data.savedAtTicks > 0 ? new DateTime(data.savedAtTicks) : null;
        summary = new SaveSummary(data.stageLevel, data.currentStructure ?? string.Empty, data.insignias, data.stars, data.deck.Count, savedAt);
        return true;
    }

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
        catch (IOException exception)
        {
            Debug.LogWarning($"[SaveSystem] 세이브를 지우지 못했습니다: {exception.Message}");
        }
    }

    //Privates
    private void Save()
    {
        if (isRestoring || GameSystem.Instance == null) return;

        UpdateHeroPosition(GameSystem.Instance);
        Write(JsonUtility.ToJson(BuildData(GameSystem.Instance)));
    }

    //대장 위치는 클리어한 스테이지만 반영 (진입만 하고 나간 스테이지·이전 스테이지 재도전으로는 되돌아가지 않음)
    private void UpdateHeroPosition(GameSystem game)
    {
        StructureData current = game.CurrentStructure;
        if (current == null || !game.GetProgress(current).IsCleared || game.CurrentStageLevel < heroStageLevel) return;

        heroStructureName = current.name;
        heroStageLevel = game.CurrentStageLevel;
    }

    private SaveData BuildData(GameSystem game)
    {
        SaveData data = new()
        {
            version = SaveVersion,
            treeVersion = TreeVersion,
            savedAtTicks = DateTime.Now.Ticks,
            stars = game.Stars,
            insignias = game.Insignias,
            stageLevel = Mathf.Max(1, heroStageLevel),
            currentStructure = heroStructureName,
        };

        foreach (Hero hero in game.Deck)
            data.deck.Add(new SavedHero { heroId = hero.Data.Id, rumorId = hero.Rumor != null ? hero.Rumor.Id : -1 });

        foreach (var pair in game.Promotions)
        {
            HeroPromotion promotion = pair.Value;
            SavedPromotion saved = new()
            {
                heroId = pair.Key.Id,
                level = promotion.Level,
                baseTraitIds = new int[promotion.SlotCount],
                enhanced = new bool[promotion.SlotCount],
                historySlots = promotion.History.Select(option => option.SlotIndex).ToArray(),
                historyEnhance = promotion.History.Select(option => option.IsEnhance).ToArray(),
            };
            for (int i = 0; i < promotion.SlotCount; i++)
            {
                TraitData trait = promotion.GetBaseTrait(i);
                saved.baseTraitIds[i] = trait != null ? trait.Id : -1;
                saved.enhanced[i] = promotion.IsEnhanced(i);
            }
            data.promotions.Add(saved);
        }

        foreach (var pair in game.NodeLevels)
            if (pair.Value > 0) data.nodes.Add(new SavedNode { code = pair.Key.Code, level = pair.Value });

        foreach (var pair in game.Progresses)
        {
            StageProgress progress = pair.Value;
            SavedStage saved = new()
            {
                structure = pair.Key.name,
                cleared = progress.IsCleared,
                insigniaGiven = progress.IsInsigniaGiven,
                stars = new bool[StageProgress.StarCount],
                lastSelection = progress.LastSelection.Select(hero => game.Deck.IndexOf(hero)).Where(index => index >= 0).ToArray(),
            };
            for (int i = 0; i < StageProgress.StarCount; i++)
                saved.stars[i] = progress.HasStar(i);
            data.stages.Add(saved);
        }

        return data;
    }

    //세이브를 GameSystem에 복원 (참조할 에셋을 카탈로그에서 못 찾으면 예외 = 세이브 손상으로 처리)
    private void Restore(SaveData data)
    {
        GameSystem game = GameSystem.Instance;

        List<HeroData> deckHeroes = data.deck.Select(saved => Require(catalog.FindHero(saved.heroId), "영웅", saved.heroId)).ToList();

        Dictionary<HeroData, HeroPromotion> promotions = new();
        foreach (SavedPromotion saved in data.promotions)
        {
            HeroData heroData = Require(catalog.FindHero(saved.heroId), "영웅", saved.heroId);
            TraitData[] traits = saved.baseTraitIds.Select(id => id < 0 ? null : Require(catalog.FindTrait(id), "특성", id)).ToArray();
            HeroPromotion promotion = new(heroData);
            promotion.Restore(saved.level, traits, saved.enhanced, saved.historySlots, saved.historyEnhance);
            promotions[heroData] = promotion;
        }

        Dictionary<GrowthNodeData, int> nodeLevels = new();
        IEnumerable<SavedNode> savedNodes = data.treeVersion == TreeVersion ? data.nodes : Enumerable.Empty<SavedNode>();   //이전 트리의 코드는 새 노드와 겹치거나 없음
        foreach (SavedNode saved in savedNodes)
            nodeLevels[Require(catalog.FindNode(saved.code), "트리 노드", saved.code)] = saved.level;

        StructureData currentStructure = string.IsNullOrEmpty(data.currentStructure)
            ? null
            : Require(catalog.FindStructure(data.currentStructure), "구조물", data.currentStructure);

        game.RestoreState(data.stars, data.insignias, data.stageLevel, currentStructure, deckHeroes, promotions, nodeLevels);

        for (int i = 0; i < data.deck.Count; i++)
        {
            if (data.deck[i].rumorId >= 0)
                game.Deck[i].AddRumor(Require(catalog.FindRumor(data.deck[i].rumorId), "소문", data.deck[i].rumorId));
        }

        foreach (SavedStage saved in data.stages)
        {
            StructureData structure = Require(catalog.FindStructure(saved.structure), "구조물", saved.structure);
            List<Hero> selection = (saved.lastSelection ?? new int[0]).Where(index => index >= 0 && index < game.Deck.Count).Select(index => game.Deck[index]).ToList();
            game.GetProgress(structure).Restore(saved.cleared, saved.insigniaGiven, saved.stars, selection);
        }

        heroStructureName = data.currentStructure ?? string.Empty;
        heroStageLevel = data.stageLevel;
    }

    private static T Require<T>(T asset, string kind, object key) where T : UnityEngine.Object
    {
        if (asset == null) throw new InvalidDataException($"{kind} '{key}'을(를) 찾을 수 없음");
        return asset;
    }

    private bool TryRead(out SaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(SavePath)) return false;

            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            return data != null && data.version == SaveVersion && data.deck != null && data.promotions != null && data.nodes != null && data.stages != null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[SaveSystem] 세이브를 읽지 못했습니다: {exception.Message}");
            data = null;
            return false;
        }
    }

    //임시 파일에 쓴 뒤 교체 (저장 도중 종료돼도 기존 세이브가 남음)
    private void Write(string json)
    {
        string temp = SavePath + ".tmp";
        try
        {
            File.WriteAllText(temp, json);
            if (File.Exists(SavePath))
                File.Replace(temp, SavePath, null);
            else
                File.Move(temp, SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[SaveSystem] 세이브를 쓰지 못했습니다: {exception.Message}");
        }
    }
}
