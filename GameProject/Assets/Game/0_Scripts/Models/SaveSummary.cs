using System;

//이어하기 팝업에 보여 줄 저장 요약 (SaveSystem.TryGetSummary가 세이브 파일에서 뽑아 줌)
public readonly struct SaveSummary
{
    public readonly int StageLevel;           //대장이 서 있는 스테이지 번호
    public readonly string StructureName;     //그 스테이지의 구조물 에셋 이름 (없으면 빈 문자열)
    public readonly int Insignias;
    public readonly int Stars;                //획득한 별 총량
    public readonly int HeroCount;
    public readonly DateTime? SavedAt;        //이 필드 도입 전 세이브는 null

    public SaveSummary(int stageLevel, string structureName, int insignias, int stars, int heroCount, DateTime? savedAt)
    {
        StageLevel = stageLevel;
        StructureName = structureName;
        Insignias = insignias;
        Stars = stars;
        HeroCount = heroCount;
        SavedAt = savedAt;
    }
}
