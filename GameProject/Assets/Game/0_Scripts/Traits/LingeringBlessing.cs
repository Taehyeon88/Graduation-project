using UnityEngine;

//축복한 유닛이 죽은 뒤에 배치되는 아군에게도 축복을 적용 (축복+)
//전투 씬의 TokenSystem 오브젝트에 실행 중 붙으며, 씬이 내려가면 함께 해제된다
public class LingeringBlessing : MonoBehaviour
{
    private Blessing blessing;

    private void OnEnable()
    {
        ActionSystem.SubscribeReaction<PlayCardGA>(PlayCardPostReaction, ReactionTiming.POST);
    }
    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<PlayCardGA>(PlayCardPostReaction, ReactionTiming.POST);
    }

    //Publics
    public void SetUp(Blessing blessing)
    {
        this.blessing = blessing;
    }

    //Reactions
    private void PlayCardPostReaction(PlayCardGA playCardGA)
    {
        if (TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos) is HeroView placed)
            blessing.Grant(new() { placed }, placed);
    }
}
