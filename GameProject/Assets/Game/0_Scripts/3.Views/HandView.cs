using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class HandView : MonoBehaviour
{
    [Range(0f, 2f)]
    [SerializeField] private float spacingRate = 0.92f;     //카드 간격 비율 (비율 * 카드 너비, 1 미만이면 카드끼리 겹침)
    [SerializeField] private float layoutDuration = 0.15f;

    [Header("Fan")]
    [SerializeField] private float fanAngle = 2f;           //양끝 카드의 기울기 (왼쪽은 반시계, 오른쪽은 시계)
    [SerializeField] private float fanDrop = 3f;            //양끝 카드가 아래로 내려가는 거리 (px)

    private readonly List<CardView> cards = new();

    //Publics
    public IEnumerator AddCard(CardView cardView)
    {
        cards.Add(cardView);
        yield return UpdateCardPositions(layoutDuration);
    }

    public CardView RemoveCard(Card card)
    {
        CardView cardView = cards.Find(view => view.Card == card);
        if (cardView == null) return null;

        cards.Remove(cardView);
        StartCoroutine(UpdateCardPositions(layoutDuration));
        return cardView;
    }

    //Privates
    private IEnumerator UpdateCardPositions(float duration)
    {
        if (cards.Count == 0) yield break;

        int cardCount = cards.Count;
        for (int i = 0; i < cardCount; i++)
        {
            RectTransform card = cards[i].GetComponent<RectTransform>();

            float moveDistance = (i - (cardCount - 1) / 2f) * spacingRate * card.rect.width;
            float t = cardCount > 1 ? i / (float)(cardCount - 1) : 0.5f;
            float edge = Mathf.Abs(t - 0.5f) * 2f;                  //가운데 0, 양끝 1
            float angle = Mathf.Lerp(fanAngle, -fanAngle, t);

            card.SetSiblingIndex(i);                                //오른쪽 카드가 위에 그려짐
            card.DOAnchorPos(new Vector2(moveDistance, -fanDrop * edge), duration);
            card.DORotateQuaternion(Quaternion.Euler(0f, 0f, angle), duration);
        }
        yield return new WaitForSeconds(duration);
    }
}
