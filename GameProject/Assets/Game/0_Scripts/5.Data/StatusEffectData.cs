using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/StatusEffectData")]
public class StatusEffectData : ScriptableObject
{
    [field: SerializeField] public StatusEffectType EffectType { get; private set; }
    [field: SerializeField] public string Discription { get; private set; }
    [field: SerializeField] public Sprite spriteImage { get; private set; }
    [field: SerializeField] public Color Color { get; private set; } = Color.white;
    [field: SerializeField] public string ExpireText { get; private set; }   //툴팁 꼬리 줄: 사라지는 조건 (비어 있으면 표시 안 함)

    public bool IsDebuff => EffectType is StatusEffectType.WEAK or StatusEffectType.VULNERABLE or StatusEffectType.STUN;
}
