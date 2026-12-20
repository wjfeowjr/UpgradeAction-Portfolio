// 볼륨 설정 항목 (0 ~ 100 숫자와 슬라이더)

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VolumeFrame : OptionFrame
{
    [SerializeField] private TMP_Text volumeValue;
    [SerializeField] private Slider volumeSlider;

    public void SetData(float volume)
    {
        volumeValue.text = Mathf.RoundToInt(volume * 100).ToString();
        volumeSlider.value = volume;
    }
}
