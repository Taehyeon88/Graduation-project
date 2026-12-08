using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//턴 전환 안내 띠: 띠 하나를 재사용하며 단계마다 선 색·문구만 바꿈 (내 턴만 클릭으로 즉시 닫힘)
public class TurnPopUpUI : MonoBehaviour
{
    private const float SlideDistance = 40f;

    [Header("Element")]
    [SerializeField] private RectTransform band;          //세로로 펼쳐지는 띠 (배경 Image 포함)
    [SerializeField] private RectTransform content;       //라운드 라벨 + 단계 이름 묶음 (슬라이드 대상)
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private RectTransform lineTop;       //위 선 (가운데에서 양끝으로 확장)
    [SerializeField] private RectTransform lineBottom;
    [SerializeField] private Image lineTopImage;
    [SerializeField] private Image lineBottomImage;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text phaseText;

    [Header("Direct Element")]
    [SerializeField] private float openDuration = 0.15f;
    [SerializeField] private float slideInDelay = 0.1f;
    [SerializeField] private float slideInDuration = 0.2f;
    [SerializeField] private float holdDuration = 0.6f;
    [SerializeField] private float closeDuration = 0.15f;
    [SerializeField] private Color playerColor = new(0.357f, 0.608f, 0.910f);   //#5B9BE8
    [SerializeField] private Color autoBattleColor = new(0.961f, 0.651f, 0.137f);   //#F5A623
    [SerializeField] private Color enemyColor = new(0.910f, 0.341f, 0.290f);   //#E8574A

    private Sequence sequence;
    private bool skippable;

    private void Start()
    {
        BuildSequence();
        band.gameObject.SetActive(false);
    }

    private void Update()
    {
        //내 턴 띠는 화면을 누르면 바로 닫힘 (자동 전투·적 턴은 건너뛸 수 없음)
        if (!skippable || sequence == null || !sequence.IsPlaying()) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        skippable = false;
        sequence.Complete(true);
    }

    public Sequence GetTurnPopUpTween(TurnType turnType, int currentTurnNumber)
    {
        if (turnType != TurnType.Player && turnType != TurnType.Enemy && turnType != TurnType.AutoBattle)
            return null;

        Color color = turnType switch
        {
            TurnType.Player => playerColor,
            TurnType.AutoBattle => autoBattleColor,
            _ => enemyColor,
        };
        string phaseName = turnType switch
        {
            TurnType.Player => "내 턴",
            TurnType.AutoBattle => "자동 전투",
            _ => "적 턴",
        };

        roundText.SetText($"ROUND {currentTurnNumber}");
        roundText.color = color;
        phaseText.SetText(phaseName);
        lineTopImage.color = color;
        lineBottomImage.color = color;

        if (turnType == TurnType.AutoBattle)
            SoundSystem.Instance.PlaySound(4001);

        skippable = turnType == TurnType.Player;
        return sequence;
    }

    private void BuildSequence()
    {
        sequence = DOTween.Sequence();
        sequence
            .AppendCallback(ResetPose)
            .Append(band.DOScaleY(1f, openDuration))
            .Join(lineTop.DOScaleX(1f, openDuration))
            .Join(lineBottom.DOScaleX(1f, openDuration))
            .Insert(slideInDelay, content.DOAnchorPosX(0f, slideInDuration).SetEase(Ease.OutCubic))
            .Insert(slideInDelay, contentGroup.DOFade(1f, slideInDuration))
            .AppendInterval(holdDuration)   //Insert로 끝 시각이 글자 슬라이드 종료(0.3초)까지 밀려 있으므로 정지 시간만 더함
            .Append(content.DOAnchorPosX(-SlideDistance, closeDuration))
            .Join(contentGroup.DOFade(0f, closeDuration))
            .Join(band.DOScaleY(0f, closeDuration))
            .AppendCallback(() => band.gameObject.SetActive(false))
            .SetAutoKill(false)
            .Pause();
    }

    private void ResetPose()
    {
        band.gameObject.SetActive(true);
        band.localScale = new Vector3(1f, 0f, 1f);
        lineTop.localScale = new Vector3(0f, 1f, 1f);
        lineBottom.localScale = new Vector3(0f, 1f, 1f);
        content.anchoredPosition = new Vector2(SlideDistance, 0f);
        contentGroup.alpha = 0f;
    }

    private void OnDestroy()
    {
        sequence?.Kill();
    }
}
