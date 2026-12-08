using System.Linq;
using UnityEngine;

//공용 트리의 특정 영웅 강화·유물 노드가 전투 중에 반응하는 곳 (대상 영웅은 HeroData로 판정 — 승급으로 특성이 바뀌어도 유지)
public class GrowthEffectSystem : Singleton<GrowthEffectSystem>
{
    [SerializeField] private HeroData ambusher;   //D12 그림자 걸음 대상 (매복자)
    [SerializeField] private HeroData trumpeter;           //D13 재정비 대상 (쌍검사)
    [SerializeField] private HeroData blesser;             //S9 헌신의 대가 대상 (축복자)
    [SerializeField] private HeroData evangelist;          //S10 마지막 기도 대상 (기도승)
    [SerializeField] private HeroData[] sacrificeHeroes;   //R1 희생의 성물 대상 (순교자, 축복자)
    [SerializeField] private HeroData shieldBearer;        //K11 선봉 방패 대상 (방패병)
    [SerializeField] private HeroData gatekeeper;          //K12 성문 수비 대상 (수문장)
    [SerializeField] private HeroData cavalry;             //D11 맹공 돌격 대상 (기병)
    [SerializeField] private TraitData[] chargeTraits;     //D11이 발동시키는 특성 (맹공, 맹공+)
    [SerializeField] private int breathHealAmount = 1;     //K13 반격의 숨: 1회 회복량
    [SerializeField] private int oathHealth = 1;           //R4 수호의 맹세: 맞는 순간 현재 체력이 이 이하면 보호
    [SerializeField] private int supplyHealthPercent = 50; //R3 비상 보급: 깃발 체력이 최대의 이 비율(%) 이하면 발동

    private int sacrificeReturnsLeft;   //R1: 이번 전투에 남은 카드 회수 횟수
    private int breathsLeft;            //K13: 이번 전투에 남은 깃발 회복 횟수
    private int oathsLeft;              //R4: 이번 전투에 남은 피해 무효 횟수
    private bool gateDefenseUsed;       //K12: 이번 전투에 이미 발동했는지
    private bool emergencySupplyUsed;   //R3: 이번 전투에 이미 발동했는지
    [SerializeField] private int reorganizeMaxSpeed = 1;   //D13 재정비: 이 속도 이하면 발동

    private void OnEnable()
    {
        ActionSystem.SubscribeReaction<PlayCardGA>(PlayCardPostReaction, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<KillGA>(KillPreReaction, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<TurnGA>(TurnPreReaction, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<DealDamageGA>(DealDamagePostReaction, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<ModifyStatGA>(ModifyStatPostReaction, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<AttackCoreGA>(AttackCorePostReaction, ReactionTiming.POST);
    }
    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<PlayCardGA>(PlayCardPostReaction, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnPostReaction, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<KillGA>(KillPreReaction, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<TurnGA>(TurnPreReaction, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<DealDamageGA>(DealDamagePostReaction, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<ModifyStatGA>(ModifyStatPostReaction, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<AttackCoreGA>(AttackCorePostReaction, ReactionTiming.POST);
    }

    //Publics
    //S10 마지막 기도: 속도 오라의 주인이 죽을 때 아군마다 덜 회수하는 속도 (기도승가 아니면 0)
    public int GetSpeedRevokeReduction(CombatantView owner)
        => owner is HeroView hero && hero.Hero.Data == evangelist
            ? GameSystem.Instance.GetGrowthBonus(GrowthNodeType.LAST_PRAYER)
            : 0;

    //R4 수호의 맹세: 쓰러지기 직전의 영웅이 받는 피해를 무효 (무효로 했으면 true)
    public bool TryBlockDamage(IDamageable target)
    {
        if (oathsLeft <= 0 || target is not HeroView hero || hero.CurrentHealth <= 0 || hero.CurrentHealth > oathHealth) return false;

        oathsLeft--;
        return true;
    }

    //Privates
    //D12 그림자 걸음: 정면 1칸에 적이 있어 빠른 발이 실패한 배치에서도 속도는 얻음
    private void PlayShadowStep(HeroView hero)
    {
        int speedBonus = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.SHADOW_STEP);
        if (speedBonus <= 0 || hero.Hero.Data != ambusher) return;

        TokenServiceAPI api = TokenSystem.Instance.API;
        if (api.GetTokenByPosition(api.GetTokenPosition(hero) + hero.FrontDirection) is not EnemyView) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, speedBonus, new() { hero }, hero));
    }

    //K11 선봉 방패: 같은 줄 정면에서 가장 가까운 적 용병의 공격력 감소 (하한 1은 EnemyView가 보장)
    private void PlayVanguardShield(HeroView hero)
    {
        int reduction = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.VANGUARD_SHIELD);
        if (reduction <= 0 || hero.Hero.Data != shieldBearer) return;

        TokenServiceAPI api = TokenSystem.Instance.API;
        for (Vector2Int pos = api.GetTokenPosition(hero) + hero.FrontDirection; api.IsBound(pos); pos += hero.FrontDirection)
        {
            if (api.GetTokenByPosition(pos) is not EnemyView enemy) continue;

            ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.DAMAGE, -reduction, new() { enemy }, hero));
            return;
        }
    }

    //R2 선봉의 깃발: 전투 덱에서 기본 속도가 가장 높은 영웅(동률이면 덱 앞쪽 — 정렬이 순서를 유지)은 배치될 때 속도 증가
    private void PlayVanguardBanner(HeroView hero)
    {
        int speedBonus = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.VANGUARD_BANNER);
        if (speedBonus <= 0 || hero.IsImmobile) return;
        if (hero.Hero != GameSystem.Instance.BattleDeck.OrderByDescending(h => h.Data.Speed).FirstOrDefault()) return;

        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, speedBonus, new() { hero }, hero));
    }

    //D11 맹공 돌격: 배치 즉시 맹공 발동 (맹공의 전투당 횟수에 포함)
    private void PlayChargeAssault(HeroView hero, PlayCardGA playCardGA)
    {
        int triggers = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.CHARGE_ASSAULT);
        if (triggers <= 0 || hero.Hero.Data != cavalry) return;

        foreach (Trait trait in hero.Traits)
        {
            if (!System.Array.Exists(chargeTraits, trait.IsFrom)) continue;

            for (int i = 0; i < triggers; i++)
                trait.Trigger(playCardGA);
        }
    }

    //D13 재정비: 라운드 종료 시 속도가 바닥난 쌍검사가 속도를 회복
    private void PlayReorganize()
    {
        int speedBonus = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.REORGANIZE);
        if (speedBonus <= 0) return;

        foreach (HeroView hero in TokenSystem.Instance.HeroViews)
        {
            if (hero == null || hero.Hero.Data != trumpeter || hero.CurrentHealth <= 0) continue;
            if (hero.IsImmobile || hero.Speed > reorganizeMaxSpeed) continue;

            ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.SPEED, speedBonus, new() { hero }, hero));
        }
    }

    //S9 헌신의 대가: 축복자가 사망하면 AP 획득 (최대 AP를 넘는 분은 버려짐)
    private void PlayDevotionReward(HeroView hero)
    {
        int ap = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.DEVOTION_REWARD);
        if (ap <= 0 || hero.Hero.Data != blesser) return;

        ActionSystem.Instance.AddReaction(new RefillAPGA(ap));
    }

    //R1 희생의 성물: 희생 영웅이 죽으면 그 카드를 다시 뽑을 수 있게 되돌림 (되돌린 때만 횟수 소모)
    private void PlaySacrificeRelic(HeroView hero)
    {
        if (sacrificeReturnsLeft <= 0 || System.Array.IndexOf(sacrificeHeroes, hero.Hero.Data) < 0) return;

        if (CardSystem.Instance.TryReturnToDrawPile(hero.Hero))
            sacrificeReturnsLeft--;
    }

    //K13 반격의 숨: 응수로 반격한 아군 깃발이 체력 회복
    private void PlayRetaliateBreath(HeroCaptainView captain)
    {
        if (breathsLeft <= 0 || captain.CurrentHealth <= 0 || captain.CurrentHealth >= captain.MaxHealth) return;

        breathsLeft--;
        captain.Heal(breathHealAmount);
    }

    //K12 성문 수비: 수문장이 요새화(자신에게 거는 체력 증가)로 처음 체력을 얻으면 공격력도 얻음
    private void PlayGateDefense(HeroView hero)
    {
        int damageBonus = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.GATE_DEFENSE);
        if (gateDefenseUsed || damageBonus <= 0 || hero.Hero.Data != gatekeeper) return;

        gateDefenseUsed = true;
        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.DAMAGE, damageBonus, new() { hero }, hero));
    }

    //R3 비상 보급: 아군 깃발이 위험해지면 AP 획득 (최대 AP를 넘는 분은 버려짐)
    private void PlayEmergencySupply()
    {
        int ap = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.EMERGENCY_SUPPLY);
        if (emergencySupplyUsed || ap <= 0) return;

        HeroCaptainView captain = HeroSystem.Instance.HeroCaptain;
        if (captain.CurrentHealth <= 0 || captain.CurrentHealth * 100 > captain.MaxHealth * supplyHealthPercent) return;

        emergencySupplyUsed = true;
        ActionSystem.Instance.AddReaction(new RefillAPGA(ap));
    }

    //Reactions
    private void PlayCardPostReaction(PlayCardGA playCardGA)
    {
        if (TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos) is not HeroView hero) return;

        PlayShadowStep(hero);
        PlayVanguardBanner(hero);
        PlayVanguardShield(hero);
        PlayChargeAssault(hero, playCardGA);
    }

    private void AutoBattleTurnPostReaction(AutoBattleTurnGA autoBattleTurnGA)
    {
        PlayReorganize();
    }

    private void KillPreReaction(KillGA killGA)   //PRE: 토큰이 파괴되기 전에 판정
    {
        if (killGA.Token is not HeroView hero) return;

        PlayDevotionReward(hero);
        PlaySacrificeRelic(hero);
    }

    private void TurnPreReaction(TurnGA turnGA)
    {
        if (turnGA.Type != TurnType.StartBattle) return;

        sacrificeReturnsLeft = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.SACRIFICE_RELIC);
        breathsLeft = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.RETALIATE_BREATH);
        oathsLeft = GameSystem.Instance.GetGrowthBonus(GrowthNodeType.GUARDIAN_OATH);
        gateDefenseUsed = false;
        emergencySupplyUsed = false;
    }

    private void ModifyStatPostReaction(ModifyStatGA modifyStatGA)
    {
        if (modifyStatGA.StatType != StatType.HEALTH || modifyStatGA.Amount <= 0) return;

        if (modifyStatGA.Caster is HeroView hero && modifyStatGA.Targets.Contains(hero))
            PlayGateDefense(hero);
    }

    private void AttackCorePostReaction(AttackCoreGA attackCoreGA)
    {
        bool isEnemyHit = !attackCoreGA.IsMissed && attackCoreGA.Caster != null && attackCoreGA.Caster is not HeroView;   //Caster 없음 = 플레이어 스킬의 적 깃발 공격
        if (isEnemyHit)
            PlayEmergencySupply();
    }

    private void DealDamagePostReaction(DealDamageGA dealDamageGA)   //아군 깃발이 시전자인 피해 = 응수
    {
        if (dealDamageGA.Caster is HeroCaptainView captain)
            PlayRetaliateBreath(captain);
    }
}
