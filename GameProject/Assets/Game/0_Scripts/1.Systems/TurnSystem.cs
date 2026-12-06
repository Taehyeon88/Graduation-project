using DG.Tweening;
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public class TurnSystem : Singleton<TurnSystem>
{
    [Header("Element")]
    [SerializeField] private TurnPopUpUI turnPopUpUI;
    public TurnType CurrentTurn => currentTurn;
    public int CurrentTurn_Number => currentTurnNumber;

    private TurnType currentTurn = TurnType.GameSetUp;
    private int currentTurnNumber = 0;

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<TurnGA>(TurnGAPerformer);
        ActionSystem.AttachPerformer<AutoBattleTurnGA>(AutoBattleTurnGAPerformer);
        ActionSystem.SubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnGAPreReaction, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnGAPostReaction, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<TurnGA>(TurnGAPreReaction, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<TurnGA>(TurnGAPostReaction, ReactionTiming.POST);
    }

    private void OnDisable()
    {
        ActionSystem.DetachPerformer<TurnGA>();
        ActionSystem.DetachPerformer<AutoBattleTurnGA>();
        ActionSystem.UnsubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnGAPreReaction, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<AutoBattleTurnGA>(AutoBattleTurnGAPostReaction, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<TurnGA>(TurnGAPreReaction, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<TurnGA>(TurnGAPostReaction, ReactionTiming.POST);
    }

    private IEnumerator TurnGAPerformer(TurnGA turnGA)
    {
        //게임 시작 턴 시작 이후, 0라운드 적 턴 시작 (끝나면 플레이어 턴)
        if (turnGA.Type == TurnType.StartBattle)
        {
            TurnGA enemyTurnGA = new(TurnType.Enemy);
            ActionSystem.Instance.AddReaction(enemyTurnGA);
        }
        else if (turnGA.Type == TurnType.Enemy)
        {
            if (currentTurnNumber > 0)   //0라운드 적 턴은 팝업 생략
            {
                Tween direct = turnPopUpUI.GetTurnPopUpTween(TurnType.Enemy, currentTurnNumber);   //턴 팝업 연출
                direct?.Restart();
                yield return direct?.WaitForCompletion();
            }

            //적 AI 단계를 순서대로 큐잉 (자리 비우기 → 깃발 막기 → 생성 → 깃발 막기)
            foreach (EnemyAIStep step in Enum.GetValues(typeof(EnemyAIStep)))
                ActionSystem.Instance.AddReaction(new EnemyAIStepGA(step));
        }
        else if (turnGA.Type == TurnType.Player)
        {
            yield return new WaitForSeconds(0.5f);

            currentTurnNumber++;
            Tween direct = turnPopUpUI.GetTurnPopUpTween(TurnType.Player, currentTurnNumber);  //턴 팝업 연출
            direct?.Restart();
            yield return direct?.WaitForCompletion();

            if (IsTroopsExhausted())   //병력 소진 패배: 이후 플레이어 턴 진행 없이 종료
            {
                ActionSystem.Instance.AddReaction(new GameOverGA(true));
                yield break;
            }

            yield return HeroSystem.Instance.PlayHeroTurnPerformer();
        }
    }

    //병력 소진: 판 위 영웅 0명(용병대장 제외) + 손패·뽑을 더미 0장 + 단도로 적 깃발을 부술 수 없음. 튜토리얼 전투는 판정 안 함
    private bool IsTroopsExhausted()
    {
        if (GameSystem.Instance.TutorialBattle != null) return false;
        if (GameSystem.Instance.IsGameClear || GameSystem.Instance.IsGameOver) return false;

        bool hasHero = HeroSystem.Instance.HeroViews.Any(hero => hero != null);   //죽은 영웅은 파괴된 채 리스트에 남음
        if (hasHero) return false;

        if (CardSystem.Instance.HandCount > 0 || CardSystem.Instance.DrawPileCount > 0) return false;

        return !PlayerSkillSystem.Instance.CanBreakFlag(CoreSystem.Instance.EnemyCoreHealth);
    }

    private IEnumerator AutoBattleTurnGAPerformer(AutoBattleTurnGA autoBattleTurnGA)
    {
        Tween direct = turnPopUpUI.GetTurnPopUpTween(TurnType.AutoBattle, currentTurnNumber);   //턴 팝업 연출
        direct?.Restart();
        yield return direct?.WaitForCompletion();

        AutoBattleSystem.Instance.CacheCombatants();   //속도순 큐 캐싱 후 자동 전투 시작
        ActionSystem.Instance.AddReaction(new AutoBattleGA());
    }

    private void AutoBattleTurnGAPreReaction(AutoBattleTurnGA autoBattleTurnGA)
    {
        currentTurn = TurnType.AutoBattle;
    }

    //자동 전투 턴 종료 후, 몬스터 턴 시작
    private void AutoBattleTurnGAPostReaction(AutoBattleTurnGA autoBattleTurnGA)
    {
        if (GameSystem.Instance.IsGameClear) return;   //승리 시 턴 진행 중단 (보상 선택 단계)

        TurnGA enemyTurnGA = new(TurnType.Enemy);
        ActionSystem.Instance.AddReaction(enemyTurnGA);
    }

    private void TurnGAPostReaction(TurnGA turnGA)
    {
        //몬스터 턴 종료 후, 플레이어 턴 시작
        if (turnGA.Type == TurnType.Enemy)
        {
            TurnGA playerTurnGA = new(TurnType.Player);
            ActionSystem.Instance.AddReaction(playerTurnGA);
        }
    }

    private void TurnGAPreReaction(TurnGA turnGA)
    {
        currentTurn = turnGA.Type;  //턴 타입 변경
    }
}
