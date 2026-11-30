using UnityEngine;
using UnityEngine.UI;

public class ContinuePopupUI : MonoBehaviour   //시작 화면: 세이브가 있을 때 계속하기 / 처음부터 다시 선택
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;

    private void OnEnable()
    {
        continueButton.onClick.AddListener(OnContinue);
        newGameButton.onClick.AddListener(OnNewGame);
        SetInteractable(true);
    }

    private void OnDisable()
    {
        continueButton.onClick.RemoveListener(OnContinue);
        newGameButton.onClick.RemoveListener(OnNewGame);
    }

    private void OnContinue()
    {
        SetInteractable(false);   //연타 방지
        SaveSystem.Instance.ContinueGame();
    }

    private void OnNewGame()
    {
        SetInteractable(false);
        SaveSystem.Instance.StartNewGame();
    }

    private void SetInteractable(bool interactable)
    {
        continueButton.interactable = interactable;
        newGameButton.interactable = interactable;
    }
}
