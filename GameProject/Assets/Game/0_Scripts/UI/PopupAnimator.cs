using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

//시스템 팝업 공용 등장·닫힘 연출 (어두운 막 + 패널 확대/페이드). 시간 정지(timeScale 0) 중에도 동작
public class PopupAnimator : MonoBehaviour
{
    private const float DimAlpha = 0.6f;
    private const float ShowDuration = 0.15f;
    private const float ShowStartScale = 0.9f;
    private const float HideDuration = 0.12f;
    private const float HideEndScale = 0.95f;

    [SerializeField] private Image dim;               //어두운 막 (검정 Image)
    [SerializeField] private RectTransform panel;     //확대/페이드할 패널
    [SerializeField] private CanvasGroup panelGroup;  //패널 페이드용

    private Sequence sequence;

    private void OnDisable()
    {
        sequence?.Kill();
    }

    //Publics
    public void Show()
    {
        sequence?.Kill();

        SetDimAlpha(0f);
        panel.localScale = Vector3.one * ShowStartScale;
        panelGroup.alpha = 0f;

        sequence = DOTween.Sequence().SetUpdate(true)
            .Join(dim.DOFade(DimAlpha, ShowDuration))
            .Join(panel.DOScale(1f, ShowDuration))
            .Join(panelGroup.DOFade(1f, ShowDuration));
    }

    //연출이 끝나면 onComplete 호출 (보통 오브젝트 비활성화)
    public void Hide(Action onComplete)
    {
        sequence?.Kill();

        sequence = DOTween.Sequence().SetUpdate(true)
            .Join(dim.DOFade(0f, HideDuration))
            .Join(panel.DOScale(HideEndScale, HideDuration))
            .Join(panelGroup.DOFade(0f, HideDuration))
            .OnComplete(() => onComplete?.Invoke());
    }

    //Privates
    private void SetDimAlpha(float alpha)
    {
        Color color = dim.color;
        color.a = alpha;
        dim.color = color;
    }
}
