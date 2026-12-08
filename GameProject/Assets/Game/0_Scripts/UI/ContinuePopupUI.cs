using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ContinuePopupUI : MonoBehaviour   //시작 화면: 세이브가 있을 때 저장 요약을 보여 주고 계속하기 / 처음부터 다시 선택
{
    private static readonly CultureInfo KoreanCulture = new("ko-KR");

    [SerializeField] private PopupAnimator animator;

    [Header("Main")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;

    [Header("Summary")]
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text insigniaText;
    [SerializeField] private TMP_Text starText;
    [SerializeField] private TMP_Text heroCountText;
    [SerializeField] private TMP_Text lastPlayedText;   //저장 시각이 없는 세이브면 숨김

    [Header("Confirm")]
    [SerializeField] private GameObject confirmPanel;   //처음부터 다시 확인창
    [SerializeField] private Button confirmCancelButton;
    [SerializeField] private Button confirmEraseButton;

    private bool isClosing;

    private void OnEnable()
    {
        closeButton.onClick.AddListener(Close);
        continueButton.onClick.AddListener(OnContinue);
        newGameButton.onClick.AddListener(OpenConfirm);
        confirmCancelButton.onClick.AddListener(CloseConfirm);
        confirmEraseButton.onClick.AddListener(OnNewGame);

        isClosing = false;
        SetInteractable(true);
        ShowMain();
        RefreshSummary();
        animator.Show();
    }

    private void OnDisable()
    {
        closeButton.onClick.RemoveListener(Close);
        continueButton.onClick.RemoveListener(OnContinue);
        newGameButton.onClick.RemoveListener(OpenConfirm);
        confirmCancelButton.onClick.RemoveListener(CloseConfirm);
        confirmEraseButton.onClick.RemoveListener(OnNewGame);
    }

    private void Update()
    {
        if (isClosing || !Input.GetKeyDown(KeyCode.Escape)) return;

        if (confirmPanel.activeSelf)
            CloseConfirm();   //확인창에서 Esc = 취소 (이어하기 팝업으로 복귀)
        else
            Close();
    }

    //Privates
    private void RefreshSummary()
    {
        if (!SaveSystem.Instance.TryGetSummary(out SaveSummary summary)) return;

        stageText.SetText(string.IsNullOrEmpty(summary.StructureName)
            ? $"스테이지 {summary.StageLevel}"
            : $"스테이지 {summary.StageLevel} · {summary.StructureName}");
        insigniaText.SetText(summary.Insignias.ToString());
        starText.SetText(summary.Stars.ToString());
        heroCountText.SetText($"영웅 {summary.HeroCount}명");

        lastPlayedText.gameObject.SetActive(summary.SavedAt.HasValue);
        if (summary.SavedAt.HasValue)
            lastPlayedText.SetText($"마지막 플레이 · {summary.SavedAt.Value.ToString("M월 d일 tt h:mm", KoreanCulture)}");
    }

    private void Close()
    {
        if (isClosing) return;

        isClosing = true;
        SetInteractable(false);
        animator.Hide(() => gameObject.SetActive(false));
    }

    private void OnContinue()
    {
        SetInteractable(false);   //연타 방지
        SaveSystem.Instance.ContinueGame();
    }

    private void OpenConfirm()
    {
        mainPanel.SetActive(false);
        confirmPanel.SetActive(true);
    }

    private void CloseConfirm()
    {
        ShowMain();
    }

    private void OnNewGame()
    {
        SetInteractable(false);
        SaveSystem.Instance.StartNewGame();
    }

    private void ShowMain()
    {
        mainPanel.SetActive(true);
        confirmPanel.SetActive(false);
    }

    private void SetInteractable(bool interactable)
    {
        closeButton.interactable = interactable;
        continueButton.interactable = interactable;
        newGameButton.interactable = interactable;
        confirmCancelButton.interactable = interactable;
        confirmEraseButton.interactable = interactable;
    }
}
