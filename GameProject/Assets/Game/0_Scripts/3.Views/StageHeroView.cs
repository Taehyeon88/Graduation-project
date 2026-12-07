using DG.Tweening;
using UnityEngine;

//스테이지 선택 씬 전용 수레(용병단 위치) 연출. 길 칸을 한 칸씩 지나 이동하고 칸마다 효과음. 전투 로직 의존 없음
public class StageHeroView : MonoBehaviour
{
    private const int MoveSoundId = 2;   //전투 이동(MoveSystem)과 같은 칸 이동 효과음
    private const int SortingBoost = 10;   //같은 칸의 깃발보다 앞에 그려지도록 더하는 정렬 값

    [SerializeField] private SpriteRenderer model;
    [SerializeField] private float stepDuration = 0.3f;   //한 칸 이동 시간 (전투 이동과 동일)

    public Bounds ModelBounds => model.bounds;   //호버 판정·툴팁 대상 영역

    private void LateUpdate()
    {
        model.sortingOrder = -(int)(transform.position.y * 100f) + SortingBoost;   //y 기준 정렬 (이동 중 계속 갱신)
    }

    public void SetPosition(Vector3 position)
    {
        transform.position = position;
    }

    public bool IsMouseOver(Vector3 mouseWorld)
    {
        Bounds bounds = model.bounds;
        mouseWorld.z = bounds.center.z;
        return bounds.Contains(mouseWorld);
    }

    //경유 지점(길 칸 중심)을 순서대로 한 칸씩 이동하고, 칸마다 이동 효과음을 재생
    public Sequence PlayMove(Vector3[] waypoints)
    {
        Sequence sequence = DOTween.Sequence();
        foreach (Vector3 waypoint in waypoints)
        {
            sequence.Append(transform.DOMove(waypoint, stepDuration).SetEase(Ease.Linear));
            sequence.AppendCallback(() => SoundSystem.Instance.PlaySound(MoveSoundId));
        }
        return sequence;
    }
}
