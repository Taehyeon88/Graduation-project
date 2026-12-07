using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//좌상단 상단 표시줄 레이아웃 전환: 전투 씬 = 스테이지 번호 포함 알약, 그 외 씬 = 스테이지 번호를 숨긴 짧은 알약
public class TopBarLayoutUI : MonoBehaviour
{
    private const string BattleSceneName = "GameDemoScene";   //전투 씬 (StageLauncherWindow와 같은 이름)

    [SerializeField] private Image background;
    [SerializeField] private Sprite otherBackground;   //전투 외 씬의 알약 (pill_topbar_stage)
    [SerializeField] private float otherWidth = 192f;
    [SerializeField] private GameObject stageGroup;    //스테이지 번호 묶음 — 전투 씬에서만 표시
    [SerializeField] private RectTransform insignia;
    [SerializeField] private RectTransform star;
    [SerializeField] private float otherInsigniaX = 103f;   //전투 외 씬의 휘장·별 묶음 x
    [SerializeField] private float otherStarX = 190f;

    private Sprite battleBackground;   //씬 인스턴스에 저장된 전투용 값 (처음 한 번 기억)
    private float battleWidth;
    private float battleInsigniaX;
    private float battleStarX;
    private bool isCaptured;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        Apply(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply(scene.name);
    }

    private void Apply(string sceneName)
    {
        if (!isCaptured)
        {
            isCaptured = true;
            battleBackground = background.sprite;
            battleWidth = background.rectTransform.sizeDelta.x;
            battleInsigniaX = insignia.anchoredPosition.x;
            battleStarX = star.anchoredPosition.x;
        }

        bool isBattle = sceneName == BattleSceneName;
        stageGroup.SetActive(isBattle);
        background.sprite = isBattle ? battleBackground : otherBackground;
        background.rectTransform.sizeDelta = new Vector2(isBattle ? battleWidth : otherWidth, background.rectTransform.sizeDelta.y);
        insignia.anchoredPosition = new Vector2(isBattle ? battleInsigniaX : otherInsigniaX, insignia.anchoredPosition.y);
        star.anchoredPosition = new Vector2(isBattle ? battleStarX : otherStarX, star.anchoredPosition.y);
    }
}
