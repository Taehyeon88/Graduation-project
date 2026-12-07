using UnityEngine;
using UnityEngine.UI;

//비활성 표현: 대상 그래픽 색에 #9A9A9A를 곱함 (투명도는 건드리지 않음)
public class GraphicTinter : MonoBehaviour
{
    public static readonly Color DisabledTint = new Color32(154, 154, 154, 255);

    [SerializeField] private Graphic[] targets;   //비우면 자신과 모든 자식 그래픽

    private Color[] originals;
    private bool disabled;

    //Publics
    public void SetDisabled(bool value)
    {
        if (originals == null) CacheOriginals();
        if (value == disabled) return;

        disabled = value;
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] == null) continue;
            targets[i].color = disabled ? originals[i] * DisabledTint : originals[i];
        }
    }

    //Privates
    private void CacheOriginals()
    {
        if (targets == null || targets.Length == 0) targets = GetComponentsInChildren<Graphic>(true);

        originals = new Color[targets.Length];
        for (int i = 0; i < targets.Length; i++)
            originals[i] = targets[i] != null ? targets[i].color : Color.white;
    }
}
