using UnityEngine;

[CreateAssetMenu(menuName = "Data/Totem Boss")]
public class TotemBossData : ScriptableObject   //챌린지 적 대장 신교의 토템 (체력은 StageData.EnemyCoreHealth가 대신함, 특성 2개)
{
    [field: SerializeField] public string Name { get; private set; } = "신교의 토템";
    [field: SerializeField, TextArea] public string Description { get; private set; }   //한 줄 소개
    [field: SerializeField] public Sprite Sprite { get; private set; }                  //적 깃발 모델을 대신해 보일 이미지
    [field: SerializeField] public EnemyData Flower { get; private set; }               //영양 방출이 반응하는 몬스터 (식인 꽃)

    [Header("영양 분배 — 폭식이 발동할 때마다 무작위 몬스터 1마리에게 체력")]
    [field: SerializeField] public int NutrientAmount { get; private set; } = 2;
    [field: SerializeField] public string NutrientName { get; private set; } = "영양 분배";
    [field: SerializeField, TextArea] public string NutrientDescription { get; private set; }   //{0} = NutrientAmount

    [Header("영양 방출 — 식인 꽃이 죽을 때마다 다음 적 턴에 무작위 라인의 영웅 전원 피해")]
    [field: SerializeField] public int BurstDamage { get; private set; } = 1;   //정보 패널의 공격력 표시값과 같음 (토템이 직접 공격하지는 않음)
    [field: SerializeField] public string BurstName { get; private set; } = "영양 방출";
    [field: SerializeField, TextArea] public string BurstDescription { get; private set; }      //{0} = BurstDamage

    public string GetNutrientText() => string.Format(NutrientDescription, NutrientAmount);
    public string GetBurstText() => string.Format(BurstDescription, BurstDamage);
}
