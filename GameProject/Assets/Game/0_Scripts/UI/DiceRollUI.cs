using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;

//같은 속도 유닛의 주사위 연출: 유닛 머리 위에서 숫자가 굴러가다 모두 동시에 확정 (승패 강조 없음, 모든 주사위가 같은 모양)
public class DiceRollUI : Singleton<DiceRollUI>
{
    private const int FaceMax = 6;

    [SerializeField] private RectTransform badgeTemplate;   //비활성 템플릿 (Image, 자식에 Ring(점선 링) · Number(TMP_Text))

    [Header("Direct Element")]
    [SerializeField] private float popDuration = 0.15f;
    [SerializeField] private float rollEndTime = 1.0f;       //주사위가 튀어나온 시점부터 확정까지 (연출 시작 기준)
    [SerializeField] private float slowDownStart = 0.75f;    //이 시점부터 숫자 바뀌는 간격이 점점 느려짐
    [SerializeField] private float rollInterval = 0.06f;
    [SerializeField] private float slowestInterval = 0.15f;
    [SerializeField] private float shakeAngle = 8f;
    [SerializeField] private float shakeDuration = 0.12f;
    [SerializeField] private float ringSpinDuration = 2f;
    [SerializeField] private float settleScale = 1.2f;
    [SerializeField] private float settleDuration = 0.18f;
    [SerializeField] private float holdDuration = 0.5f;
    [SerializeField] private float vanishDuration = 0.15f;
    [SerializeField] private float heightOffset = 50f;
    [SerializeField] private Color rollingTextColor = new(0.353f, 0.251f, 0.188f);   //#5A4030
    [SerializeField] private Color settledTextColor = new(0.227f, 0.153f, 0.137f);   //#3A2723
    [SerializeField] private int tickSoundId;     //굴러가는 동안 달그락 소리 (0이면 무음)
    [SerializeField] private int settleSoundId;   //확정 '톡' 소리 (0이면 무음)

    private class Badge
    {
        public RectTransform rect;
        public RectTransform ring;
        public TMP_Text text;
        public int value;
    }

    public IEnumerator Play(IReadOnlyList<(CombatantView unit, int value)> results)
    {
        //화면 아래쪽 유닛부터 만들어, 위쪽 유닛의 주사위가 더 위에 그려지게 함
        List<Badge> badges = results
            .Select(r => (r.value, pos: GetScreenPosition(r.unit)))
            .OrderBy(r => r.pos.y)
            .Select(r => CreateBadge(r.value, r.pos))
            .ToList();

        yield return new WaitForSeconds(popDuration);

        //숫자가 굴러가는 구간 (후반에는 간격이 점점 느려짐)
        float time = popDuration;
        while (time < rollEndTime)
        {
            foreach (Badge badge in badges)
                badge.text.SetText(Random.Range(1, FaceMax + 1).ToString());
            PlaySound(tickSoundId);

            float interval = time < slowDownStart
                ? rollInterval
                : Mathf.Lerp(rollInterval, slowestInterval, (time - slowDownStart) / (rollEndTime - slowDownStart));
            interval = Mathf.Min(interval, rollEndTime - time);
            yield return new WaitForSeconds(interval);
            time += interval;
        }

        //모든 주사위가 동시에 확정
        PlaySound(settleSoundId);
        foreach (Badge badge in badges)
        {
            badge.rect.DOKill();
            badge.ring.DOKill();
            badge.ring.gameObject.SetActive(false);
            badge.rect.localRotation = Quaternion.identity;
            badge.text.SetText(badge.value.ToString());
            badge.text.color = settledTextColor;
            badge.text.fontStyle = FontStyles.Bold;
            badge.rect.DOScale(settleScale, settleDuration * 0.5f)
                .SetLoops(2, LoopType.Yoyo);
        }
        yield return new WaitForSeconds(settleDuration + holdDuration);

        foreach (Badge badge in badges)
            badge.rect.DOScale(0f, vanishDuration);
        yield return new WaitForSeconds(vanishDuration);

        foreach (Badge badge in badges)
            Destroy(badge.rect.gameObject);
    }

    private Badge CreateBadge(int value, Vector3 screenPosition)
    {
        RectTransform rect = Instantiate(badgeTemplate, badgeTemplate.parent);
        rect.gameObject.SetActive(true);
        rect.position = screenPosition;
        rect.localScale = Vector3.zero;
        rect.DOScale(1f, popDuration);

        Badge badge = new()
        {
            rect = rect,
            ring = rect.Find("Ring") as RectTransform,
            text = rect.GetComponentInChildren<TMP_Text>(),
            value = value,
        };
        badge.text.color = rollingTextColor;
        badge.text.fontStyle = FontStyles.Normal;
        badge.ring.gameObject.SetActive(true);

        //굴러가는 중: 좌우로 흔들리고 바깥 점선 링이 돎
        rect.localRotation = Quaternion.Euler(0f, 0f, -shakeAngle);
        rect.DOLocalRotate(new Vector3(0f, 0f, shakeAngle), shakeDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        badge.ring.DOLocalRotate(new Vector3(0f, 0f, -360f), ringSpinDuration, RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1);
        return badge;
    }

    private void PlaySound(int soundId)
    {
        if (soundId > 0)
            SoundSystem.Instance.PlaySound(soundId);
    }

    //유닛 모델 위쪽 중앙의 화면 좌표
    private Vector3 GetScreenPosition(CombatantView unit)
    {
        Bounds bounds = unit.Model.bounds;
        Vector3 top = new(bounds.center.x, bounds.max.y, bounds.center.z);
        return Camera.main.WorldToScreenPoint(top) + Vector3.up * heightOffset;
    }
}
