using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//일시정지·설정 창 (모든 화면의 톱니바퀴가 여는 하나의 창). 연 곳에 따라 제목과 아래 버튼만 바뀌고 사운드 조절은 어디서나 같다
public class SettingUI : Singleton<SettingUI>   //GAMEMASTER 하위에서 씬을 넘나듦
{
    private const string StartSceneName = "StartScene";
    private const string BattleSceneName = "GameDemoScene";   //전투 씬 (TopBarLayoutUI와 같은 이름)

    private const string BattleTitle = "일시정지";
    private const string OtherTitle = "설정";
    private const string ContinueLabel = "계속하기";
    private const string CloseLabel = "닫기";
    private const string LeaveBattleLabel = "스테이지 선택으로";
    private const string LeaveToStartLabel = "시작 화면으로";
    private const string ConfirmSubText = "이번 전투의 진행은 사라집니다";
    private const string LeaveConfirmTitle = "전투를 포기하고 나갈까요?";
    private const string LeaveConfirmLabel = "나가기";
    private const string RestartConfirmTitle = "전투를 처음부터 다시 할까요?";
    private const string RestartConfirmLabel = "다시 시작";

    private enum Context { Start, Hub, Battle }       //시작 화면 / 전투 외 화면(스테이지 선택·트리·승급·준비) / 전투
    private enum ConfirmKind { Leave, Restart }

    [Header("Window")]
    [SerializeField] private Transform panel;               //배경 막 + 창 전체 (평소 꺼짐)
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image titleIcon;
    [SerializeField] private Sprite pauseIcon;
    [SerializeField] private Sprite gearIcon;
    [SerializeField] private Button closeButton;            //판넬 오른쪽 위 ✕
    [SerializeField] private Button dimButton;              //배경 막 (바깥을 누르면 계속하기·닫기와 같음)
    [SerializeField] private GameObject pausedBanner;       //화면 위쪽 "❚❚ 전투 일시정지 중" (전투에서만)

    [Header("Buttons")]
    [SerializeField] private Button primaryButton;          //계속하기 / 닫기
    [SerializeField] private TMP_Text primaryLabel;
    [SerializeField] private GameObject secondaryRow;
    [SerializeField] private Button restartButton;          //다시 시작 (전투에서만)
    [SerializeField] private Button leaveButton;            //스테이지 선택으로(전투) / 시작 화면으로(그 외)
    [SerializeField] private TMP_Text leaveLabel;

    [Header("Confirm")]
    [SerializeField] private GameObject confirmRoot;        //일시정지 판넬 위에 뜨는 확인 창 (평소 꺼짐)
    [SerializeField] private Button confirmDimButton;       //확인 창 바깥 (취소와 같음)
    [SerializeField] private TMP_Text confirmTitleText;
    [SerializeField] private TMP_Text confirmSubText;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmButtonLabel;

    private Context context;
    private ConfirmKind confirmKind;
    private bool isPausedByThis;   //이 창이 전투를 멈춰 둔 상태

    public bool IsActive => panel.gameObject.activeSelf;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
    }

    private void OnEnable()
    {
        closeButton.onClick.AddListener(Close);
        dimButton.onClick.AddListener(Close);
        primaryButton.onClick.AddListener(Close);
        restartButton.onClick.AddListener(OnRestartClicked);
        leaveButton.onClick.AddListener(OnLeaveClicked);
        confirmDimButton.onClick.AddListener(CloseConfirm);
        cancelButton.onClick.AddListener(CloseConfirm);
        confirmButton.onClick.AddListener(OnConfirmClicked);
    }

    private void OnDisable()
    {
        closeButton.onClick.RemoveListener(Close);
        dimButton.onClick.RemoveListener(Close);
        primaryButton.onClick.RemoveListener(Close);
        restartButton.onClick.RemoveListener(OnRestartClicked);
        leaveButton.onClick.RemoveListener(OnLeaveClicked);
        confirmDimButton.onClick.RemoveListener(CloseConfirm);
        cancelButton.onClick.RemoveListener(CloseConfirm);
        confirmButton.onClick.RemoveListener(OnConfirmClicked);
    }

    private void Update()
    {
        if (Instance != this) return;

        if (IsActive && Input.GetKeyDown(KeyCode.Escape))
        {
            if (confirmRoot.activeSelf) CloseConfirm();   //확인 창이 떠 있으면 그것부터 닫음
            else Close();                                 //✕와 같은 동작
        }
    }

    //Publics
    //톱니바퀴(HUD Setting 아이콘)·시작 화면 설정 버튼의 onClick에 연결
    public void OpenFromHUD() => SetActiveSettingUI(true);

    public void SetActiveSettingUI(bool active)
    {
        if (active) Open();
        else Close();
    }

    //Privates
    private void Open()
    {
        context = GetContext();
        bool isBattle = context == Context.Battle;
        bool isTutorial = IsTutorialActive();   //튜토리얼 전투는 다시 시작을 숨기고, 나가기는 시작 화면으로만

        titleText.SetText(isBattle ? BattleTitle : OtherTitle);
        titleIcon.sprite = isBattle ? pauseIcon : gearIcon;
        primaryLabel.SetText(isBattle ? ContinueLabel : CloseLabel);
        pausedBanner.SetActive(isBattle);

        restartButton.gameObject.SetActive(isBattle && !isTutorial);
        leaveButton.gameObject.SetActive(context != Context.Start);
        leaveButton.interactable = true;
        leaveLabel.SetText(isBattle && !isTutorial ? LeaveBattleLabel : LeaveToStartLabel);
        secondaryRow.SetActive(restartButton.gameObject.activeSelf || leaveButton.gameObject.activeSelf);

        confirmRoot.SetActive(false);
        panel.gameObject.SetActive(true);

        if (isBattle)
        {
            SoundSystem.Instance.SetBgmDucked(true);   //배경음악을 낮춰 멈춘 것을 소리로도 알림
            if (!isTutorial && PauseSystem.Instance != null && !PauseSystem.Instance.IsPausing())
            {
                PauseSystem.Instance.SetPause(true);
                isPausedByThis = true;
            }
        }
        TutorialSystem.NotifySettingOpen(true);   //튜토리얼 중이면 열린 동안 전투 진행 정지
    }

    private void Close()
    {
        if (!IsActive) return;

        confirmRoot.SetActive(false);
        panel.gameObject.SetActive(false);
        ResumeBattle();   //튜토리얼의 정지 계산이 이 창의 정지를 덮어쓰지 않도록 먼저 푼다
        TutorialSystem.NotifySettingOpen(false);
        PlayerPrefs.Save();   //루트는 활성 유지라 OnDisable이 없으므로 닫을 때 볼륨 설정을 디스크에 반영
    }

    //전투 정지와 배경음악 감쇠를 원래대로
    private void ResumeBattle()
    {
        SoundSystem.Instance.SetBgmDucked(false);
        if (!isPausedByThis) return;

        isPausedByThis = false;
        PauseSystem.Instance.SetPause(false);
    }

    private Context GetContext()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == StartSceneName) return Context.Start;
        return sceneName == BattleSceneName ? Context.Battle : Context.Hub;
    }

    private void OnLeaveClicked()
    {
        if (context == Context.Battle) OpenConfirm(ConfirmKind.Leave);
        else GoToMainMenu();   //잃을 것이 없으므로 확인 없이 바로 이동
    }

    private void OnRestartClicked() => OpenConfirm(ConfirmKind.Restart);

    private void OpenConfirm(ConfirmKind kind)
    {
        confirmKind = kind;
        bool isLeave = kind == ConfirmKind.Leave;
        confirmTitleText.SetText(isLeave ? LeaveConfirmTitle : RestartConfirmTitle);
        confirmSubText.SetText(ConfirmSubText);
        confirmButtonLabel.SetText(isLeave ? LeaveConfirmLabel : RestartConfirmLabel);
        confirmRoot.SetActive(true);
    }

    private void CloseConfirm() => confirmRoot.SetActive(false);

    private void OnConfirmClicked()
    {
        Close();   //정지·배경음악을 풀어야 페이드가 멈추지 않고 진행됨 (창이 닫혀 연타도 막힘)

        if (confirmKind == ConfirmKind.Restart) GameSystem.Instance.RetryStage();
        else if (IsTutorialActive()) GoToMainMenu();   //클리어 전 튜토리얼은 스테이지 선택으로 보내지 않음
        else GameSystem.Instance.ReturnToStageSelect();
    }

    private static bool IsTutorialActive() => TutorialSystem.Instance != null && TutorialSystem.Instance.IsActive;

    private void GoToMainMenu()
    {
        leaveButton.interactable = false;   //연타 방지
        Close();
        FadeSystem.Instance.LoadSceneWithFade(StartSceneName);
    }
}
