using TMPro;
using UnityEngine;

//전투 중 별 조건 패널 (읽기 전용): ★1~★3 조건 문구만 보여 줌. 달성 판정은 승리 시 StarSystem이 하므로 여기서는 하지 않음
public class StarConditionUI : MonoBehaviour
{
    [SerializeField] private TMP_Text[] conditionTexts;

    private void Start()
    {
        StageData stage = GameSystem.Instance.CurrentStageData;
        for (int i = 0; i < conditionTexts.Length; i++)
            conditionTexts[i].SetText(StarSystem.GetStarDescription(stage, i));
    }
}
