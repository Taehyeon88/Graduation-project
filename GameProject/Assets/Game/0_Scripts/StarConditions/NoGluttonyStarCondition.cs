//★3 템플릿: 식인 꽃의 폭식이 한 번도 발동하지 않고 승리
public class NoGluttonyStarCondition : StarCondition
{
    public override string Description => "식인 꽃의 폭식이 한 번도 발동하지 않고 승리";

    public override bool IsMet(StageResult result) => result.GluttonyCount == 0;

    public override string GetProgressText(StageResult result) => $"폭식 {result.GluttonyCount}회";
}
