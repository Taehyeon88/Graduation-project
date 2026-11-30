using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "SaveCatalog", menuName = "Data/SaveCatalog")]
public class SaveCatalog : ScriptableObject   //저장 파일의 Id·코드·이름 → 데이터 에셋 조회표 (에디터 메뉴 Tools/Save Catalog/Rebuild로 채움)
{
    [field: SerializeField] public HeroData[] Heroes { get; private set; }
    [field: SerializeField] public TraitData[] Traits { get; private set; }
    [field: SerializeField] public RumorData[] Rumors { get; private set; }
    [field: SerializeField] public StructureData[] Structures { get; private set; }
    [field: SerializeField] public GrowthNodeData[] Nodes { get; private set; }

    private Dictionary<int, HeroData> heroById;
    private Dictionary<int, TraitData> traitById;
    private Dictionary<int, RumorData> rumorById;
    private Dictionary<string, StructureData> structureByName;
    private Dictionary<string, GrowthNodeData> nodeByCode;

    //못 찾으면 null (호출한 쪽이 세이브 손상으로 처리)
    public HeroData FindHero(int id) => Find(ref heroById, Heroes, h => h.Id, id);
    public TraitData FindTrait(int id) => Find(ref traitById, Traits, t => t.Id, id);
    public RumorData FindRumor(int id) => Find(ref rumorById, Rumors, r => r.Id, id);
    public StructureData FindStructure(string name) => Find(ref structureByName, Structures, s => s.name, name);
    public GrowthNodeData FindNode(string code) => Find(ref nodeByCode, Nodes, n => n.Code, code);

    private static T Find<TKey, T>(ref Dictionary<TKey, T> cache, T[] source, System.Func<T, TKey> keySelector, TKey key) where T : Object
    {
        if (cache == null)
            cache = (source ?? new T[0]).Where(item => item != null).GroupBy(keySelector).ToDictionary(group => group.Key, group => group.First());
        return cache.TryGetValue(key, out T found) ? found : null;
    }

#if UNITY_EDITOR
    //에디터 메뉴가 호출 (프로젝트의 모든 해당 에셋을 모음)
    public void SetAll(HeroData[] heroes, TraitData[] traits, RumorData[] rumors, StructureData[] structures, GrowthNodeData[] nodes)
    {
        Heroes = heroes;
        Traits = traits;
        Rumors = rumors;
        Structures = structures;
        Nodes = nodes;
        heroById = null;
        traitById = null;
        rumorById = null;
        structureByName = null;
        nodeByCode = null;
    }
#endif
}
