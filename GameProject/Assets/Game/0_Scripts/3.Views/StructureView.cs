using UnityEngine;

//스테이지 선택 맵의 깃발 (열림/잠김 스프라이트 교체). 위치는 길 칸 중심 기준으로 StageSelectSystem이 정함
public class StructureView : MonoBehaviour
{
    private const int HoverSoundId = 3001;   //전투씬 호버 대상 진입음(GridSelector)과 동일

    [SerializeField] private SpriteRenderer model;
    [SerializeField] private Sprite openSprite;     //선택 가능
    [SerializeField] private Sprite lockedSprite;   //잠김 또는 재도전 불가

    public StructureData Data { get; private set; }
    public int StageNumber { get; private set; }   //스테이지 번호 (캐싱 키)
    public bool IsSelectable { get; private set; }   //열림 깃발인지 (해금 + 재도전 가능)
    public Vector3 WorldCenter => model.bounds.center;   //스프라이트 월드 중심 (카메라 포커스·툴팁 대상)
    public Bounds ModelBounds => model.bounds;           //스프라이트 월드 영역 (튜토리얼 스포트라이트 구멍용)

    private bool isHovered;

    public void SetUp(StructureData data, int stageNumber, Vector3 position)
    {
        Data = data;
        StageNumber = stageNumber;
        transform.position = position;
        model.sortingOrder = -(int)(position.y * 100f);   //아래쪽(화면 앞쪽) 오브젝트가 위에 그려지도록 y 기준 정렬
        SetState(false);
    }

    //잠김·재도전 불가(클리어한 튜토리얼)는 잠김 깃발, 그 외 해금된 스테이지는 열림 깃발
    public void SetState(bool unlocked, bool replayLocked = false)
    {
        IsSelectable = unlocked && !replayLocked;
        model.sprite = IsSelectable ? openSprite : lockedSprite;
    }

    public bool IsMouseOver(Vector3 mouseWorld)
    {
        Bounds bounds = model.bounds;
        mouseWorld.z = bounds.center.z;
        return bounds.Contains(mouseWorld);
    }

    //호버 시작음만 담당. 툴팁 표시는 호출 측(StageSelectSystem)이 담당
    public void OnHoverEnter()
    {
        if (isHovered) return;
        isHovered = true;
        SoundSystem.Instance.PlaySound(HoverSoundId);
    }

    public void OnHoverExit()
    {
        isHovered = false;
    }
}
