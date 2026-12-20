// 에피소드 제목 (PopupCanvas 안, 입력은 막지 않는다)
// IPopupService.ShowEpisodeAsync 로 띄우고, 다 보여 주면 끝난다.
using Cysharp.Threading.Tasks;
using UnityEngine;

public class EpisodeTitleOverlay : MonoBehaviour
{
    [SerializeField] private UIEpisodeView episodeView;

    public UniTask ShowAsync(string episodeName)
    {
        gameObject.SetActive(true);
        episodeView.SetEpisode(new UIEpisodeModel { episodeName = episodeName });
        return episodeView.EpisodeProduct(() => Services.Get<ISoundPlayer>().Play(ConstValues.Upgrade));
    }
}
