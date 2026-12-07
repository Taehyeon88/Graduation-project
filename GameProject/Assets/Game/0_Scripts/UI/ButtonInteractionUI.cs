using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//버튼 호버 확대 / 클릭 펀치 / (선택) 누르는 동안 아래로 눌림 (클릭 사운드는 ButtonClickSound)
public class ButtonInteractionUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
{
    private const float PunchDuration = 0.2f;

    [SerializeField] private Button button;
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float hoverDuration = 0.15f;
    [SerializeField] private float punchStrength = 0.1f;
    [SerializeField] private float pressOffset;   //누르는 동안 아래로 내려가는 거리 (캔버스 단위, 0이면 사용 안 함)

    private bool isPressed;

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        Release();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;
        transform.DOKill();
        transform.DOScale(hoverScale, hoverDuration);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.DOKill();
        transform.DOScale(1f, hoverDuration);
        Release();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pressOffset == 0f || !button.interactable || isPressed) return;

        isPressed = true;
        ((RectTransform)transform).anchoredPosition += Vector2.down * pressOffset;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!button.interactable) return;
        transform.DOKill();
        transform.localScale = Vector3.one * hoverScale;
        transform.DOPunchScale(Vector3.one * punchStrength, PunchDuration);
    }

    private void Release()
    {
        if (!isPressed) return;

        isPressed = false;
        ((RectTransform)transform).anchoredPosition += Vector2.up * pressOffset;
    }
}
