// 전투 씬의 HUD 에 바라는 것 (Battle 씬의 UICanvas 가 등록한다)
// 무엇을 언제 그릴지는 HudPresenter 가 이벤트를 받아 정한다.

using Cysharp.Threading.Tasks;
using UnityEngine;

public interface IHud
{
    // HUD 가 만들어지기 전에는 null
    UI_Interface View { get; }

    // 연출 중에는 숨긴다
    void SetVisible(bool visible);

    // 방 이동 중 지역 이름을 바로 지운다
    void HidePlaceName();

    // 피격 리액션 뒤 대시를 쓸 수 있으면 대시 칸을 반짝인다
    void ShowDashReady();
    void HideDashFrame();

    // 흰 화면 번쩍임 (InteractionObject)
    UniTask Flash(float start, float end, float duration, Color color);
}
