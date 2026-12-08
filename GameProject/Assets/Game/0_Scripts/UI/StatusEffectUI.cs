using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusEffectUI : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private TMP_Text stackCountText;

    private static readonly Vector3[] corners = new Vector3[4];

    //아이콘이 차지하는 화면 영역 (px, 아래쪽이 yMin). 월드 스페이스 캔버스라 카메라로 투영
    public Rect GetScreenRect(Camera camera)
    {
        image.rectTransform.GetWorldCorners(corners);
        Vector2 min = camera.WorldToScreenPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            Vector2 point = camera.WorldToScreenPoint(corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    public void Set(Sprite sprite, int stackCount)
    {
        if (sprite != null) image.sprite = sprite;   //스택 감소 시에는 sprite가 null로 와서 기존 아이콘 유지
        stackCountText.text = stackCount.ToString();
    }
}
