using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

//특성 발동 감탄사 연출(CFXR 텍스트) 전용 시스템 (GA 없이 Trait.Trigger에서 직접 호출)
//공격·피해 계열 효과는 POW, 그 외(버프·성장·회복·지원)는 WOW!
public class TraitVFXSystem : Singleton<TraitVFXSystem>
{
    private const string SortingLayerName = "SFX";   //이펙트 전용 정렬 레이어 (Token·Projection 위)

    [SerializeField] private GameObject powPrefab;
    [SerializeField] private GameObject wowPrefab;
    [SerializeField] private int maxConcurrent = 4;       //종류별 동시 재생 상한 (넘으면 생략해 화면 가림 방지)
    [SerializeField] private float lifetime = 1.5f;       //재생 후 비활성화까지의 시간 (프리팹에 자동 정리가 없어 직접 회수)
    [SerializeField] private float height = 0.8f;         //토큰 모델 기준 재생 높이

    private readonly List<GameObject> powPool = new();
    private readonly List<GameObject> wowPool = new();

    public void Play(TraitEffect effect, Token owner)
    {
        if (effect == null) return;

        Play(IsAttackEffect(effect), owner);
    }

    //효과 클래스 없이 직접 종류를 지정 (적 대장처럼 Trait을 거치지 않는 발동 표시용)
    public void Play(bool isAttack, Token owner)
    {
        if (owner == null) return;

        GameObject vfx = Get(isAttack ? powPool : wowPool, isAttack ? powPrefab : wowPrefab);
        if (vfx == null) return;

        vfx.transform.position = owner.Model.transform.position + Vector3.up * height;
        vfx.SetActive(true);
        DOVirtual.DelayedCall(lifetime, () => vfx.SetActive(false)).SetLink(vfx);
    }

    //공격·피해 계열 효과 여부 (목록 밖은 전부 WOW!)
    private static bool IsAttackEffect(TraitEffect effect)
    {
        return effect is ExtraAttackEffect
            or CounterAttackEffect
            or RetaliateEffect
            or SniperEffect
            or DamageAllOpponentsBySpeedEffect
            or KillerAttackAllOpponentsEffect;
    }

    //비활성 개체를 재사용하고, 없으면 상한까지만 새로 생성 (상한이면 null)
    private GameObject Get(List<GameObject> pool, GameObject prefab)
    {
        if (prefab == null) return null;

        foreach (GameObject vfx in pool)
        {
            if (!vfx.activeSelf) return vfx;
        }

        if (pool.Count >= maxConcurrent) return null;

        GameObject created = Instantiate(prefab, TokenSystem.Instance.IsoWorld.transform);
        foreach (ParticleSystemRenderer particleRenderer in created.GetComponentsInChildren<ParticleSystemRenderer>(true))
            particleRenderer.sortingLayerName = SortingLayerName;   //Default 레이어면 Token/Grid 레이어 뒤에 가려짐
        created.SetActive(false);
        pool.Add(created);
        return created;
    }
}
