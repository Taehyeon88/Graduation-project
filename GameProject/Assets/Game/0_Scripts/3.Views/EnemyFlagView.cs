using TMPro;
using UnityEngine;

public class EnemyFlagView : Token   //그리드 밖에 존재하는 적 코어 (TokenGrid 미등록, 표시 전용)
{
    [SerializeField] private TMP_Text healthText;

    public void SetUp(EnemyFlagData enemyFlagData)
    {
        SetUpBaseBase(enemyFlagData);
    }

    //적 대장이 있는 스테이지: 깃발 모델을 대장 이미지로 교체 (이미지가 없으면 깃발 그대로)
    public void SetSprite(Sprite sprite)
    {
        if (sprite != null)
            Model.sprite = sprite;
    }

    public void PlayHitShake()
    {
        SoundSystem.Instance.PlaySound(1);
        Utility.GetHitShakeTween(this);
    }

    public void UpdateHealth(int currentHealth)
    {
        if (healthText != null)
            healthText.SetText(currentHealth.ToString());
    }
}
