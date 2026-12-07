using System;
using UnityEngine;
using UnityEngine.UI;

public class HeroCardSlotUI : MonoBehaviour   //정보 팝업의 영웅 카드 한 장 — 카드 표시(CardViewInPile) + 선택 토글
{
    [SerializeField] private CardViewInPile cardView;
    [SerializeField] private Button button;
    [SerializeField] private GameObject selectedMark;   //선택 테두리 (보유 카드에서 덱에 넣은 카드)
    [SerializeField] private GameObject checkBadge;     //체크 배지 (덱에 넣은 카드)
    [SerializeField] private GameObject lockedMark;     //잠금 배지 (기본 제공(고정) 또는 선택 불가)

    public Hero Hero { get; private set; }

    private Action<HeroCardSlotUI> clicked;

    private void OnEnable()
    {
        button.onClick.AddListener(OnClick);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(OnClick);
    }

    //Publics
    public void SetUp(Hero hero, bool isLocked, Action<HeroCardSlotUI> onClick)
    {
        Hero = hero;
        clicked = onClick;
        cardView.SetUp(new Card(hero));
        lockedMark.SetActive(isLocked);
        button.interactable = !isLocked && onClick != null;
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        selectedMark.SetActive(selected);
        checkBadge.SetActive(selected);
    }

    //덱 받침에 놓인 카드: 테두리 없이 체크 배지만 (누를 수 없음)
    public void SetPicked()
    {
        selectedMark.SetActive(false);
        checkBadge.SetActive(true);
        button.interactable = false;
    }

    //Privates
    private void OnClick()
    {
        clicked?.Invoke(this);
    }
}
