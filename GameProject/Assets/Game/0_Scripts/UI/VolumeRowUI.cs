using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//설정창 사운드 한 줄: [스피커 버튼] 이름 ──●── 80%. 슬라이더(Slider)가 달린 오브젝트에 붙인다 (손을 뗄 때를 받기 위해)
//슬라이더 0~10(10 단위 스냅) = 볼륨 0~1, 바꾸는 즉시 저장. 음소거는 값을 보존한 채 소리만 끔 (믹서 적용은 SoundSystem)
[RequireComponent(typeof(Slider))]
public class VolumeRowUI : MonoBehaviour, IPointerUpHandler
{
    private const int SfxSampleSoundId = 2;   //효과음 슬라이더에서 손을 뗄 때 들려주는 샘플 (SFX 믹서 그룹 소리여야 슬라이더가 반영됨)
    private const int StepCount = 10;         //슬라이더 칸 수 (10% 단위)

    [SerializeField] private string volumeKey;   //"Master" / "BGM" / "SFX" (PlayerPrefs·믹서 파라미터명)
    [SerializeField] private bool playSampleOnRelease;
    [SerializeField] private Button muteButton;
    [SerializeField] private Image speakerIcon;
    [SerializeField] private Sprite speakerOnSprite;
    [SerializeField] private Sprite speakerOffSprite;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private Image fillImage;
    [SerializeField] private Color fillColor = new Color32(0x3E, 0x8E, 0x86, 255);        //청록
    [SerializeField] private Color mutedFillColor = new Color32(0xB9, 0xAF, 0xA3, 255);   //음소거 회색
    [SerializeField] private Color textColor = new Color32(0x5A, 0x40, 0x30, 255);        //갈색
    [SerializeField] private Color mutedTextColor = new Color32(0xB0, 0x9E, 0x88, 255);

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        slider.minValue = 0;
        slider.maxValue = StepCount;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(Mathf.Round(SoundSystem.GetSavedVolume(volumeKey) * StepCount));   //리스너 등록 전이라 저장·적용은 일어나지 않음
        Refresh();

        slider.onValueChanged.AddListener(OnSliderChanged);
        muteButton.onClick.AddListener(OnMuteClicked);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnSliderChanged);
        muteButton.onClick.RemoveListener(OnMuteClicked);
    }

    //Publics
    public void OnPointerUp(PointerEventData eventData)
    {
        if (playSampleOnRelease) SoundSystem.Instance.PlaySound(SfxSampleSoundId);
    }

    //Privates
    private void OnSliderChanged(float value)
    {
        PlayerPrefs.SetFloat(volumeKey, value / StepCount);
        SoundSystem.SetMuted(volumeKey, false);   //음소거 중에 슬라이더를 움직이면 소리를 다시 켠 것으로 본다
        SoundSystem.Instance.RefreshVolume(volumeKey);
        Refresh();
    }

    private void OnMuteClicked()
    {
        SoundSystem.SetMuted(volumeKey, !SoundSystem.IsMuted(volumeKey));
        SoundSystem.Instance.RefreshVolume(volumeKey);
        Refresh();
    }

    private void Refresh()
    {
        bool muted = SoundSystem.IsMuted(volumeKey);
        speakerIcon.sprite = muted ? speakerOffSprite : speakerOnSprite;
        fillImage.color = muted ? mutedFillColor : fillColor;
        nameText.color = muted ? mutedTextColor : textColor;
        percentText.color = muted ? mutedTextColor : textColor;
        percentText.SetText(muted ? "끔" : $"{Mathf.RoundToInt(slider.value) * 100 / StepCount}%");
    }
}
