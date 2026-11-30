using UnityEngine;
using UnityEngine.UI;

public class StartSceneSystem : Singleton<StartSceneSystem>
{
    private const int BgmSoundId = 5001;

    [Header("Buttons")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button settingButton;
    [SerializeField] private Button endGameButton;

    [Header("Popup")]
    [SerializeField] private ContinuePopupUI continuePopup;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
    }
    private void Start()
    {
        if (Instance != this) return;
        SoundSystem.Instance.PlaySound(BgmSoundId);
    }
    private void OnEnable()
    {
        startGameButton.onClick.AddListener(StartGame);
        settingButton.onClick.AddListener(OnSettingUI);
        endGameButton.onClick.AddListener(EndGame);
    }
    private void OnDisable()
    {
        startGameButton.onClick.RemoveListener(StartGame);
        settingButton.onClick.RemoveListener(OnSettingUI);
        endGameButton.onClick.RemoveListener(EndGame);
    }

    private void StartGame()
    {
        if (SaveSystem.Instance.HasSave)
            continuePopup.gameObject.SetActive(true);   //계속하기 / 처음부터 다시 선택
        else
            SaveSystem.Instance.StartNewGame();
    }

    private void OnSettingUI()
    {
        SettingUI.Instance.SetActiveSettingUI(true);
    }

    private void EndGame()
    {
        Application.Quit();
    }

    //Publics

    public void OffSettingUI()
    {
        SettingUI.Instance.SetActiveSettingUI(false);
    }
}
