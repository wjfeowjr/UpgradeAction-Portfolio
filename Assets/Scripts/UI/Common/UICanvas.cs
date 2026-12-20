// 씬에 두는 UI 캔버스 (UICanvas.prefab 의 루트)
// 시작할 때 인게임 HUD(UI_Interface) 를 만들고, 서비스 · 채널을 모아 HudPresenter 에 넘긴다.
// Screen Space - Camera 이고, 카메라를 비워 두면 UI 카메라(없으면 Main Camera)를 쓴다.
// IHud 로 등록한다 (연출 중 숨기기 · 지역 이름 · 대시 준비 표시 · 흰 섬광).

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.U2D;

[RequireComponent(typeof(Canvas))]
public class UICanvas : MonoBehaviour, IHud
{
    [Serializable]
    private struct CharacterSprite
    {
        public string characterId; // Player.json 의 id
        public Sprite sprite;
    }

    [SerializeField] private UI_Interface interfacePrefab;
    [SerializeField] private SpriteAtlas uiAtlas;
    [Tooltip("캐릭터별 자원 게이지 이미지")]
    [SerializeField] private CharacterSprite[] resourceGaugeSprites;

    private UI_Interface hud;
    private HudPresenter presenter;

    public UI_Interface Hud => hud;

    private void Awake()
    {
        var canvas = GetComponent<Canvas>();
        // 메인 카메라는 UI 레이어를 그리지 않으므로 팝업과 같은 UI 카메라(UICameraStack)로 그린다
        // (카메라가 비어 있는 동안 Canvas 는 renderMode 를 Overlay 로 알려 주므로 모드는 보지 않는다)
        if (!canvas.worldCamera)
        {
            var uiCamera = FindFirstObjectByType<UICameraStack>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera ? uiCamera.GetComponent<Camera>() : Camera.main;
        }

        Services.Register<IHud>(this);
    }

    private void Start()
    {
        if (!interfacePrefab)
        {
            Debug.LogError("[UICanvas] UI_Interface 프리팹이 연결되지 않았습니다.");
            return;
        }

        hud = Instantiate(interfacePrefab, transform, false);
        hud.name = interfacePrefab.name;

        presenter = new HudPresenter(hud, new HudContext
        {
            Party = Services.Get<IPlayerParty>(),
            Progression = Services.Get<ISkillProgression>(),
            Keys = Services.Get<IKeyBindingService>(),
            Combo = Services.Get<IComboCounter>(),
            Boss = Services.Get<IBossHealthEvents>(),
            Gold = Services.Get<IGoldEvents>(),
            Wallet = Services.Get<IWallet>(),
            Pickup = Services.Get<IPickupEvents>(),
            Place = Services.Get<IPlaceEvents>(),
            Sound = Services.Get<ISoundPlayer>(),
            Sprites = new UISpriteSource(uiAtlas),
            ResourceSprites = BuildResourceSprites(),
        });

        CreateDashReady();
        CreateFlash();
    }

    private void Update()
    {
        presenter?.Tick();
    }

    private void OnDestroy()
    {
        presenter?.Dispose();
        Services.Unregister<IHud>(this);
    }

    private IReadOnlyDictionary<string, Sprite> BuildResourceSprites()
    {
        var map = new Dictionary<string, Sprite>();
        if (resourceGaugeSprites == null)
            return map;

        foreach (var entry in resourceGaugeSprites)
        {
            if (!string.IsNullOrEmpty(entry.characterId) && entry.sprite)
                map[entry.characterId] = entry.sprite;
        }
        return map;
    }

    #region IHud (숨기기 · 지역 이름 · 대시 준비 표시 · 흰 섬광)

    [Header("대시 준비 표시 · 흰 섬광")]
    [SerializeField] private GameObject dashEffectPrefab;
    [SerializeField] private GameObject dashFramePrefab;
    [SerializeField] private FadeSystem flashPrefab;

    private SpawnedObject dashEffect;
    private GameObject dashFrame;
    private FadeSystem flash;

    UI_Interface IHud.View => hud;

    public void SetVisible(bool visible)
    {
        if (hud)
            hud.gameObject.SetActive(visible);
    }

    public void HidePlaceName()
    {
        if (hud)
            hud.PlaceNameView.HideImmediate();
    }

    public void ShowDashReady()
    {
        if (!dashEffect)
            return;

        dashEffect.Activate();
        dashEffect.gameObject.SetActive(true);
        dashFrame.SetActive(true);
    }

    public void HideDashFrame()
    {
        if (dashFrame)
            dashFrame.SetActive(false);
    }

    public async UniTask Flash(float start, float end, float duration, Color color)
    {
        if (!flash)
            return;

        flash.ColorInput(color);
        flash.gameObject.SetActive(true);
        flash.SetParameter(start, end, duration, true);
        await flash.Fade(true).SuppressCancellationThrow();
    }

    // 대시 스킬 칸 위에 반짝임과 테두리를 만들어 두고 숨긴다
    private void CreateDashReady()
    {
        if (!dashEffectPrefab || !dashFramePrefab)
            return;

        var position = hud.DashSkillPos;
        var effect = Instantiate(dashEffectPrefab, position, Quaternion.identity, transform);
        effect.name = dashEffectPrefab.name;
        dashEffect = effect.GetComponent<SpawnedObject>();
        if (!dashEffect)
            dashEffect = effect.AddComponent<SpawnedObject>();

        var data = Services.Get<GameTables>().GetSpawnedObject(dashEffectPrefab.name);
        if (data != null)
            dashEffect.Setup(data, 1f);
        effect.SetActive(false);

        dashFrame = Instantiate(dashFramePrefab, position, Quaternion.identity, transform);
        dashFrame.name = dashFramePrefab.name;
        dashFrame.SetActive(false);
    }

    // 맨 위에 그려지는 흰 화면 (InteractionObject)
    private void CreateFlash()
    {
        if (!flashPrefab)
            return;

        flash = Instantiate(flashPrefab, transform, false);
        flash.name = flashPrefab.name;
        flash.transform.localPosition = Vector3.zero;
        flash.transform.SetAsLastSibling();
        flash.gameObject.SetActive(false);
    }

    #endregion
}
