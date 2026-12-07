//툴팁에 표시할 내용 (순수 데이터). 비어 있는 항목은 표시하지 않음
public class TooltipContent
{
    public string Title;
    public string Tag;           //제목 아래 작은 글자 (예: 구조물 이름)
    public string Description;
    public string Status;        //맨 아래 상태 줄
    public bool StatusIsGood;    //true = 파랑, false = 빨강
    public bool[] Stars;         //별 줄 (true = 채움). null이면 표시하지 않음
    public bool IsLabel;         //한 줄 라벨형 (어두운 배경, 0.4초 지연 후 표시)
}
