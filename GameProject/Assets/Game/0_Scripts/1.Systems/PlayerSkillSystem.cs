using UnityEngine;

public class PlayerSkillSystem : Singleton<PlayerSkillSystem>
{
    public const int APCost = 1;   //모든 플레이어 스킬 공통 AP 소모

    [SerializeField] private PlayerSkillData skillData;   //플레이어 스킬은 1개만 존재

    public PlayerSkillData SkillData => skillData;
    public int MaxUses { get; private set; }         //이번 전투의 최대 사용 횟수 (HUD 표시용)
    public int RemainingUses { get; private set; }
    private bool usedThisTurn;   //플레이어 스킬은 한 턴에 1번만
    public bool UsedThisTurn => usedThisTurn;   //툴팁의 사용 불가 사유 표시용

    private void OnEnable()
    {
        ActionSystem.SubscribeReaction<TurnGA>(TurnGAPreReaction, ReactionTiming.PRE);
    }
    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<TurnGA>(TurnGAPreReaction, ReactionTiming.PRE);
    }

    public bool CanUse()
    {
        return TurnSystem.Instance.CurrentTurn == TurnType.Player
            && !ActionSystem.Instance.IsPerforming
            && !usedThisTurn
            && RemainingUses > 0
            && TutorialSystem.AllowsDagger(null)
            && APSystem.Instance.HasEnoughAP(APCost);
    }

    //남은 횟수를 모두 깃발에 쓰면 깃발을 부술 수 있는가 (병력 소진 패배 판정용, AP·턴 제한은 보지 않음)
    public bool CanBreakFlag(int flagHealth)
    {
        return RemainingUses * skillData.Skill.GetFlagDamage() >= flagHealth;
    }

    //대상이 유효할 때만 AP·횟수를 소모하고 스킬 실행
    public bool TryUse(Token target)
    {
        if (!CanUse() || !skillData.Skill.IsValidTarget(target) || !TutorialSystem.AllowsDagger(target)) return false;

        GameAction skillAction = skillData.Skill.CreateAction(target);
        skillAction.PreReactions.Add((new SpendAPGA(APCost), null));

        RemainingUses--;
        usedThisTurn = true;
        ActionSystem.Instance.Perform(skillAction);
        return true;
    }

    //Reactions
    private void TurnGAPreReaction(TurnGA turnGA)
    {
        if (turnGA.Type == TurnType.StartBattle)
        {
            MaxUses = skillData.MaxUses + GameSystem.Instance.GetGrowthBonus(GrowthNodeType.DAGGER_USES);   //공용 트리 단도 보급
            RemainingUses = MaxUses;
            usedThisTurn = false;
        }
        else if (turnGA.Type == TurnType.Player)
        {
            usedThisTurn = false;
        }
    }
}
