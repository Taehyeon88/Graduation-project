using TMPro;
using UnityEngine;

//웨이브 예고: 다음 웨이브까지 남은 라운드를 표시 (0이면 "이번 라운드 끝", 남은 웨이브가 없으면 숨김)
public class WaveInfoUI : MonoBehaviour
{
    [SerializeField] private TMP_Text waveText;

    private void LateUpdate()
    {
        int rounds = WaveSystem.Instance.RoundsUntilNextWave;
        if (rounds < 0)
        {
            waveText.text = string.Empty;
            return;
        }

        waveText.text = rounds == 0 ? "다음 웨이브: 이번 라운드 끝" : $"다음 웨이브: {rounds}라운드 후";
    }
}
