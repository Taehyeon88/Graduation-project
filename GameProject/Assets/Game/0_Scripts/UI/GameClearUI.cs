using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameClearUI : MonoBehaviour
{
    private const int VictorySoundId = 4007;   //승리음
    private const int StarSoundId = 4009;     //별 하나 채워질 때

    [Header("등장")]
    [SerializeField] private GameObject panel;             //승리 결과 루트 (배경 막 + 창)
    [SerializeField] private CanvasGroup panelGroup;       //등장 페이드용
    [SerializeField] private RectTransform window;         //크림 판넬 (등장 시 아래에서 올라옴)
    [SerializeField] private Button skipButton;            //화면 전체를 덮는 배경 막 — 연출 중 누르면 최종 결과로
    [SerializeField] private TMP_Text stageText;           //"스테이지 N"

    [Header("버튼")]
    [SerializeField] private Button confirmButton;         //계속 (주) → 스테이지 선택, 마지막 콘텐츠면 데모 종료 팝업
    [SerializeField] private Button retryButton;           //다시 도전 (보조) → 같은 덱으로 바로 재전투

    [Header("별 결과")]
    [SerializeField] private Image[] bigStars;                  //큰 별 3칸 (가운데가 가장 큼)
    [SerializeField] private Image[] conditionStarIcons;        //조건 줄마다 앞의 작은 별
    [SerializeField] private TMP_Text[] starConditionTexts;     //★1~★3 조건 문구
    [SerializeField] private TMP_Text[] starReasonTexts;        //못 채운 조건의 실제 수치 (오른쪽, 비워도 동작)
    [SerializeField] private Sprite bigStarFilled;
    [SerializeField] private Sprite bigStarEmpty;
    [SerializeField] private Sprite smallStarFilled;
    [SerializeField] private Sprite smallStarEmpty;
    [SerializeField] private GameObject starBurst;              //별 3개를 모두 채웠을 때 켜지는 빛 퍼짐 (비워도 동작)
    [SerializeField] private Color pendingColor = new(0.35f, 0.25f, 0.19f, 1f); //체크 전 조건 (진한 갈색)
    [SerializeField] private Color metColor = new(0.85f, 0.4f, 0.02f, 1f);      //충족한 조건 (판넬 바탕과 구분되는 주황)
    [SerializeField] private Color unmetColor = new(0.6f, 0.6f, 0.6f, 1f);      //충족하지 못한 조건

    [Header("획득 보상")]
    [SerializeField] private GameObject rewardRoot;        //보상 칸 전체
    [SerializeField] private GameObject starChip;          //"★ +N" (받은 별이 0이면 숨김)
    [SerializeField] private TMP_Text gainedStarText;
    [SerializeField] private GameObject insigniaChip;      //"휘장 +N" (첫 클리어일 때만)
    [SerializeField] private TMP_Text insigniaText;
    [SerializeField] private GameObject noRewardText;      //"새로 얻은 보상 없음"

    [Header("Direct Element")]
    [SerializeField] private float showDelay = 0.5f;       //마지막 타격을 보여 주는 멈춤
    [SerializeField] private float appearDuration = 0.3f;
    [SerializeField] private float appearOffset = 18f;
    [SerializeField] private float firstLineDelay = 0.2f;  //등장 후 첫 조건 체크까지 (등장 0.3 + 0.2 = 팝업 후 0.5초 지점)
    [SerializeField] private float lineInterval = 0.35f;
    [SerializeField] private float rewardDelay = 0.3f;
    [SerializeField] private float buttonDelay = 0.2f;
    [SerializeField] private float countDuration = 0.3f;
    [SerializeField] private float bigStarScale = 1.25f;

    private bool skipped;
    private bool finished;
    private int bigStarCount;

    private void OnEnable()
    {
        panel.SetActive(false);
        skipped = false;
        finished = false;
        confirmButton.onClick.AddListener(Confirm);
        retryButton.onClick.AddListener(Retry);
        skipButton.onClick.AddListener(Skip);
        StartCoroutine(ShowResultRoutine());
    }

    private void OnDisable()
    {
        confirmButton.onClick.RemoveListener(Confirm);
        retryButton.onClick.RemoveListener(Retry);
        skipButton.onClick.RemoveListener(Skip);
        DOTween.Kill(this);
    }

    //Privates
    private IEnumerator ShowResultRoutine()
    {
        GameSystem game = GameSystem.Instance;
        StageResult result = StarSystem.Instance != null ? StarSystem.Instance.LastResult : null;
        int count = Mathf.Min(starConditionTexts.Length, game.LastAchievedStars.Count);
        bigStarCount = Mathf.Min(bigStars.Length, count);

        PrepareInitialState(game, result, count);

        yield return new WaitForSeconds(showDelay);   //깃발이 쓰러지는 마지막 타격을 먼저 보여 줌
        panel.SetActive(true);
        PlayAppear();
        SoundSystem.Instance.PlaySound(VictorySoundId);
        yield return Wait(appearDuration + firstLineDelay);

        int filled = 0;
        for (int i = 0; i < count && !skipped; i++)
        {
            if (!game.LastAchievedStars[i]) continue;

            FillStar(i, filled);
            filled++;
            yield return Wait(lineInterval);
        }

        if (!skipped && filled == count && starBurst != null) starBurst.SetActive(true);

        for (int i = 0; i < count && !skipped; i++)   //못 채운 조건은 한 번 흔들림 (건너뜀)
        {
            if (game.LastAchievedStars[i]) continue;
            starConditionTexts[i].transform.DOKill(true);
            starConditionTexts[i].transform.DOShakePosition(0.25f, new Vector3(4f, 0f, 0f), 20, 0f).SetTarget(this);
        }
        yield return Wait(rewardDelay);

        ShowFinalState(game, count, animateReward: !skipped);
        if (!skipped) yield return new WaitForSeconds(buttonDelay);
        confirmButton.interactable = true;
        retryButton.interactable = true;
        finished = true;
    }

    private IEnumerator Wait(float seconds)   //건너뛰기를 누르면 바로 끝나는 대기
    {
        for (float t = 0f; t < seconds && !skipped; t += Time.unscaledDeltaTime)
            yield return null;
    }

    private void PrepareInitialState(GameSystem game, StageResult result, int count)
    {
        confirmButton.interactable = false;
        retryButton.interactable = false;
        retryButton.gameObject.SetActive(true);
        stageText.SetText($"스테이지 {game.CurrentStageLevel}");

        for (int i = 0; i < bigStars.Length; i++)
            bigStars[i].sprite = bigStarEmpty;

        for (int i = 0; i < count; i++)
        {
            starConditionTexts[i].SetText(StarSystem.GetStarDescription(game.CurrentStageData, i));
            starConditionTexts[i].color = pendingColor;   //체크 전에는 진한 갈색, 채우면 주황, 못 채운 건 연출 끝에 회색
            if (i < conditionStarIcons.Length) conditionStarIcons[i].sprite = smallStarEmpty;
            if (i < starReasonTexts.Length && starReasonTexts[i] != null) starReasonTexts[i].SetText(string.Empty);
        }

        rewardRoot.SetActive(false);
        if (starBurst != null) starBurst.SetActive(false);
        panelGroup.alpha = 0f;
    }

    private void PlayAppear()
    {
        panelGroup.DOKill();
        window.DOKill();
        Vector2 target = window.anchoredPosition;
        window.anchoredPosition = target + Vector2.down * appearOffset;
        window.localScale = Vector3.one * 0.97f;
        panelGroup.DOFade(1f, appearDuration).SetTarget(this);
        window.DOAnchorPos(target, appearDuration).SetEase(Ease.OutCubic).SetTarget(this);
        window.DOScale(1f, appearDuration).SetEase(Ease.OutCubic).SetTarget(this);
    }

    private void FillStar(int conditionIndex, int bigIndex)   //조건 줄의 작은 별과 위 큰 별이 동시에 채워지며 튐
    {
        starConditionTexts[conditionIndex].color = metColor;
        SoundSystem.Instance.PlaySound(StarSoundId);
        if (conditionIndex < conditionStarIcons.Length) Pop(conditionStarIcons[conditionIndex], smallStarFilled);
        if (bigIndex < bigStars.Length) Pop(bigStars[bigIndex], bigStarFilled);
    }

    private void Pop(Image star, Sprite filled)
    {
        star.sprite = filled;
        star.transform.DOKill(true);
        star.transform.localScale = Vector3.one;
        DOTween.Sequence().SetTarget(this)
            .Append(star.transform.DOScale(bigStarScale, 0.1f))
            .Append(star.transform.DOScale(1f, 0.1f));
    }

    private void ShowFinalState(GameSystem game, int count, bool animateReward)   //연출 끝(또는 건너뛰기) 상태
    {
        int filled = 0;
        for (int i = 0; i < count; i++)
        {
            bool met = game.LastAchievedStars[i];
            starConditionTexts[i].transform.DOKill(true);
            starConditionTexts[i].color = met ? metColor : unmetColor;
            if (i < conditionStarIcons.Length) conditionStarIcons[i].sprite = met ? smallStarFilled : smallStarEmpty;
            if (met && filled < bigStars.Length) bigStars[filled++].sprite = bigStarFilled;
            if (!met && i < starReasonTexts.Length && starReasonTexts[i] != null)
                starReasonTexts[i].SetText(GetReason(game, i));
        }
        for (int i = 0; i < bigStars.Length; i++)
        {
            bigStars[i].transform.DOKill(true);
            bigStars[i].transform.localScale = Vector3.one;
            bigStars[i].sprite = i < filled ? bigStarFilled : bigStarEmpty;
        }
        if (starBurst != null) starBurst.SetActive(filled == count);

        ShowReward(game, animateReward);
    }

    private string GetReason(GameSystem game, int index)   //못 채운 조건의 실제 수치
    {
        StarSystem stars = StarSystem.Instance;
        StageResult result = stars != null ? stars.LastResult : null;
        if (result == null) return string.Empty;

        if (index == 1) return $"{result.CaptainHealth} / {StarSystem.GetRequiredCaptainHealth(result.MaxCaptainHealth)}";
        if (index == 2 && game.CurrentStageData.SpecialStarCondition != null)
            return game.CurrentStageData.SpecialStarCondition.GetProgressText(result);
        return string.Empty;
    }

    private void ShowReward(GameSystem game, bool animate)
    {
        int stars = game.LastGainedStars;
        int insignias = game.LastGainedInsignias;
        rewardRoot.SetActive(true);
        starChip.SetActive(stars > 0);
        insigniaChip.SetActive(insignias > 0);
        noRewardText.SetActive(stars <= 0 && insignias <= 0);

        if (!animate)
        {
            gainedStarText.SetText($"+{stars}");
            insigniaText.SetText($"휘장 +{insignias}");
            return;
        }

        CountUp(gainedStarText, stars, "+{0}");
        CountUp(insigniaText, insignias, "휘장 +{0}");
    }

    private void CountUp(TMP_Text text, int value, string format)
    {
        int shown = 0;
        text.SetText(string.Format(format, 0));
        DOTween.To(() => shown, v => { shown = v; text.SetText(string.Format(format, v)); }, value, countDuration).SetTarget(this);
    }

    private void Skip()
    {
        if (!finished) skipped = true;
    }

    private void Confirm()   //스테이지 선택 씬으로 이동, 마지막 콘텐츠면 데모 종료 팝업 (해금·별·휘장은 승리 시 이미 기록됨)
    {
        if (GameSystem.Instance.CurrentStageData.EndsDemo)
        {
            panel.SetActive(false);
            UISystem.Instance.EndDemoUI();
            return;
        }

        GameSystem.Instance.ReturnToStageSelect();
    }

    private void Retry()   //같은 스테이지·같은 덱으로 바로 다시 전투
    {
        GameSystem.Instance.RetryStage();
    }
}
