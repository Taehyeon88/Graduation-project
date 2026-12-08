[System.Serializable]
public abstract class StarCondition   //★3 스테이지 특수 조건 (StageData가 [SerializeReference]로 조립, 승리한 판에서만 판정)
{
    public abstract string Description { get; }        //정보 팝업에 표시할 조건 문구
    public abstract bool IsMet(StageResult result);
    public virtual string GetProgressText(StageResult result) => string.Empty;   //못 채웠을 때 승리 UI에 붙일 실제 수치 (예: "7라운드", 비우면 표시 없음)
}
