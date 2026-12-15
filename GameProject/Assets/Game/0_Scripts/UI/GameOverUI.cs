using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    private const int DefeatSoundId = 4008;   //패배음

    [Header("등장")]
    [SerializeField] private GameObject panel;             //패배 결과 루트 (배경 막 + 창)
    [SerializeField] private CanvasGroup panelGroup;       //등장 페이드용
    [SerializeField] private RectTransform window;         //크림 판넬 (등장 시 아래에서 올라옴)
    [SerializeField] private TMP_Text stageText;           //"스테이지 N"

    [Header("원인·진행도")]
    [SerializeField] private TMP_Text reasonText;          //"N라운드에 아군 깃발이 쓰러졌습니다" / 병력 소진 사유
    [SerializeField] private TMP_Text enemyHealthText;     //"6 / 16 남음"
    [SerializeField] private RectTransform enemyHealthFill;   //적 깃발 체력 막대 (부모를 꽉 채우는 앵커, 오른쪽 앵커를 줄여 표시)
    [SerializeField] private string remainColorHex = "C0392B";   //남은 체력 숫자 색

    [Header("버튼")]
    [SerializeField] private Button restartButton;         //다시 도전 (주) → 같은 덱으로 바로 재전투
    [SerializeField] private Button changeDeckButton;      //덱 바꾸기 (보조) → 스테이지 선택
    [SerializeField] private Button endGameButton;         //스테이지 선택 (보조)

    [Header("Direct Element")]
    [SerializeField] private float showDelay = 0.5f;       //마지막 타격을 보여 주는 멈춤
    [SerializeField] private float appearDuration = 0.3f;
    [SerializeField] private float appearOffset = 18f;
    [SerializeField] private float barDelay = 0.3f;        //판넬이 뜬 뒤 막대가 줄기 시작할 때까지
    [SerializeField] private float barDuration = 0.4f;

    private bool isTroopsExhausted;

    private void OnEnable()
    {
        panel.SetActive(false);
        restartButton.onClick.AddListener(RestartGame);
        changeDeckButton.onClick.AddListener(ChangeDeck);
        endGameButton.onClick.AddListener(EndGame);
        StartCoroutine(ShowResultRoutine());
    }

    private void OnDisable()
    {
        restartButton.onClick.RemoveListener(RestartGame);
        changeDeckButton.onClick.RemoveListener(ChangeDeck);
        endGameButton.onClick.RemoveListener(EndGame);
        DOTween.Kill(this);
    }

    //Publics
    public void SetReason(bool isTroopsExhausted)   //UISystem이 켜기 직전에 호출
    {
        this.isTroopsExhausted = isTroopsExhausted;
    }

    //Privates
    private IEnumerator ShowResultRoutine()
    {
        PrepareInitialState();
        yield return new WaitForSeconds(showDelay);   //깃발이 쓰러지는 마지막 타격을 먼저 보여 줌
        panel.SetActive(true);
        PlayAppear();
        SoundSystem.Instance.PlaySound(DefeatSoundId);
        yield return new WaitForSeconds(appearDuration + barDelay);
        enemyHealthFill.DOAnchorMax(new Vector2(GetEnemyHealthRatio(), 1f), barDuration).SetEase(Ease.OutCubic).SetTarget(this);
    }

    private void PrepareInitialState()
    {
        GameSystem game = GameSystem.Instance;
        stageText.SetText($"스테이지 {game.CurrentStageLevel}");

        bool isTutorial = game.TutorialBattle != null;   //튜토리얼은 새 게임에서 바로 진입하므로 덱 바꾸기·스테이지 선택 없이 다시 도전만
        changeDeckButton.gameObject.SetActive(!isTutorial);
        endGameButton.gameObject.SetActive(!isTutorial);

        reasonText.SetText(isTroopsExhausted
            ? "더 이상 싸울 영웅이 없습니다"
            : $"{TurnSystem.Instance.CurrentTurn_Number}라운드에 아군 깃발이 쓰러졌습니다");

        CoreSystem core = CoreSystem.Instance;
        enemyHealthText.SetText($"<color=#{remainColorHex}>{core.EnemyCoreHealth}</color> / {core.EnemyCoreMaxHealth} 남음");

        enemyHealthFill.anchorMax = new Vector2(1f, 1f);   //꽉 찬 상태에서 시작해 남은 양까지 줄어듦
        panelGroup.alpha = 0f;
    }

    private void PlayAppear()
    {
        Vector2 target = window.anchoredPosition;
        window.anchoredPosition = target + Vector2.down * appearOffset;
        window.localScale = Vector3.one * 0.97f;
        panelGroup.DOFade(1f, appearDuration).SetTarget(this);
        window.DOAnchorPos(target, appearDuration).SetEase(Ease.OutCubic).SetTarget(this);
        window.DOScale(1f, appearDuration).SetEase(Ease.OutCubic).SetTarget(this);
    }

    private float GetEnemyHealthRatio()
    {
        CoreSystem core = CoreSystem.Instance;
        return core.EnemyCoreMaxHealth > 0 ? Mathf.Clamp01((float)core.EnemyCoreHealth / core.EnemyCoreMaxHealth) : 0f;
    }

    private void RestartGame()  //같은 스테이지·같은 선택으로 재도전
    {
        GameSystem.Instance.RetryStage();
    }

    private void ChangeDeck()  //스테이지 선택으로 돌아간 뒤 현재 스테이지의 준비 화면까지 바로 열기
    {
        GameSystem.Instance.ReturnToStagePrep();
    }

    private void EndGame()  //스테이지 선택 화면으로 돌아가기
    {
        GameSystem.Instance.ReturnToStageSelect();
    }
}
