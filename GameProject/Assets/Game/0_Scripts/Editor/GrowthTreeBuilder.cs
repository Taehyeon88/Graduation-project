using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

//공용 트리 콘텐츠 기획서 3장의 노드 50개를 에셋으로 만들고 StageScene의 슬롯을 다시 배치하는 1회성 도구
//실행하면 노드 폴더의 기존 에셋과 씬의 기존 슬롯을 지우고 새로 만든다 (되돌리기는 git)
public static class GrowthTreeBuilder
{
    private const string NodeFolder = "Assets/Game/1_Datas/15.GrowthNodes";
    private const string ScenePath = "Assets/Game/2_Scenes/StageScene.unity";
    private const int RelicCost = 3;

    private static readonly Vector2 SlotSize = new(100f, 44f);
    private static readonly Vector2 CellSize = new(108f, 54f);   //배치 격자 한 칸 (본부 = 0,0)

    private struct Node
    {
        public string Code, Title, Effect, Prerequisites;
        public GrowthBranchType Branch;
        public GrowthNodeType Type;
        public int Amount;
        public Vector2 Cell;
    }

    private static Node N(string code, string title, GrowthNodeType type, int amount, string effect, string prerequisites, float x, float y) => new()
    {
        Code = code,
        Title = title,
        Type = type,
        Amount = amount,
        Effect = effect,
        Prerequisites = prerequisites,
        Cell = new Vector2(x, y),
        Branch = code[0] switch
        {
            'T' => GrowthBranchType.TACTICS,
            'D' => GrowthBranchType.DEALER,
            'K' => GrowthBranchType.TANK,
            'S' => GrowthBranchType.SUPPORTER,
            _ => GrowthBranchType.RELIC,   //R1~R4, X
        },
    };

    private static Node[] Table() => new[]
    {
        //전술·자원 (위)
        N("T1", "보급 상자", GrowthNodeType.FREE_DRAW, 1, "전투당 무료 카드 뽑기 +{0}회", "", 0, 1),
        N("T2", "단도 연마 I", GrowthNodeType.DAGGER_DAMAGE, 1, "단도 피해 +{0}", "T1", -0.5f, 2),
        N("T3", "준비된 손", GrowthNodeType.START_DRAW, 1, "시작 드로우 +{0}장", "T1", 0.5f, 2),
        N("T4", "단도 연마 II", GrowthNodeType.DAGGER_DAMAGE, 1, "단도 피해 +{0}", "T2", -1.5f, 3),
        N("T5", "단도 보급 I", GrowthNodeType.DAGGER_USES, 1, "단도 전투당 횟수 +{0}", "T2", -0.5f, 3),
        N("T6", "덱 슬롯", GrowthNodeType.DECK_SLOT, 1, "덱 선택 슬롯 +{0}", "T3", 0.5f, 3),
        N("T7", "단도 보급 II", GrowthNodeType.DAGGER_USES, 1, "단도 전투당 횟수 +{0}", "T5", -0.5f, 4),

        //딜러 (오른쪽)
        N("D1", "치명타 훈련 I", GrowthNodeType.HERO_CRITICAL, 5, "영웅 치명타 확률 +{0}%p", "", 1, 0),
        N("D2", "딜러 공격력 I", GrowthNodeType.HERO_DAMAGE, 1, "딜러 영웅 공격력 +{0}", "D1", 2, 1),
        N("D3", "딜러 체력 I", GrowthNodeType.PLACED_HERO_HEALTH, 1, "딜러 영웅 체력 +{0}", "D1", 2, 0),
        N("D4", "딜러 속도 I", GrowthNodeType.ROLE_SPEED, 1, "딜러 영웅 속도 +{0}", "D1", 2, -1),
        N("D5", "치명타 훈련 II", GrowthNodeType.HERO_CRITICAL, 5, "영웅 치명타 확률 +{0}%p", "D1", 2, 2),
        N("D6", "딜러 공격력 II", GrowthNodeType.HERO_DAMAGE, 1, "딜러 영웅 공격력 +{0}", "D2", 3, 1),
        N("D7", "딜러 체력 II", GrowthNodeType.PLACED_HERO_HEALTH, 1, "딜러 영웅 체력 +{0}", "D3", 3, 0),
        N("D8", "딜러 속도 II", GrowthNodeType.ROLE_SPEED, 1, "딜러 영웅 속도 +{0}", "D4", 3, -1),
        N("D9", "치명타 훈련 III", GrowthNodeType.HERO_CRITICAL, 5, "영웅 치명타 확률 +{0}%p", "D5", 3, 2),
        N("D10", "치명타 훈련 IV", GrowthNodeType.HERO_CRITICAL, 5, "영웅 치명타 확률 +{0}%p", "D9", 4, 2),
        N("D11", "맹공 돌격", GrowthNodeType.CHARGE_ASSAULT, 1, "(기병) 카드로 배치될 때 맹공 {0}회 즉시 발동", "D6", 4, 1),
        N("D12", "그림자 걸음", GrowthNodeType.SHADOW_STEP, 2, "(매복자) 빠른 발이 실패해도 속도 +{0}", "D8", 4, -1),
        N("D13", "재정비", GrowthNodeType.REORGANIZE, 1, "(나팔수) 라운드 종료 시 속도가 1 이하면 속도 +{0}", "D8", 4, -2),
        N("D14", "노련함 I", GrowthNodeType.CRITICAL_DAMAGE, 10, "치명타 추가 피해 +{0}%p", "D10", 5, 2),
        N("D15", "노련함 II", GrowthNodeType.CRITICAL_DAMAGE, 10, "치명타 추가 피해 +{0}%p", "D14", 5, 3),

        //탱커 (왼쪽)
        N("K1", "깃발의 체력", GrowthNodeType.CAPTAIN_HEALTH, 1, "아군 깃발 체력 +{0}", "", -1, 0),
        N("K2", "응수", GrowthNodeType.RETALIATE_UNLOCK, 1, "아군 깃발이 응수를 얻음 (공격력 1)", "K1", -2, 2),
        N("K3", "탱커 공격력 I", GrowthNodeType.HERO_DAMAGE, 1, "탱커 영웅 공격력 +{0}", "K1", -2, 1),
        N("K4", "탱커 체력 I", GrowthNodeType.PLACED_HERO_HEALTH, 1, "탱커 영웅 체력 +{0}", "K1", -2, 0),
        N("K5", "탱커 속도 I", GrowthNodeType.ROLE_SPEED, 1, "탱커 영웅 속도 +{0}", "K1", -2, -1),
        N("K6", "응수 강화 I", GrowthNodeType.RETALIATE_DAMAGE, 1, "아군 깃발 공격력 +{0}", "K2", -3, 2),
        N("K7", "탱커 공격력 II", GrowthNodeType.HERO_DAMAGE, 1, "탱커 영웅 공격력 +{0}", "K3", -3, 1),
        N("K8", "탱커 체력 II", GrowthNodeType.PLACED_HERO_HEALTH, 1, "탱커 영웅 체력 +{0}", "K4", -3, 0),
        N("K9", "탱커 속도 II", GrowthNodeType.ROLE_SPEED, 1, "탱커 영웅 속도 +{0}", "K5", -3, -1),
        N("K10", "응수 강화 II", GrowthNodeType.RETALIATE_DAMAGE, 1, "아군 깃발 공격력 +{0}", "K6", -4, 2),
        N("K11", "선봉 방패", GrowthNodeType.VANGUARD_SHIELD, 1, "(방패병) 배치 시 정면 적 용병의 공격력 -{0}", "K8", -4, 1),
        N("K12", "성문 수비", GrowthNodeType.GATE_DEFENSE, 1, "(수문장) 요새화로 처음 체력을 얻을 때 공격력 +{0}", "K8", -4, 0),
        N("K13", "반격의 숨", GrowthNodeType.RETALIATE_BREATH, 2, "응수가 발동하면 아군 깃발 체력 1 회복, 전투당 {0}회", "K10", -5, 2),

        //서포터 (아래)
        N("S1", "회복 기도 I", GrowthNodeType.HEAL_PRAYER, 1, "라운드 종료 시 가장 다친 아군 1명 체력 1 회복, 전투당 {0}회", "", 0, -1),
        N("S2", "서포터 공격력 I", GrowthNodeType.HERO_DAMAGE, 1, "서포터 영웅 공격력 +{0}", "S1", -1.5f, -2),
        N("S3", "서포터 체력 I", GrowthNodeType.PLACED_HERO_HEALTH, 1, "서포터 영웅 체력 +{0}", "S1", -0.5f, -2),
        N("S4", "서포터 속도 I", GrowthNodeType.ROLE_SPEED, 1, "서포터 영웅 속도 +{0}", "S1", 0.5f, -2),
        N("S5", "회복 기도 II", GrowthNodeType.HEAL_PRAYER, 1, "회복 기도 전투당 횟수 +{0}", "S1", 1.5f, -2),
        N("S6", "서포터 공격력 II", GrowthNodeType.HERO_DAMAGE, 1, "서포터 영웅 공격력 +{0}", "S2", -1.5f, -3),
        N("S7", "서포터 체력 II", GrowthNodeType.PLACED_HERO_HEALTH, 1, "서포터 영웅 체력 +{0}", "S3", -0.5f, -3),
        N("S8", "서포터 속도 II", GrowthNodeType.ROLE_SPEED, 1, "서포터 영웅 속도 +{0}", "S4", 0.5f, -3),
        N("S9", "헌신의 대가", GrowthNodeType.DEVOTION_REWARD, 1, "(축복자) 사망하면 AP +{0}", "S6", -1.5f, -4),
        N("S10", "마지막 기도", GrowthNodeType.LAST_PRAYER, 1, "(전도) 죽을 때 회수되는 속도가 {0} 줄어듦", "S8", 0.5f, -4),

        //유물
        N("R1", "희생의 성물", GrowthNodeType.SACRIFICE_RELIC, 1, "희생 영웅이 죽으면 카드를 뽑을 더미로 되돌림, 전투당 {0}회", "S9,S10", -0.5f, -5),
        N("R2", "선봉의 깃발", GrowthNodeType.VANGUARD_BANNER, 2, "전투 시작 시 기본 속도가 가장 높은 영웅 속도 +{0}", "D12,D13", 5, -2),
        N("R3", "비상 보급", GrowthNodeType.EMERGENCY_SUPPLY, 2, "아군 깃발 체력이 절반 이하가 되면 AP +{0}, 전투당 1회", "T1,K2", -2, 4),
        N("R4", "수호의 맹세", GrowthNodeType.GUARDIAN_OATH, 1, "체력 1인 아군 영웅이 처음 받는 피해 {0}회 무효", "K11,K13", -5, 0),
        N("X", "용병단 깃발", GrowthNodeType.MAX_AP, 1, "최대 AP +{0}", "R1,R2,R4", 0, 6),
    };

    [MenuItem("Tools/Growth Tree/Rebuild")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[GrowthTree] 플레이를 멈추고 실행하세요.");
            return;
        }
        if (!EditorUtility.DisplayDialog("공용 트리 다시 만들기", "노드 에셋과 StageScene의 노드 슬롯을 지우고 새로 만듭니다.", "실행", "취소")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Build();
    }

    //확인 창 없이 실행 (StageScene을 열어 바꾸고 저장 — 열린 씬에 저장 안 된 변경이 없을 때 호출)
    public static void Build()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        GrowthNodeUI ui = Object.FindFirstObjectByType<GrowthNodeUI>(FindObjectsInactive.Include);
        GrowthNodeSystem system = Object.FindFirstObjectByType<GrowthNodeSystem>(FindObjectsInactive.Include);
        if (ui == null || system == null)
        {
            Debug.LogError("[GrowthTree] StageScene에서 GrowthNodeUI 또는 GrowthNodeSystem을 찾지 못했습니다.");
            return;
        }

        SerializedObject uiObject = new(ui);
        List<GrowthNodeSlotUI> oldSlots = ReadArray<GrowthNodeSlotUI>(uiObject.FindProperty("slots")).Where(slot => slot != null).ToList();
        if (oldSlots.Count == 0)
        {
            Debug.LogError("[GrowthTree] 본으로 쓸 기존 슬롯이 없습니다.");
            return;
        }
        //튜토리얼이 지목하는 슬롯의 숨김 설정은 기존 값을 이어받는다
        TutorialTarget oldTarget = oldSlots.Select(slot => slot.GetComponent<TutorialTarget>()).FirstOrDefault(target => target != null);
        bool hideUntilRevealed = oldTarget != null && new SerializedObject(oldTarget).FindProperty("hideUntilRevealed").boolValue;

        Node[] table = Table();
        GrowthNodeData[] assets = CreateAssets(table);
        GrowthNodeSlotUI[] slots = CreateSlots(table, assets, oldSlots[0], hideUntilRevealed);
        foreach (GrowthNodeSlotUI slot in oldSlots) Object.DestroyImmediate(slot.gameObject);

        WriteArray(uiObject.FindProperty("slots"), slots);
        RectTransform headquarters = (RectTransform)uiObject.FindProperty("headquarters").objectReferenceValue;
        headquarters.anchoredPosition = Vector2.zero;
        headquarters.sizeDelta = SlotSize;
        foreach (TMP_Text text in headquarters.GetComponentsInChildren<TMP_Text>(true))
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 8f;
            text.fontSizeMax = 16f;
        }
        uiObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject systemObject = new(system);
        WriteArray(systemObject.FindProperty("nodes"), assets);
        systemObject.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SaveCatalogBuilder.Rebuild();
        Debug.Log($"[GrowthTree] 노드 {assets.Length}개 생성·배치 완료 (별 합계 {assets.Sum(node => node.Cost)})");
    }

    private static GrowthNodeData[] CreateAssets(Node[] table)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:GrowthNodeData", new[] { NodeFolder }))
            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

        Dictionary<string, GrowthNodeData> byCode = new();
        foreach (Node node in table)
        {
            GrowthNodeData asset = ScriptableObject.CreateInstance<GrowthNodeData>();
            AssetDatabase.CreateAsset(asset, $"{NodeFolder}/{node.Code}_{node.Title}.asset");
            byCode.Add(node.Code, asset);
        }

        foreach (Node node in table)
        {
            SerializedObject asset = new(byCode[node.Code]);
            Field(asset, "Code").stringValue = node.Code;
            Field(asset, "Branch").intValue = (int)node.Branch;
            Field(asset, "MaxLevel").intValue = 1;
            Field(asset, "Cost").intValue = node.Branch == GrowthBranchType.RELIC ? RelicCost : 1;
            Field(asset, "Type").intValue = (int)node.Type;
            Field(asset, "AmountPerLevel").intValue = node.Amount;
            Field(asset, "EffectFormat").stringValue = node.Effect;

            string[] codes = node.Prerequisites.Split(',', System.StringSplitOptions.RemoveEmptyEntries);
            SerializedProperty prerequisites = Field(asset, "Prerequisites");
            prerequisites.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                SerializedProperty element = prerequisites.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Node").objectReferenceValue = byCode[codes[i]];
                element.FindPropertyRelative("Level").intValue = 1;
            }
            asset.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(byCode[node.Code]);
        }

        AssetDatabase.SaveAssets();
        return table.Select(node => byCode[node.Code]).ToArray();
    }

    private static GrowthNodeSlotUI[] CreateSlots(Node[] table, GrowthNodeData[] assets, GrowthNodeSlotUI template, bool hideUntilRevealed)
    {
        GrowthNodeSlotUI[] slots = new GrowthNodeSlotUI[table.Length];
        for (int i = 0; i < table.Length; i++)
        {
            GrowthNodeSlotUI slot = Object.Instantiate(template, template.transform.parent);
            slot.name = $"Node_{table[i].Code}";
            slot.RectTransform.anchoredPosition = Vector2.Scale(table[i].Cell, CellSize);
            slot.RectTransform.sizeDelta = SlotSize;

            SerializedObject slotObject = new(slot);
            slotObject.FindProperty("node").objectReferenceValue = assets[i];
            slotObject.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text label = (TMP_Text)slotObject.FindProperty("label").objectReferenceValue;
            label.enableAutoSizing = true;
            label.fontSizeMin = 8f;
            label.fontSizeMax = 15f;

            foreach (TutorialTarget copied in slot.GetComponents<TutorialTarget>()) Object.DestroyImmediate(copied);
            if (table[i].Code is "K1" or "K2")
            {
                SerializedObject target = new(slot.gameObject.AddComponent<TutorialTarget>());
                target.FindProperty("id").stringValue = $"growth_node_{table[i].Code.ToLowerInvariant()}";
                target.FindProperty("hideUntilRevealed").boolValue = hideUntilRevealed;
                target.ApplyModifiedPropertiesWithoutUndo();
            }
            slots[i] = slot;
        }
        return slots;
    }

    private static SerializedProperty Field(SerializedObject target, string property)
        => target.FindProperty($"<{property}>k__BackingField");

    private static IEnumerable<T> ReadArray<T>(SerializedProperty array) where T : Object
        => Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue as T);

    private static void WriteArray<T>(SerializedProperty array, T[] values) where T : Object
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
