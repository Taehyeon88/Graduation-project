using UnityEngine;

[CreateAssetMenu(menuName = "Data/Token/HeroCaptain")]
public class HeroCaptainData : CombatantData   //아군 코어(용병대장), 기본 특성 없음 (응수는 공용 트리로 해금)
{
    [field: SerializeField] public TraitData RetaliateTrait { get; private set; }   //공용 트리 해금 시 부여하는 특성
}
