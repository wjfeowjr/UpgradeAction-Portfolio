// 씬이 바뀌어도 남는 팝업 캔버스
// 설정 · 선택 · 일시정지 · 캐릭터 창 · 상점 · 게임 오버 · 미니맵 · 빠른 이동 · 가이드 · 경고 문구와
// 연출 오버레이(보스 메시지 · 에피소드 제목)를
// 한 개씩 들고 있고, 맨 위에 화면 페이드가 있다.
// 캔버스는 전용 UI 카메라(UICameraStack)로 그려서 팝업 안의 파티클 이펙트도 보인다.
// 씬이 바뀌면 열려 있던 팝업을 모두 닫는다.
// GameBootstrap 이 Resources/UI/PopupCanvas 프리팹을 만들어 IPopupService · IScreenFader 로 등록한다.

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

public enum EPopupEffect
{
    AttributeUp,   // 특성을 배웠을 때
    AttributeDown, // 특성을 팔았을 때
}

public interface IPopupService
{
    // 팝업이 열려 있거나 이번 프레임에 닫혔다 (같은 키 입력이 아래 화면에서 또 처리되지 않게 한다)
    bool BlocksInput { get; }

    void OpenSetting(bool timeStop, Action onClosed);

    // 예 / 아니오. goods 가 있으면 비용을 함께 보여 준다 (구매 확인).
    void Select(string message, Action onYes, Action onNo, bool defaultYes = true, Sprite goods = null, int cost = 0);

    // 게임 중 메뉴
    void OpenPause();
    void OpenCharacter(IReadOnlyList<Player> party, Player current);

    // NPC 상점 (StoreItem.json 의 storeId)
    void OpenStore(string storeId, Action onClosed);

    // 게임 오버. 결정 키를 누르면 닫힌 뒤 replay 를 부른다.
    void OpenGameOver(Action onReplay);
    // 가이드. images 는 아틀라스의 스프라이트 이름
    void OpenGuide(string title, string message, IReadOnlyList<string> images, Action onClosed);
    void OpenMinimap(MinimapRequest request);
    // 세이브 포인트 · 포탈 빠른 이동. model 의 selectAction · closeAction 은 팝업이 닫힌 뒤에 불린다.
    void OpenFastTravel(PopupFastTravelModel model);
    // 잠시 떴다 사라지는 경고 문구 (입력을 막지 않는다). holdTime 은 보여 주는 시간
    void Warn(string message, float holdTime = 1.2f);
    // Warn 과 같고, 문구가 사라질 때까지 기다린다
    UniTask WarnAsync(string message, float holdTime = 1.2f);

    // 연출 오버레이 (입력을 막지 않는다). 보스 메시지는 보여 주는 동안 시간을 멈춘다.
    void ShowBossMessage(string bossName, EMonsterType monsterType);
    UniTask ShowEpisodeAsync(string episodeName);

    // 팝업 위의 연출 (position 은 팝업 캔버스 안 UI 의 위치)
    void PlayEffect(EPopupEffect effect, Vector3 position);
}

public class PopupCanvas : MonoBehaviour, IPopupService
{
    public const string ResourcePath = "UI/PopupCanvas";

    [SerializeField] private SettingPopup settingPopup;
    [SerializeField] private SelectPopup selectPopup;
    [SerializeField] private PausePopup pausePopup;
    [SerializeField] private CharacterPopup characterPopup;
    [SerializeField] private StorePopup storePopup;
    [SerializeField] private GameOverPopup gameOverPopup;
    [SerializeField] private MinimapPopup minimapPopup;
    [SerializeField] private FastTravelPopup fastTravelPopup;
    [SerializeField] private GuidePopup guidePopup;
    [SerializeField] private WarningPopup warningPopup;
    [SerializeField] private BossMessageOverlay bossMessage;
    [SerializeField] private EpisodeTitleOverlay episodeTitle;
    [SerializeField] private ScreenFader fader;

    [Header("연출")]
    [SerializeField] private Transform effectRoot;
    [SerializeField] private GameObject attributeUpEffect;
    [SerializeField] private GameObject attributeDownEffect;

    [Tooltip("스킬 아이콘 · 캐릭터 얼굴을 찾는 아틀라스")]
    [SerializeField] private SpriteAtlas uiAtlas;

    private PopupBase[] popups;
    private UISpriteSource sprites;
    private readonly Dictionary<EPopupEffect, GameObject> effects = new Dictionary<EPopupEffect, GameObject>();
    private int closedFrame = -1;

    public IScreenFader Fader => fader;

    public bool BlocksInput => IsAnyOpen || Time.frameCount == closedFrame;

    private bool IsAnyOpen
    {
        get
        {
            foreach (var popup in popups)
            {
                if (popup && popup.gameObject.activeSelf)
                    return true;
            }
            return false;
        }
    }

    private void Awake()
    {
        popups = new PopupBase[] { settingPopup, selectPopup, pausePopup, characterPopup, storePopup,
            gameOverPopup, minimapPopup, fastTravelPopup, guidePopup };
        sprites = new UISpriteSource(uiAtlas);
        SceneManager.sceneLoaded += CloseAll;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= CloseAll;
    }

    public void OpenSetting(bool timeStop, Action onClosed)
    {
        settingPopup.Open(timeStop, () => Closed(onClosed));
    }

    public void Select(string message, Action onYes, Action onNo, bool defaultYes = true, Sprite goods = null, int cost = 0)
    {
        selectPopup.Open(message, () => Closed(onYes), () => Closed(onNo), defaultYes, goods, cost);
    }

    public void OpenPause()
    {
        // 일시정지 위에 설정을 연다. 시간은 일시정지가 이미 멈춰 두었다.
        // 마을(스테이지)이 없어 마을로 돌아가기는 숨긴다.
        pausePopup.Open(
            onSetting: () => settingPopup.Open(timeStop: false, pausePopup.SettingClosed),
            onReturnToVillage: null,
            onReturnToTitle: () => ReturnToTitle().Forget());
    }

    public void OpenCharacter(IReadOnlyList<Player> party, Player current)
    {
        characterPopup.Open(party, current, sprites, () => Closed(null));
    }

    public void OpenStore(string storeId, Action onClosed)
    {
        storePopup.Open(storeId, sprites, () => Closed(onClosed));
    }

    public void ShowBossMessage(string bossName, EMonsterType monsterType) => bossMessage.Show(bossName, monsterType);

    public UniTask ShowEpisodeAsync(string episodeName) => episodeTitle.ShowAsync(episodeName);

    public void OpenGameOver(Action onReplay)
    {
        gameOverPopup.Open(() => Closed(onReplay));
    }

    public void OpenGuide(string title, string message, IReadOnlyList<string> images, Action onClosed)
    {
        guidePopup.Open(title, message, images, () => Closed(onClosed));
    }

    public void OpenMinimap(MinimapRequest request)
    {
        var onClosed = request.closed;
        request.closed = () => Closed(onClosed);
        minimapPopup.Open(request);
    }

    public void OpenFastTravel(PopupFastTravelModel model)
    {
        var onSelect = model.selectAction;
        var onCancel = model.closeAction;
        model.selectAction = index => Closed(() => onSelect?.Invoke(index));
        model.closeAction = () => Closed(onCancel);
        fastTravelPopup.Open(model);
    }

    public void Warn(string message, float holdTime = 1.2f)
    {
        warningPopup.Show(message, holdTime);
    }

    // 열고 닫는 연출이 0.3초씩이라 유지 시간에 0.6초를 더해 기다린다
    public async UniTask WarnAsync(string message, float holdTime = 1.2f)
    {
        Warn(message, holdTime);
        await Wait.Unscaled(holdTime + 0.6f, destroyCancellationToken);
    }

    // 연출마다 한 개를 두고 다시 튼다 (연달아 사고팔면 마지막 위치에서 다시 시작)
    public void PlayEffect(EPopupEffect effect, Vector3 position)
    {
        if (!effects.TryGetValue(effect, out var instance) || !instance)
        {
            var prefab = effect == EPopupEffect.AttributeUp ? attributeUpEffect : attributeDownEffect;
            if (!prefab)
                return;

            instance = Instantiate(prefab, effectRoot);
            effects[effect] = instance;
        }

        instance.transform.position = position;
        instance.SetActive(true);
        foreach (var particle in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            particle.Clear(true);
            particle.Play(true);
        }
    }

    private static async UniTaskVoid ReturnToTitle()
    {
        await Services.Get<ISceneLoader>().LoadAsync(SceneNames.Title);
    }

    private void Closed(Action callback)
    {
        closedFrame = Time.frameCount;
        callback?.Invoke();
    }

    // 씬을 떠날 때 열려 있던 팝업 (메인 메뉴로 가는 일시정지 등)
    private void CloseAll(Scene scene, LoadSceneMode mode)
    {
        foreach (var popup in popups)
        {
            if (popup)
                popup.gameObject.SetActive(false);
        }
        warningPopup.gameObject.SetActive(false);

        // 타이틀로 갈 때 덮은 검은 화면을 걷는다 (새 씬은 자기 페이드로 들어온다)
        fader.FadeAsync(1f, 0f, 0f).Forget();
    }
}
