// 한 판의 시작 · 재시작 · 끝
// 타이틀에서 슬롯을 고르면 세이브를 읽고(없으면 새 게임) 플레이어를 만든 뒤 전투 씬을 연다.
// 씬을 떠날 때 시간 정지 요청을 비우고, 타이틀로 가면 플레이어 · 월드 풀을 비운다.

using Cysharp.Threading.Tasks;

public interface IGameSession
{
    // 전투 씬의 방 준비가 끝나 판이 진행 중이다 (RoomManager 가 켜고, 타이틀 · 타이틀 복귀가 끈다)
    bool InGame { get; set; }

    int Slot { get; }

    // 타이틀에서 한 판을 시작했는지 (전투 씬을 바로 열면 false)
    bool Started { get; }

    // 타이틀에서 슬롯을 골랐을 때
    void Start(int slot);

    // 게임오버 뒤 전투 씬을 다시 연다
    void Restart();
}

public class GameSession : IGameSession
{
    private readonly ISaveService saveService;
    private readonly ISceneLoader sceneLoader;
    private readonly IGameFlow flow;

    public bool InGame { get; set; }
    public int Slot { get; private set; }
    public bool Started { get; private set; }

    public GameSession(ISaveService saveService, ISceneLoader sceneLoader, IGameFlow flow)
    {
        this.saveService = saveService;
        this.sceneLoader = sceneLoader;
        this.flow = flow;
        sceneLoader.Unloading += OnSceneUnloading;
    }

    public void Start(int slot)
    {
        Slot = slot;
        Started = true;
        Services.Get<IProductionFlow>().ControlEnabled = true;

        var players = Services.Get<IPlayerPool>();
        players.Create();
        Load();
        players.RefillPotions();

        Services.Get<ISoundPlayer>().Play(ConstValues.Upgrade, ignoreRepeatLimit: true);
        sceneLoader.LoadAsync(SceneNames.Battle).Forget();
    }

    public void Restart()
    {
        sceneLoader.LoadAsync(SceneNames.Battle).Forget();
    }

    // 불러오기 · 새 게임 모두 각 참여자(OnLoaded · OnNewGame)가 자기 섹션을 채운다
    private void Load()
    {
        if (saveService.HasSave(Slot))
        {
            // 원본과 .bak 모두 읽지 못했다. 새 게임으로 덮어쓰지 않는다.
            if (!saveService.Load(Slot))
                throw new System.InvalidOperationException($"[GameSession] {Slot}번 세이브를 읽지 못했습니다.");
        }
        else
        {
            saveService.NewGame(Slot);
        }
    }

    // SceneLoader 가 화면을 어둡게 한 뒤, 씬을 불러오기 전에 부른다
    private void OnSceneUnloading(string nextScene)
    {
        // 정지를 요청한 팝업들은 씬과 함께 사라진다. 요청이 남아 있으면 새 씬이 멈춘 채로 시작한다
        if (flow is GameFlow gameFlow)
            gameFlow.ClearAll();

        if (nextScene != SceneNames.Title)
            return;

        // 타이틀로 돌아가면 플레이어 · 월드 오브젝트 · 월드 UI 를 비운다 (다시 시작할 때 새로 만든다)
        InGame = false;
        Services.Get<IPlayerPool>().Clear();
        if (Services.Get<IObjectPool>() is ObjectPool worldPool)
            worldPool.Clear();
        if (Services.Get<IWorldUIPool>() is WorldUIPool worldUIPool)
            worldUIPool.Clear();
    }
}
