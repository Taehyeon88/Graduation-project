using UnityEngine;
using UnityEngine.UI;

public class DemoUI : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    private void OnEnable()
    {
        restartButton.onClick.AddListener(RestartGame);
    }

    private void OnDisable()
    {
        restartButton.onClick.RemoveListener(RestartGame);
    }

    private void RestartGame()  //첫 스테이지부터 시작
    {
        SaveSystem.Instance.StartNewGame();
    }
}
