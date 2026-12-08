using DG.Tweening;
using UnityEngine;

//스테이지 선택 씬 전용 수레(용병단 위치) 연출. 길을 따라 등속으로 쭉 이동하며 둠칫둠칫(Y 스케일 반복), 둠칫 박자마다 효과음. 전투 로직 의존 없음
public class StageHeroView : MonoBehaviour
{
    private const int MoveSoundId = 2;   //전투 이동(MoveSystem)과 같은 이동 효과음 (둠칫 박자마다 재생)
    private const int SortingBoost = 10;   //같은 칸의 깃발보다 앞에 그려지도록 더하는 정렬 값

    [SerializeField] private SpriteRenderer model;
    [SerializeField] private float moveSpeed = 6.2f;      //이동 속도(유닛/초). 길 한 칸 간격(약 1.865)을 0.3초에 지나는 속도
    [SerializeField] private float bobDuration = 0.3f;    //둠칫 1회(1 → 눌림 → 1) 시간
    [SerializeField] private float squashScaleY = 0.75f;  //눌렸을 때 Model Y 스케일 (1이 표준)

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

    //경유 지점(길 칸 중심)을 잇는 하나의 경로를 등속으로 이동하며, 이동 시간 동안 둠칫둠칫 반복
    public Sequence PlayMove(Vector3[] waypoints)
    {
        Sequence sequence = DOTween.Sequence();
        sequence.OnKill(() => model.transform.localScale = Vector3.one);   //호출자의 OnComplete와 충돌하지 않도록 OnKill로 스케일 복구
        if (waypoints.Length == 0) return sequence;

        Vector3[] path = new Vector3[waypoints.Length + 1];
        path[0] = transform.position;
        waypoints.CopyTo(path, 1);

        float length = 0f;
        for (int i = 1; i < path.Length; i++) length += Vector3.Distance(path[i - 1], path[i]);
        float duration = length / moveSpeed;

        sequence.Append(transform.DOPath(path, duration, PathType.Linear).SetEase(Ease.Linear));
        sequence.Join(CreateBob(Mathf.Max(1, Mathf.FloorToInt(duration / bobDuration))));
        return sequence;
    }

    //둠칫 1회(Y 1 → squashScaleY → 1)를 loops번 반복. 눌리는 순간마다 이동 효과음 (무한 루프가 아니라 이동 종료 시점이 그대로 유지됨)
    private Sequence CreateBob(int loops)
    {
        Transform modelTransform = model.transform;
        Sequence bob = DOTween.Sequence();
        bob.Append(modelTransform.DOScaleY(squashScaleY, bobDuration * 0.5f).SetEase(Ease.OutQuad));
        bob.AppendCallback(() => SoundSystem.Instance.PlaySound(MoveSoundId));
        bob.Append(modelTransform.DOScaleY(1f, bobDuration * 0.5f).SetEase(Ease.InQuad));
        bob.SetLoops(loops);
        return bob;
    }
}
