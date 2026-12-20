using System;
using Steamworks;
using UnityEngine;

// Steam 스탯 · 위시리스트 (GameBootstrap 이 자기 오브젝트에 붙이고 ISteamStats 로 등록한다)
// 스탯 저장을 모아서 주기적으로 하므로 MonoBehaviour 다. SDK 초기화 · 콜백은 SteamManager(Steamworks.NET)가 맡는다.
public interface ISteamStats
{
    void AddStat(string apiName, int amount = 1);
    void SetStat(string apiName, int value);
    void StoreStats();

    // 타이틀에서 연결 상태 · 스탯 · 전체 집계를 로그로 확인한다
    void SteamCheck();
    void GlobalStatCheck();

    // 데모 마지막 세이브 포인트에서 최초 1회. 띄웠으면 true
    bool TryShowWishlistPopup(Action closeAction);
    void OpenWishlistPage();
}

public class SteamStats : MonoBehaviour, ISteamStats
{
    // StoreStats는 네트워크 호출이라 매 처치마다 부르면 안 된다. 변경분을 모아 주기적으로 반영한다
    private const float StoreInterval = 10.0f;

    private bool statsDirty;
    private float storeTimer;

    // RequestCurrentStats는 SDK 1.60부터 제거됐다.
    // Steam 클라이언트가 프로세스 시작 전에 스탯을 동기화해 주므로 Init 성공 시점부터 바로 읽고 쓸 수 있다
    private bool StatsReady => SteamManager.Initialized;

    private void Update()
    {
        if (!statsDirty)
            return;

        storeTimer += Time.unscaledDeltaTime;
        if (storeTimer >= StoreInterval)
            StoreStats();
    }

    // 누적 스탯을 amount만큼 증가시킨다 (서버 반영은 StoreStats에서 묶어서)
    public void AddStat(string apiName, int amount = 1)
    {
        if (!StatsReady)
            return;

        if (!SteamUserStats.GetStat(apiName, out int current))
        {
            Debug.LogWarning($"[Steam] 스탯을 찾을 수 없음: {apiName} (파트너 사이트 정의/Publish 확인)");
            return;
        }

        SteamUserStats.SetStat(apiName, current + amount);
        statsDirty = true;
    }

    // 값을 그대로 덮어쓴다. 여러 번 호출해도 결과가 같아야 하는 스탯(DEMO_CLEARED 등)에 사용
    public void SetStat(string apiName, int value)
    {
        if (!StatsReady)
            return;

        if (SteamUserStats.GetStat(apiName, out int current) && current == value)
            return;

        SteamUserStats.SetStat(apiName, value);
        statsDirty = true;
    }

    // 모아둔 변경분을 서버에 반영
    public void StoreStats()
    {
        storeTimer = 0f;

        if (!StatsReady || !statsDirty)
            return;

        statsDirty = false;
        SteamUserStats.StoreStats();
    }

    private void OnApplicationQuit()
    {
        StoreStats();
    }

    public void SteamCheck()
    {
        GameLog.Info($"[Steam] Initialized = {SteamManager.Initialized}");

        if (!SteamManager.Initialized)
            return;

        GameLog.Info($"[Steam] User = {SteamFriends.GetPersonaName()}, AppID = {SteamUtils.GetAppID()}, LoggedOn = {SteamUser.BLoggedOn()}");

        StatCheck();
    }

    private static readonly string[] StatApiNames =
    {
        ConstValues.StatKilledSun,
        ConstValues.StatKilledMoon,
        ConstValues.StatKilledTree,
        ConstValues.StatKilledBigCharge,
        ConstValues.StatKilledKnife,
        ConstValues.StatKilledGolem,
        ConstValues.StatKilledBomb,
        ConstValues.StatDemoCleared,
    };

    private CallResult<GlobalStatsReceived_t> globalStatsCallResult;

    // 전체 유저 집계값을 조회한다. 파트너 사이트에서 "집계(Aggregated)"를 켠 스탯만 값이 나온다
    public void GlobalStatCheck()
    {
        if (!StatsReady)
            return;

        if (globalStatsCallResult == null)
            globalStatsCallResult = CallResult<GlobalStatsReceived_t>.Create(OnGlobalStatsReceived);

        // 0 = 히스토리 없이 누적 합계만
        globalStatsCallResult.Set(SteamUserStats.RequestGlobalStats(0));
    }

    private void OnGlobalStatsReceived(GlobalStatsReceived_t callback, bool ioFailure)
    {
        if (ioFailure || callback.m_eResult != EResult.k_EResultOK)
        {
            Debug.LogWarning($"[Steam] 전역 집계 조회 실패: ioFailure={ioFailure}, result={callback.m_eResult}");
            return;
        }

        foreach (var apiName in StatApiNames)
        {
            if (SteamUserStats.GetGlobalStat(apiName, out long total))
                GameLog.Info($"[Steam][전역] {apiName} = {total}");
            else
                Debug.LogWarning($"[Steam][전역] {apiName} 조회 불가 — 집계(Aggregated) 미설정으로 보임");
        }
    }

    // 등록한 스탯 8종을 int/float 양쪽으로 조회해 어디서 어긋났는지 확인한다
    public void StatCheck()
    {
        foreach (var apiName in StatApiNames)
        {
            if (SteamUserStats.GetStat(apiName, out int intValue))
            {
                GameLog.Info($"[Steam] {apiName} = {intValue} (INT 정상)");
                continue;
            }

            // INT로 못 읽었는데 FLOAT로 읽히면 파트너 사이트에서 타입을 잘못 만든 것
            if (SteamUserStats.GetStat(apiName, out float floatValue))
            {
                Debug.LogError($"[Steam] {apiName} 은 FLOAT로 등록돼 있음 (값 {floatValue}). 파트너 사이트에서 Integer로 바꿔야 함");
                continue;
            }

            Debug.LogError($"[Steam] {apiName} 조회 실패 — 미등록이거나 게시(Publish) 누락, 또는 API Name 불일치");
        }
    }
    
    // 위시리스트 유도: 데모 마지막 구역의 세이브 포인트에서 최초 1회만 띄운다.
    // 팝업을 띄웠으면 true를 반환하며, closeAction은 예/아니오 어느 쪽이든 팝업이 닫힌 뒤 호출된다.
    // "예"를 누르면 스토어를 연다.
    public bool TryShowWishlistPopup(Action closeAction)
    {
        if (Services.Get<IPlayRecord>().HasSeen(EFirstGuide.Wishlist))
            return false;

        // 띄운 시점에 즉시 기록해 중복 노출을 막는다
        Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.Wishlist);
        Services.Get<ISaveService>().Save();

        Services.Get<IPopupService>().Select(Services.Get<ILocalization>().GetTalk(41004),
            () =>
            {
                OpenWishlistPage();
                closeAction?.Invoke();
            },
            () => closeAction?.Invoke());
        return true;
    }

    public void OpenWishlistPage()
    {
        if (SteamManager.Initialized && SteamUtils.IsOverlayEnabled())
        {
            SteamFriends.ActivateGameOverlayToStore(new AppId_t(ConstValues.AppId),
                EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            return;
        }

        // 오버레이 비활성 유저 / Steam 외 실행 폴백
        Application.OpenURL($"https://store.steampowered.com/app/{ConstValues.AppId}/");
    }
}
