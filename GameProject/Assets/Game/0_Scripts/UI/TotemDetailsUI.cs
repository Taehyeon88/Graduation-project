using TMPro;
using UnityEngine;
using UnityEngine.UI;

//적 대장(신교의 토템) 호버 정보 패널 — 용병대장 패널과 같은 모양, 특성 칸 2개
public class TotemDetailsUI : MonoBehaviour
{
    [Header("Token")]
    [SerializeField] private Image portrait;   //PortraitFrame/Portrait
    [SerializeField] private TMP_Text title;

    [Header("Stats (Amount)")]
    [SerializeField] private TMP_Text attack;
    [SerializeField] private TMP_Text health;
    [SerializeField] private TMP_Text speed;

    [Header("Ability")]
    [SerializeField] private AbilitySlot nutrientSlot;   //영양 분배
    [SerializeField] private AbilitySlot burstSlot;      //영양 방출

    //Publics
    public void Show(TotemBossData boss, int currentHealth, int maxHealth, int pendingBursts)
    {
        portrait.sprite = boss.Sprite;
        title.text = RichTextFormatter.Format(boss.Name);

        attack.text = boss.BurstDamage.ToString();   //직접 공격은 없고 영양 방출 피해량을 표시
        health.text = $"{currentHealth}/{maxHealth}";
        speed.text = "-";

        nutrientSlot.SetUp(boss.NutrientName, boss.GetNutrientText(), boss.Sprite);
        string pending = pendingBursts > 0 ? $"\n(방출 대기 {pendingBursts})" : string.Empty;
        burstSlot.SetUp(boss.BurstName, boss.GetBurstText() + pending, boss.Sprite);

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
