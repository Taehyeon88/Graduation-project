using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//AP를 보석 칸으로 표시: 남은 만큼 왼쪽부터 찬 보석, 나머지는 빈 보석 (칸 수는 최대 AP를 따름)
public class APUI : MonoBehaviour
{
    [Header("Gems")]
    [SerializeField] private Image gemTemplate;           //보석 1칸 견본 (비활성 자식, 복제해서 칸 수만큼 만듦)
    [SerializeField] private Sprite filledSprite;
    [SerializeField] private Sprite emptySprite;

    [Header("Connection Line")]
    [SerializeField] private RectTransform connectionLine;

    [Header("Layout (오른쪽 위 기준, 1920x1080 px)")]
    [SerializeField] private float gemWidth = 46f;
    [SerializeField] private float gemPitch = 49f;        //보석 왼쪽 끝 사이 간격
    [SerializeField] private float lineInset = 9f;        //연결선이 맨 끝 보석보다 안쪽으로 들어가는 길이
    [SerializeField] private float lineOffsetY = 22f;     //연결선 위쪽 모서리의 아래 방향 거리

    private readonly List<Image> gems = new();

    private void Start()
    {
        Show(APSystem.Instance.CurrentAP);
    }

    //Publics
    public void RefillAPUI(int ap)
    {
        Show(ap);
    }
    public void SpendAPUI(int ap)
    {
        Show(ap);
    }

    //Privates
    private void Show(int ap)
    {
        int max = APSystem.Instance.MaxAP;

        while (gems.Count < max)
            gems.Add(Instantiate(gemTemplate, gemTemplate.transform.parent));

        for (int i = 0; i < gems.Count; i++)
        {
            Image gem = gems[i];
            gem.gameObject.SetActive(i < max);
            if (i >= max) continue;

            //오른쪽 끝을 고정하고 왼쪽으로 늘어남
            gem.rectTransform.anchoredPosition = new Vector2(-(max - 1 - i) * gemPitch, 0f);
            gem.sprite = i < ap ? filledSprite : emptySprite;
        }

        float lineWidth = (max - 1) * gemPitch + gemWidth - lineInset * 2f;
        connectionLine.anchoredPosition = new Vector2(-lineInset, -lineOffsetY);
        connectionLine.sizeDelta = new Vector2(lineWidth, connectionLine.sizeDelta.y);
    }
}
