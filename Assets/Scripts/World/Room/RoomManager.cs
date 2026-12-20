using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;

public class RoomManager : MonoBehaviour, IRoomWorld
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;

    [SerializeField] private Camera mainCamera;
    [SerializeField] private FollowCamera mainCameraFollow;
    [SerializeField] private SpriteRenderer bgSprite;
    [SerializeField] private GameObject bgDeco;
    [SerializeField] private TotalRoom totalRoom;
    [SerializeField] private Transform minimapCamera;
    [SerializeField] private SpriteAtlas bgAtlas;
    [SerializeField] private SpriteAtlas uiAtlas;

    private UISpriteSource sprites;

    private CancellationTokenSource dieCancellation;

    public Camera MainCamera => mainCamera;
    public FollowCamera FollowCamera => mainCameraFollow;
    public Transform MinimapCamera => minimapCamera;

    public Sprite GetSprite(string spriteName) => (sprites ??= new UISpriteSource(bgAtlas, uiAtlas)).Get(spriteName);

    private Room CurrentRoom => navigator?.Current;

    // TotalRoom의 방 정렬 순서 (방 기록 정렬 기준으로 사용)
    public Room[] RoomArray => totalRoom ? totalRoom.RoomArray : null;

    // 팝업(PopupCanvas)이 열려 있거나 이번 프레임에 닫혔다
    private bool BlocksInput => Popups.BlocksInput;

    private RoomNavigator navigator;
    private IPopupService popups;
    private IPopupService Popups => popups ??= Services.Get<IPopupService>();

    private void Awake()
    {
        // 타이틀을 거치지 않고 전투 씬을 열면 타이틀로 보낸다
        if (!Services.Get<IGameSession>().Started)
        {
            SceneManager.LoadScene(ConstValues.TitleScene);
            return;
        }

        Services.Register<IRoomWorld>(this);

        // 방 이동
        navigator = new RoomNavigator(Services.Get<IScreenFader>(), Services.Get<IRoomProgress>(), id => totalRoom.TargetRoom(id));
        Services.Register<IRoomNavigator>(navigator);

        // 설정에서 언어 · 키를 바꾸면 방의 글자를 다시 쓴다
        Services.Get<ILocalization>().LanguageChanged += LanguageSetting;
        Services.Get<IKeyBindingService>().BindingsChanged += KeyboardSetting;
    }

    private void OnDestroy()
    {
        Services.Unregister<IRoomWorld>(this);
        if (navigator != null)
            Services.Unregister<IRoomNavigator>(navigator);

        if (Services.TryGet<ILocalization>(out var localization))
            localization.LanguageChanged -= LanguageSetting;
        if (Services.TryGet<IKeyBindingService>(out var keyBindings))
            keyBindings.BindingsChanged -= KeyboardSetting;
    }

    private void Start() => StartAsync().Forget();

    private async UniTaskVoid StartAsync()
    {
        var players = Services.Get<IPlayerPool>();
        players.ResetForRun();
        players.RefillPotions();
        players.BuildParty();
        players.ClearIgnorePlatforms();

        foreach (var room in totalRoom.RoomArray)
        {
            room.AddRoomData();
            room.EntranceSetting();
            room.InfoSetting();
            room.SetupMonsters();
            room.BossPosSetting();
            room.ObjectActive(false);
            room.SetMinimapObject();
        }
        // 방 기록을 배치 순서대로 정렬
        var roomProgress = Services.Get<IRoomProgress>();
        roomProgress.Sort(System.Linq.Enumerable.Select(totalRoom.RoomArray, room => room.name));
        
        SetPlaceName();
        ShowPlaceName();

        if (string.IsNullOrEmpty(roomProgress.SavePoint))
        {
            navigator.SetCurrent(totalRoom.RoomArray[0]);
            CurrentRoom.FirstStart();
        }
        else
        {
            var savePointName = roomProgress.SavePoint;
            foreach (var room in totalRoom.RoomArray)
            {
                if (room.name != savePointName)
                    continue;
                
                navigator.SetCurrent(room);
                CurrentRoom.SaveStart();
                break;
            }
        }

        // 세팅
        GameOverCycle().Forget();

        // 씬 불러오기의 페이드 인과 겹쳐도 끝까지 기다린다
        await Services.Get<IScreenFader>().FadeAsync(1f, 0f, 0.75f);
        
        Services.Get<IGameSession>().InGame = true;
    }
    
    protected virtual void Update()
    {
        if (Production.ControlEnabled && !Production.BossMessageShowing)
        {
            if (!BlocksInput)
            {
                if (KeyInput.Down(InputNames.MiniMap))
                    SpawnMinimap();

                if (KeyInput.Down(InputNames.CharacterInfo))
                    SpawnCharacterPopup();
            
                if (KeyInput.Down(InputNames.Pause))
                    SpawnPausePopup();
            }
        }
    }

    // 세이브 포인트가 활성화된 방을 RoomArray(idx) 순서대로 반환 (패스트 트래블용)
    public List<Room> GetSavePointRooms()
    {
        var list = new List<Room>();
        foreach (var room in totalRoom.RoomArray)
        {
            if (room.SavePointCheck && room.SaveObject)
                list.Add(room);
        }
        return list;
    }

    // 포탈이 발견(portalCheck)된 방을 RoomArray(idx) 순서대로 반환 (포탈 이동용)
    public List<Room> GetPortalRooms()
    {
        var list = new List<Room>();
        foreach (var room in totalRoom.RoomArray)
        {
            if (room.PortalCheck && room.PortalObject)
                list.Add(room);
        }
        return list;
    }

    public void ReviveAllMonsters()
    {
        foreach (var room in totalRoom.RoomArray)
            room.AllMonsterArrive();
    }

    public void SetBackground(string spriteName, bool showDeco)
    {
        bgSprite.sprite = GetSprite(spriteName);
        bgDeco.SetActive(showDeco);
    }

    public void SnapCamera()
    {
        mainCameraFollow.SetPos(CurPlayer.CenterPos.position);
    }

    private void SpawnPausePopup()
    {
        Popups.OpenPause();
    }

    private void LanguageSetting()
    {
        foreach (var room in totalRoom.RoomArray)
            room.RefreshTalk();
        
        SetPlaceName();
    }

    private void KeyboardSetting()
    {
        foreach (var room in totalRoom.RoomArray)
            room.RefreshKey();
    }

    // 미니맵 카메라가 움직일 수 있는 범위
    private static readonly Rect MinimapLimits = Rect.MinMaxRect(-350f, -100f, 350f, 100f);

    private void SpawnMinimap()
    {
        var playerPos = CurPlayer.CenterPos.position;
        var minimapCamera = MinimapCamera;
        minimapCamera.position = new Vector3(playerPos.x, playerPos.y, minimapCamera.position.z);

        Popups.OpenMinimap(new MinimapRequest
        {
            camera = minimapCamera,
            limits = MinimapLimits,
            check = SpawnCheckMark,
        });
    }

    private void SpawnCharacterPopup()
    {
        var party = Services.Get<IPlayerParty>();
        Popups.OpenCharacter(party.Order, party.Current);
    }

    private void SpawnCheckMark()
    {
        totalRoom.SpawnChecker();
    }

    private async UniTaskVoid GameOverCycle()
    {
        await UniTask.WaitUntil(() => Services.Get<IGameSession>().InGame && CurPlayer.IsDie, cancellationToken: destroyCancellationToken);
        Production.ControlEnabled = false;
        dieCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        if (!await Wait.Seconds(1.0f, dieCancellation.Token))
            return;

        SpawnGameOver();
    }

    private void SpawnGameOver()
    {
        Services.Get<IBgmPlayer>().Stop();
        Services.Get<ISoundPlayer>().Play(ConstValues.Lose);
        Popups.OpenGameOver(Replay);
    }

    // 게임 오버 팝업이 닫힌 뒤: 엘리베이터 · 포션을 되돌리고 전투 씬을 다시 연다
    private static void Replay()
    {
        Services.Get<IRoomProgress>().ResetElevators();
        Services.Get<IPlayerPool>().RefillPotions();
        Services.Get<IGameSession>().Restart();
    }

    private void SetPlaceName()
    {
        totalRoom.SetPlaceName();
    }

    public void ShowPlaceName()
    {
        totalRoom.ActivePlaceName();
    }
}
