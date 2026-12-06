using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    [SerializeField] private Button endGameButton;
    [SerializeField] private TMP_Text reasonText;   //병력 소진 패배 사유 (일반 패배는 비움)
    private void OnEnable()
    {
        restartButton.onClick.AddListener(RestartGame);
        endGameButton.onClick.AddListener(EndGame);
    }

    private void OnDisable()
    {
        restartButton.onClick.RemoveListener(RestartGame);
        endGameButton.onClick.RemoveListener(EndGame);
    }

    public void SetReason(bool isTroopsExhausted)
    {
        reasonText.text = isTroopsExhausted ? "더 이상 싸울 영웅이 없습니다" : string.Empty;
    }

    private void RestartGame()  //같은 스테이지·같은 선택으로 재도전
    {
        GameSystem.Instance.RetryStage();
    }

    private void EndGame()  //스테이지 선택 화면으로 돌아가기
    {
        GameSystem.Instance.ReturnToStageSelect();
    }
}
