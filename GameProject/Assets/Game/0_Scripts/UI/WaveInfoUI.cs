using TMPro;
using UnityEngine;
using UnityEngine.UI;

//웨이브 예고: 다음 웨이브까지 남은 라운드를 알약에 표시 (0이면 "이번 라운드 끝", 남은 웨이브가 없으면 알약째 숨김)
public class WaveInfoUI : MonoBehaviour
{
    [SerializeField] private Image pill;             //알약 틀 (이 오브젝트 자신)
    [SerializeField] private GameObject content;     //아이콘 + 글자 묶음
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private Color roundColor = new(0.859f, 0.255f, 0.231f, 1f);   //#DB413B
    [SerializeField] private float roundFontSize = 23f;

    private int shownRounds = int.MinValue;   //마지막으로 표시한 값 (바뀔 때만 갱신)

    private void LateUpdate()
    {
        int rounds = WaveSystem.Instance.RoundsUntilNextWave;
        if (rounds == shownRounds) return;

        shownRounds = rounds;
        bool visible = rounds >= 0;
        pill.enabled = visible;
        content.SetActive(visible);
        if (!visible) return;

        waveText.SetText(rounds == 0
            ? "이번 라운드 끝 웨이브"
            : $"다음 웨이브 <color=#{ColorUtility.ToHtmlStringRGB(roundColor)}><size={roundFontSize}>{rounds}</size></color>라운드 뒤");
    }
}
