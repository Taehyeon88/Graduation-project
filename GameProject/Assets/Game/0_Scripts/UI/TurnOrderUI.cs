using TMPro;
using UnityEngine;

//라운드·단계 패널: "라운드 N" 표시 + 내 턴 › 자동 전투 › 적 턴 중 지금 단계를 배지로 강조 (배지는 현재 단어 뒤로 이동)
public class TurnOrderUI : MonoBehaviour
{
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text[] phaseTexts;        //내 턴, 자동 전투, 적 턴 순서
    [SerializeField] private TMP_Text[] separatorTexts;    //단어 사이의 › (phaseTexts보다 1개 적음)
    [SerializeField] private RectTransform phaseBadge;

    [Header("Style")]
    [SerializeField] private float activeFontSize = 18f;
    [SerializeField] private float idleFontSize = 15f;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color idleColor = new(0.702f, 0.604f, 0.51f, 1f);        //#B39A82
    [SerializeField] private Color roundNumberColor = new(0.851f, 0.51f, 0.165f, 1f); //#D9822A

    [Header("Layout (패널 왼쪽 위 기준 px)")]
    [SerializeField] private float firstWordX = 257f;      //첫 단어의 왼쪽 끝
    [SerializeField] private float badgePadding = 18f;     //배지가 단어 좌우로 더 나오는 길이
    [SerializeField] private float elementGap = 5f;        //단어·구분 기호 사이 간격

    private int shownPhase = -2;     //마지막으로 표시한 값 (바뀔 때만 갱신)
    private int shownRound = -1;

    private void LateUpdate()
    {
        int round = TurnSystem.Instance.CurrentTurn_Number;
        int phase = GetPhaseIndex(TurnSystem.Instance.CurrentTurn);
        if (round == shownRound && phase == shownPhase) return;

        shownRound = round;
        shownPhase = phase;
        Refresh(round, phase);
    }

    //Privates
    //내 턴 = Player, 자동 전투 = AutoBattle, 적 턴 = Enemy. 그 밖의 턴(게임 준비 등)은 강조 없음
    private int GetPhaseIndex(TurnType turn) => turn switch
    {
        TurnType.Player => 0,
        TurnType.AutoBattle => 1,
        TurnType.Enemy => 2,
        _ => -1
    };

    private void Refresh(int round, int phase)
    {
        roundText.SetText($"라운드 <color=#{ColorUtility.ToHtmlStringRGB(roundNumberColor)}>{round}</color>");

        float cursor = firstWordX;
        phaseBadge.gameObject.SetActive(phase >= 0);

        for (int i = 0; i < phaseTexts.Length; i++)
        {
            bool active = i == phase;
            TMP_Text word = phaseTexts[i];
            word.fontSize = active ? activeFontSize : idleFontSize;
            word.color = active ? activeColor : idleColor;
            word.ForceMeshUpdate();

            float width = word.preferredWidth;
            SetX(word.rectTransform, cursor, width);
            if (active)
            {
                SetX(phaseBadge, cursor - badgePadding, width + badgePadding * 2f);
                cursor += badgePadding;
            }
            cursor += width + elementGap;

            if (i >= separatorTexts.Length) continue;

            TMP_Text separator = separatorTexts[i];
            separator.ForceMeshUpdate();
            float separatorWidth = separator.preferredWidth;
            SetX(separator.rectTransform, cursor, separatorWidth);
            cursor += separatorWidth + elementGap;
        }
    }

    private void SetX(RectTransform rect, float x, float width)
    {
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }
}
