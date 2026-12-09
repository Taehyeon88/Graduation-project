using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//챌린지 적 대장 신교의 토템 (체력은 적 깃발 체력이 대신함). 스테이지에 TotemBoss가 있을 때만 동작
// - 영양 분배: 식인 꽃의 폭식이 발동할 때마다 무작위 몬스터 1마리에게 체력 증가
// - 영양 방출: 식인 꽃이 죽을 때마다 다음 적 턴 시작에 무작위 라인의 영웅 전원 피해 (무작위는 재미를 위해 그대로 둠, 12/10)
//발동은 Trait을 거치지 않으므로 소리·VFX·떠오르는 문구를 여기서 직접 표시 (표시 전용, 게임 상태에는 영향 없음)
public class TotemBossSystem : Singleton<TotemBossSystem>
{
    private const int TraitSoundId = 4003;   //Trait.Trigger의 특성 발동음과 같음

    private int pendingBursts;   //아직 방출하지 않은 식인 꽃 사망 수

    public int PendingBursts => pendingBursts;   //정보 패널의 '방출 대기' 표시용

    private TotemBossData Boss => GameSystem.Instance != null && GameSystem.Instance.CurrentStageData != null
        ? GameSystem.Instance.CurrentStageData.TotemBoss
        : null;

    private Token BossToken => EnemySystem.Instance != null ? EnemySystem.Instance.EnemyFlag : null;   //토템은 적 깃발 자리에 있음

    private void OnEnable()
    {
        GluttonyEffect.Triggered += GluttonyTriggered;
        ActionSystem.SubscribeReaction<KillGA>(KillPreReaction, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<TurnGA>(TurnPreReaction, ReactionTiming.PRE);
    }

    private void OnDisable()
    {
        GluttonyEffect.Triggered -= GluttonyTriggered;
        ActionSystem.UnsubscribeReaction<KillGA>(KillPreReaction, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<TurnGA>(TurnPreReaction, ReactionTiming.PRE);
    }

    //Handlers
    private void GluttonyTriggered(CombatantView flower)
    {
        TotemBossData boss = Boss;
        if (boss == null) return;

        List<EnemyView> candidates = TokenSystem.Instance.EnemyViews.Where(enemy => enemy != null).ToList();
        if (candidates.Count == 0) return;

        EnemyView target = candidates[Random.Range(0, candidates.Count)];
        ActionSystem.Instance.AddReaction(new ModifyStatGA(StatType.HEALTH, boss.NutrientAmount, new() { target }, null));

        ShowActivation(boss.NutrientName, false);
        if (FloatingTextSystem.Instance != null) FloatingTextSystem.Instance.ShowLabel(target, $"체력 +{boss.NutrientAmount}");
        if (TraitVFXSystem.Instance != null) TraitVFXSystem.Instance.Play(false, target);
    }

    //Reactions
    private void KillPreReaction(KillGA killGA)
    {
        TotemBossData boss = Boss;
        if (boss == null || boss.Flower == null) return;

        if (killGA.Token is EnemyView enemy && enemy.TokenData == boss.Flower)
        {
            pendingBursts++;
            if (FloatingTextSystem.Instance != null) FloatingTextSystem.Instance.ShowLabel(BossToken, $"{boss.BurstName} 예약");
        }
    }

    private void TurnPreReaction(TurnGA turnGA)
    {
        TotemBossData boss = Boss;
        if (boss == null || turnGA.Type != TurnType.Enemy) return;

        TokenServiceAPI api = TokenSystem.Instance.API;
        for (; pendingBursts > 0; pendingBursts--)
        {
            int line = Random.Range(0, TokenSystem.Instance.gridHeight);
            List<IDamageable> targets = TokenSystem.Instance.HeroViews
                .Where(hero => hero != null && api.GetTokenPosition(hero).y == line)
                .Cast<IDamageable>()
                .ToList();

            ShowActivation(targets.Count > 0 ? $"{boss.BurstName}!" : $"{boss.BurstName} (빈 라인)", true);
            if (targets.Count > 0)
                ActionSystem.Instance.AddReaction(new DealDamageGA(boss.BurstDamage, targets, null));
        }
    }

    //토템 위에 발동 문구·VFX·소리 (표시 전용)
    private void ShowActivation(string label, bool isAttack)
    {
        Token boss = BossToken;
        if (FloatingTextSystem.Instance != null) FloatingTextSystem.Instance.ShowLabel(boss, label);
        if (TraitVFXSystem.Instance != null) TraitVFXSystem.Instance.Play(isAttack, boss);
        if (SoundSystem.Instance != null) SoundSystem.Instance.PlaySound(TraitSoundId);
    }
}
