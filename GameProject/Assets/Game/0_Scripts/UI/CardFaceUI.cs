using TMPro;
using UnityEngine;
using UnityEngine.UI;

//카드 앞면: 이름, 비용 보석, 그림, 공격력·체력·속도, 첫 특성 아이콘을 채움 (손패 카드·더미 목록 카드 공용)
public class CardFaceUI : MonoBehaviour
{
    [SerializeField] private Transform manas;       //코스트 슬롯 부모 (코스트 개수만큼 하위 슬롯 활성화)
    [SerializeField] private Image image;           //캐릭터 슬롯 그림
    [SerializeField] private Image traitIcon;       //왼쪽 위 탭의 특성 아이콘
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text speedText;

    //Publics
    public void SetUp(Card card)
    {
        Hero hero = card.Unit;

        SetCost(card.APCost);
        image.sprite = card.Image;
        image.preserveAspect = true;   //슬롯은 고정, 스프라이트 비율 유지
        nameText.SetText(card.Title);
        attackText.SetText(hero.Damage.ToString());
        healthText.SetText(hero.MaxHealth.ToString());
        speedText.SetText(hero.Speed.ToString());
        SetTraitIcon(hero);
    }

    //Privates
    private void SetCost(int cost)
    {
        for (int i = 0; i < manas.childCount; i++)
            manas.GetChild(i).gameObject.SetActive(i < cost);
    }

    //특성이 없거나 아이콘이 없으면 숨김
    private void SetTraitIcon(Hero hero)
    {
        Sprite sprite = null;
        foreach (TraitData trait in hero.Traits)
        {
            if (trait == null || trait.Image == null) continue;
            sprite = trait.Image;
            break;
        }

        traitIcon.sprite = sprite;
        traitIcon.enabled = sprite != null;
    }
}
