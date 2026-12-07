using TMPro;
using UnityEngine;
using UnityEngine.UI;

//스테이지 선택 맵의 상시 말풍선 ("스테이지 N" + 별 3개). 월드 대상(깃발 기준점) 위에 따라다님
public class PinnedTooltipUI : MonoBehaviour
{
    private const float GuideHeight = 1080f;   //가이드 기준 화면 높이 (월드 1x px = 화면 1px)

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image[] starImages;
    [SerializeField] private Sprite filledStar;
    [SerializeField] private Sprite emptyStar;
    [SerializeField] private float bottomAboveTarget = 161f;   //대상 기준점에서 몸통 아래 가장자리까지 높이 (1x px, 시안)

    private Transform target;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 screen = Camera.main.WorldToScreenPoint(target.position);
        transform.position = new Vector3(screen.x, screen.y + bottomAboveTarget * Screen.height / GuideHeight, 0f);   //루트 pivot = 몸통 아래 가운데
    }

    public void Show(Transform target, string title, bool[] stars)
    {
        this.target = target;
        titleText.SetText(title);
        for (int i = 0; i < starImages.Length; i++)
        {
            starImages[i].sprite = stars != null && i < stars.Length && stars[i] ? filledStar : emptyStar;
        }
        gameObject.SetActive(true);
        LateUpdate();
    }

    public void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }
}
