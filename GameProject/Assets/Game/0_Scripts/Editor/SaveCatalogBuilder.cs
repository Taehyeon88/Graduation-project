using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SaveCatalogBuilder   //SaveCatalog를 프로젝트의 모든 해당 에셋으로 채움 (신규 영웅·특성 추가 후 다시 실행)
{
    private const string CatalogPath = "Assets/Game/1_Datas/SaveCatalog.asset";

    [MenuItem("Tools/Save Catalog/Rebuild")]
    public static void Rebuild()
    {
        SaveCatalog catalog = AssetDatabase.LoadAssetAtPath<SaveCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        catalog.SetAll(
            FindAll<HeroData>(),
            FindAll<TraitData>(),
            FindAll<RumorData>(),
            FindAll<StructureData>(),
            FindAll<GrowthNodeData>());

        CheckDuplicates("영웅", catalog.Heroes.Select(h => h.Id.ToString()));
        CheckDuplicates("특성", catalog.Traits.Select(t => t.Id.ToString()));
        CheckDuplicates("소문", catalog.Rumors.Select(r => r.Id.ToString()));
        CheckDuplicates("구조물 이름", catalog.Structures.Select(s => s.name));
        CheckDuplicates("트리 노드 코드", catalog.Nodes.Select(n => n.Code));

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SaveCatalog] 영웅 {catalog.Heroes.Length} / 특성 {catalog.Traits.Length} / 소문 {catalog.Rumors.Length} / 구조물 {catalog.Structures.Length} / 노드 {catalog.Nodes.Length}");
    }

    private static T[] FindAll<T>() where T : Object
        => AssetDatabase.FindAssets($"t:{typeof(T).Name}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(asset => asset != null)
            .ToArray();

    //저장 키가 겹치면 불러올 때 엉뚱한 에셋이 선택되므로 경고
    private static void CheckDuplicates(string kind, IEnumerable<string> keys)
    {
        foreach (var group in keys.GroupBy(key => key).Where(group => group.Count() > 1))
            Debug.LogError($"[SaveCatalog] {kind} '{group.Key}'이(가) {group.Count()}개 겹침 — 저장·불러오기가 하나로 합쳐집니다");
    }
}
