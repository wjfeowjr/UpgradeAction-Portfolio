# Damn Adventure — 코드 포트폴리오

세 캐릭터를 바꿔 가며 싸우는 2D 액션 RPG입니다. 이 저장소에는 코드(`Assets/Scripts`, `Assets/Editor`)만 담았습니다.

| | |
|---|---|
| 엔진 | Unity 6 (6000.3), URP 2D |
| 언어 | C# |
| 주요 라이브러리 | UniTask, DOTween, Input System, TextMeshPro |
| 코드 규모 | C# 파일 397개, 약 41,000줄 (Steamworks.NET 제외) |

```
Assets/Scripts
├─ Core/        부트스트랩 · 서비스 레지스트리 · 데이터 테이블 · 세이브 · 씬 전환 · 입력 · 설정
├─ Character/   Character 와 Player / Monster / Npc, 파츠 · 스킬 · 패턴 · 패시브
├─ Combat/      히트박스 · 판정 · 투사체 · 생성
├─ Progression/ 골드 · 아이템 · 스킬 성장 · 유물 · 파티 · 방 진행 (세이브 참여자)
├─ World/       방 · 방 연출 · 맵 오브젝트 · 카메라
├─ UI/          HUD(MVP) · 팝업 · 상호작용 UI
└─ Audio/       배경음 · 효과음
```

## 목차

- [SOLID 원칙 적용](#solid-원칙-적용)
  - [SRP — 단일 책임](#srp--단일-책임)
  - [OCP — 개방 · 폐쇄](#ocp--개방--폐쇄)
  - [LSP — 리스코프 치환](#lsp--리스코프-치환)
  - [ISP — 인터페이스 분리](#isp--인터페이스-분리)
  - [DIP — 의존성 역전](#dip--의존성-역전)
- [사용한 디자인 패턴](#사용한-디자인-패턴)
- [유니티 구동 순서에 따른 설계](#유니티-구동-순서에-따른-설계)
- [데이터 불러오는 방식](#데이터-불러오는-방식)

---

## SOLID 원칙 적용

### SRP — 단일 책임

상태마다 주인을 따로 둡니다. 입력 · 세이브 · 진행도 · 풀 · UI · 텍스트는 각각의 서비스가 맡고, 각 서비스는 자기 필드를 직접 가집니다. 전역 관리자 클래스와 싱글턴은 쓰지 않습니다.

전투 판정을 예로 들면, 맞는 순간의 일을 세 클래스로 나눕니다.

| 클래스 | 맡는 일 |
|---|---|
| `Attack` | 히트박스. 콜라이더를 켜고 끄는 시점, 같은 대상 중복 타격 방지 |
| `HitResolver` | 맞았을 때의 규칙. 진영 · 무적 · 반격 · 피해 · 디버프 · 리액션 |
| `CombatSpawner` | 테이블을 읽어 이펙트 · 히트박스 · 투사체를 만든다 |

```csharp
// Combat/HitResolver.cs
public void Resolve(Attack attack, Collider2D col)
{
    var info = attack.Info;
    var caster = attack.Caster;

    if (info.destroyProjectile && TryDestroyProjectile(caster, col))
        return;

    var target = col.GetComponent<Character>();
    if (!target)
        return;

    if (!IsEnemy(caster, target))
        return;
    ...
    if (TryCounter(attack, target))
        return;

    bool critical = RollCritical(caster, info);
    int damage = ApplyDamage(caster, info, target, critical, isTrapAttack);
    ...
}
```

세이브도 같은 원칙입니다. 세이브 파일을 한 곳에서 채우지 않고, 상태를 가진 시스템이 각자 자기 구역만 읽고 씁니다.

```csharp
// Core/Save/ISaveParticipant.cs
// 각 시스템은 SaveData 에서 자기 섹션만 다룬다. 다른 시스템의 섹션을 건드리지 않는다.
public interface ISaveParticipant
{
    void OnNewGame(SaveData data);   // 새 게임: 자기 섹션을 기본값으로
    void OnLoaded(SaveData data);    // 로드 직후: 자기 섹션을 읽어 런타임 상태를 만든다
    void OnSaving(SaveData data);    // 저장 직전: 런타임 상태를 자기 섹션에 기록한다
}
```

참여자: `Wallet`, `ItemInventory`, `NpcProgress`, `SkillProgression`, `RelicInventory`, `EquipmentInventory`, `PartyRoster`, `RoomProgress`, `PlayRecord`, `PotionUpgrade`

---

### OCP — 개방 · 폐쇄

기능을 추가할 때 기존 코드를 고치지 않고 **클래스 하나와 등록 한 줄**만 더합니다.
같은 구조를 세 곳에 씁니다.

| 확장 지점 | 등록 위치 | 구현 수 |
|---|---|---|
| 캐릭터 패시브 (`PlayerPassiveBase`) | `PassiveRegistry` | 3 |
| 방 연출 (`IRoomProduction`) | `RoomProductions` | 12 |
| 대화 끝 이벤트 (`IDialogueEvent`) | `GameBootstrap` → `DialogueEventRunner` | 2 |

패시브마다 파일 하나이고, `Player` 는 훅을 부르기만 합니다. 패시브를 더해도 `Player` 는 고치지 않습니다.

```csharp
// Character/Player/Passive/PassiveRegistry.cs
// 패시브를 추가할 때는 파일 하나와 여기 한 줄이면 된다.
static PassiveRegistry()
{
    Register(new FuryPassive());
    Register(new SmileShotPassive());
    Register(new IronManPassive());
}
```

```csharp
// Character/Player/Passive/FuryPassive.cs — 필요한 훅만 override 한다
public class FuryPassive : PlayerPassiveBase
{
    public const string PassiveId = "Fury";
    private const string ExplosionId = "Berserker_FuryExplosion";

    public override string Id => PassiveId;

    public override void OnGainResource(IPassiveHost host)
    {
        if (host.Resource < host.MaxResource)
            return;

        host.SpawnAttackAtCenter(ExplosionId);
        var data = host.GetPassiveData(Id);
        host.AddBuff(data.buffId, data.buffValue, data.buffTime, 0);
        host.Resource = 0;
    }
}
```

방 연출은 `Rooms.json` 의 트리거 번호로 찾습니다.

```csharp
// World/Room/Productions/IRoomProduction.cs
private static readonly Dictionary<int, Func<IRoomProduction>> table = new()
{
    { 1, () => new OpeningProduction() },
    { 4, () => new ArenaProduction() },
    { 5, () => new TreantBattleProduction() },
    { 6, () => new SunBattleProduction() },
    ...
    { 13, () => new BossRoomProduction(ConstValues.Golem, EMonsterType.MiniBoss) },
};
```

---

### LSP — 리스코프 치환

부모 타입으로 다루는 쪽이 자식 타입을 몰라도 되도록, 자식은 부모가 정한 약속만 채웁니다.

**스킬 · 몬스터 패턴:** 플레이어 스킬 15개와 몬스터 패턴 12개는 모두 같은 약속을 따릅니다.
"끝까지 실행했으면 `true`, 끊겼으면 `false`" 입니다. 쿨타임 · 아머 · 끝난 뒤 복구는 실행하는 쪽(`Player`, `Monster`)이 맡으므로,
어느 스킬이든 같은 코드로 실행하고 같은 방식으로 정리됩니다.

```csharp
// Character/Player/Skills/PlayerSkill.cs
public abstract class PlayerSkill
{
    public abstract string Id { get; }

    // 끝까지 실행했으면 true, 취소됐으면 false
    public abstract UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct);

    // 취소됐을 때 정리
    public virtual void OnCanceled(IPlayerSkillHost host) { }
}
```

**캐릭터:** `Player` · `Monster` · `Npc` 는 모두 `Character` 를 상속합니다.
방 연출은 NPC 를 `Character` 로 다뤄 띄우기(`Airborne`) · 이동(`EpisodeMove`) 같은 동작을 플레이어 · 몬스터와 같은 코드로 씁니다.

---

### ISP — 인터페이스 분리

큰 클래스를 통째로 넘기지 않고, 받는 쪽이 쓰는 동작만 모은 인터페이스를 넘깁니다.

| 인터페이스 | 구현 | 받는 쪽 |
|---|---|---|
| `IPassiveHost` | `Player` | 패시브 |
| `IPlayerSkillHost` | `Player` | 스킬 |
| `IMonsterPatternHost` | `Monster` | 몬스터 패턴 |
| `IMonsterEvents` 등 이벤트 인터페이스 | 각 채널 | 이벤트를 구독만 하는 쪽 |

`Player` 는 `IPassiveHost` 를 **명시적으로** 구현합니다. 패시브 전용 동작이 `Player` 의 공개 API 에 섞이지 않습니다.

```csharp
// Character/Player/Passive/IPassiveHost.cs
public interface IPassiveHost
{
    int Resource { get; set; }
    int MaxResource { get; }
    bool IsActive { get; }
    PassiveData GetPassiveData(string passiveId);
    void AddBuff(string buffId, int buffValue, float buffTime, int buffCount);
    void AddShield(string sourceId, int amount, float duration);
    void SpawnAttackAtCenter(string attackId);
    ...
}

// Character/Player/Player.cs
int IPassiveHost.MaxResource => resource.Max;
PassiveData IPassiveHost.GetPassiveData(string passiveId) => tables.GetPassive(passiveId);
void IPassiveHost.SpawnAttackAtCenter(string attackId) => SpawnAttack(attackId, centerPos);
```

이벤트 채널은 알리는 쪽과 듣는 쪽이 보는 타입이 다릅니다. 듣는 쪽은 이벤트만 있는 인터페이스를 받아서 알림을 보낼 수 없습니다.

```csharp
// Core/Channels/MonsterChannel.cs
public interface IMonsterEvents
{
    event Action<Monster, int, Vector2> Died;   // 듣는 쪽 (재화 · 아레나 · 퀘스트)
}

public class MonsterChannel : IMonsterEvents
{
    public event Action<Monster, int, Vector2> Died;
    public void RaiseDied(Monster monster, int gold, Vector2 position) => Died?.Invoke(monster, gold, position);  // 알리는 쪽 (Monster)
}
```

---

### DIP — 의존성 역전

일반 C# 클래스는 생성자로 인터페이스를 받습니다. 구체 타입을 고르고 조립하는 곳은 `GameBootstrap` 한 곳입니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
var storage = new JsonFileSaveStorage(Path.Combine(Application.persistentDataPath, SaveConst.FolderName));
var naming = new SaveSlotNaming(BuildFlavor.IsEditor, BuildFlavor.IsDemo);
var migrator = new SaveMigrator(SaveConst.CurrentVersion, Array.Empty<ISaveMigration>());
Services.Register<ISaveService>(new SaveService(storage, naming, migrator));

wallet = new Wallet(Services.Get<GoldChannel>(), Services.Get<IMonsterEvents>());
Services.Register<IWallet>(wallet);
Services.Get<ISaveService>().Register(wallet);
```

`SaveService` 는 파일 시스템을 모릅니다. 저장 방식은 `ISaveStorage` 뒤에 있습니다.

```csharp
// Core/Save/ISaveStorage.cs
public interface ISaveStorage
{
    bool Exists(string name);
    void Write<T>(string name, T data);
    bool TryRead<T>(string name, out T data);
    void Delete(string name);
    void Copy(string srcName, string dstName);
}
```

전투 판정(`HitResolver`)도 카메라 · 콤보를 구체 클래스가 아닌 `ICameraShaker`, `IComboRecorder` 로 받습니다.

---

## 사용한 디자인 패턴

| 패턴 | 적용 위치 |
|---|---|
| [Composition Root + Service Locator](#composition-root--service-locator) | `GameBootstrap`, `Services` |
| [Object Pool](#object-pool) | `ObjectPool`, `WorldUIPool` |
| [MVP](#mvp) | `HudPresenter` → 영역별 Presenter / `UI*View` |
| [Observer](#observer) | `Core/Channels`, C# event |
| [Strategy](#strategy) | `PlayerSkill`, `MonsterPattern`, `IRoomProduction`, `IDialogueEvent` |
| [Template Method](#template-method) | `Monster.CreatePatterns`, `Player.CreateSkills`, `PlayerPassiveBase` |
| [Facade](#facade) | `ISaveService`, `Room.Stage` |

### Composition Root + Service Locator

`GameBootstrap` 은 첫 씬이 로드되기 전에 스스로 만들어져 서비스를 조립합니다. 씬에 배치할 필요가 없습니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Initialize()
{
    Services.Clear();   // 도메인 리로드를 끈 경우 이전 플레이의 등록이 남아 있다

    var go = new GameObject(nameof(GameBootstrap));
    DontDestroyOnLoad(go);
    go.AddComponent<GameBootstrap>().Compose();
}
```

`Services` 는 타입 → 인스턴스 사전입니다(51줄). 쓰는 규칙은 둘입니다.

- **일반 C# 클래스**는 생성자로 받습니다. `Services` 를 직접 부르지 않습니다.
- **Unity 가 만드는 오브젝트**(씬 · 프리팹의 MonoBehaviour)는 생성자를 쓸 수 없어 `Services` 에서 꺼냅니다.
  씬에 딸린 서비스는 `Awake` 에서 등록하고 `OnDestroy` 에서 해제합니다.

```csharp
// UI/Common/UICanvas.cs (Battle 씬의 HUD)
private void Awake()     { ... Services.Register<IHud>(this); }
private void OnDestroy() { ... Services.Unregister<IHud>(this); }

// Core/Services/Services.cs — 그사이 다른 것이 등록됐으면 지우지 않는다
public static void Unregister<T>(T service) where T : class
{
    if (registry.TryGetValue(typeof(T), out object found) && ReferenceEquals(found, service))
        registry.Remove(typeof(T));
}
```

### Object Pool

이펙트 · 투사체 · 캐릭터는 `IObjectPool` 로, HP 바 · 말풍선 · 상호작용 UI 는 `IWorldUIPool` 로 꺼냅니다.
풀에 넣을 프리팹 목록은 에디터에서 ScriptableObject(`PoolPrefabCatalog`)에 미리 모아 둡니다.

```csharp
// Core/Pool/ObjectPool.cs
public GameObject Spawn(string id, Vector3 position)
{
    var go = FindInactive(id) ?? Create(id);
    if (!go)
        return null;

    go.transform.position = position;
    go.SetActive(true);
    ResetParticles(go);
    return go;
}
```

### MVP

HUD 는 View(`MonoBehaviour`, 그리기만 함)와 Presenter(일반 클래스, 이벤트를 듣고 View 를 고침)로 나눕니다.
`HudPresenter` 는 영역별 Presenter 6개를 만들고 정리만 합니다. 다시 그리라고 부르는 `Refresh*` 호출이 없습니다.

```csharp
// UI/Hud/ComboPresenter.cs
public class ComboPresenter : IDisposable
{
    private readonly UIComboView view;
    private readonly IComboCounter combo;

    public ComboPresenter(UIComboView view, IComboCounter combo)
    {
        this.view = view;
        this.combo = combo;

        view.Hide();
        combo.Increased += view.Show;
    }

    public void Dispose() => combo.Increased -= view.Show;
}
```

### Observer

몬스터 사망 · 골드 · 획득 · 지역 이동 · 보스 체력은 채널로 알립니다. 알리는 쪽은 누가 듣는지 모릅니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs — 알리는 쪽은 구체 타입을, 받는 쪽은 인터페이스를 쓴다
RegisterChannel<GoldChannel, IGoldEvents>(new GoldChannel());
RegisterChannel<MonsterChannel, IMonsterEvents>(new MonsterChannel());
RegisterChannel<BossHealthChannel, IBossHealthEvents>(new BossHealthChannel());

// Progression/Wallet.cs — 몬스터를 처치하면 골드를 얻는다
public Wallet(GoldChannel channel, IMonsterEvents monsters)
{
    this.channel = channel;
    this.monsters = monsters;
    monsters.Died += OnMonsterDied;
}
```

### Strategy

바뀌는 동작을 객체로 빼고, 실행하는 쪽은 공통 타입으로만 다룹니다.

| 공통 타입 | 구현 | 실행하는 쪽 |
|---|---|---|
| `PlayerSkill` | 15 | `Player` (쿨타임 · 아머 · 복구) |
| `MonsterPattern` | 12 | `Monster` + `MonsterPatternBook` (패턴 선택 · 쿨타임) |
| `IRoomProduction` | 12 | `Room` (트리거 번호로 선택) |
| `IDialogueEvent` | 2 | `DialogueEventRunner` (대사의 `endEvent` 로 선택) |

### Template Method

부모가 흐름을 정하고, 자식은 빈칸만 채웁니다.
`Monster` 는 생명주기 · AI · 피격을 모두 처리하고, 몬스터 종류마다 다른 것은 패턴 목록뿐입니다.

```csharp
// Character/Monster/Monster.cs
protected abstract MonsterPattern[] CreatePatterns();

protected override void Awake()
{
    base.Awake();
    ...
    profile = Services.Get<MonsterProfiles>().Get(MonsterId);   // 수치는 Monster.json
    patternBook.Init(profile);
    patterns = CreatePatterns() ?? Array.Empty<MonsterPattern>();
}

// Character/Monster/Normal/Monster_Bat.cs — 몬스터 하나 = 패턴 목록
protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
{
    new AimedMissilePattern(attackPos, 0.7f, 0.6f),
};
```

`Player.CreateSkills` (캐릭터별 스킬 목록)와 `PlayerPassiveBase` (빈 훅 5개, 필요한 것만 override)도 같은 방식입니다.

### Facade

복잡한 하위 구조 앞에 쓰기 쉬운 창구 하나를 둡니다.

- **`ISaveService`**: `Save()` · `Load(slot)` · `NewGame(slot)` 만 부르면, 안에서 파일 저장(`ISaveStorage`) · 슬롯 이름(`SaveSlotNaming`) · 버전 변환(`SaveMigrator`) · 참여자 호출을 처리합니다.
- **`Room.Stage`**: 방 연출이 방에 닿는 유일한 창구입니다. `Room` 안의 중첩 클래스라 방의 `private` 필드를 연출 클래스에 공개하지 않고 넘깁니다.

```csharp
// World/Room/Room.Stage.cs
public partial class Room
{
    public Stage ProductionStage => stage ??= new Stage(this);

    public sealed class Stage
    {
        private readonly Room room;
        public Stage(Room room) => this.room = room;

        public Monster[] Bosses => room.bosses;
        public Npc[] Npcs => room.npc;
        public string Talk(int idx) => Services.Get<ILocalization>().GetTalk(idx);
        ...
    }
}
```

---

## 유니티 구동 순서에 따른 설계

### 실행 흐름

| 시점 | 하는 일 | 코드 |
|---|---|---|
| `BeforeSceneLoad` | 서비스 조립, 예외 수집기 등록 | `GameBootstrap.Initialize`, `ExceptionReporter` |
| `AfterSceneLoad` | 레터박스 생성 | `LetterboxManager` |
| 씬 `Awake` | 씬 서비스 등록, 참조 확보 | `RoomManager`, `UICanvas`, `FollowCamera` |
| `OnEnable` | 이벤트 구독, 풀 재사용 초기화 | `Character`, `Monster`, `Npc`, `FollowCamera` |
| `Start` | 다른 오브젝트에 기대는 초기화 | `RoomManager`, `UICanvas`, `GameBootstrap` |
| `Update` / `FixedUpdate` / `LateUpdate` | 입력·버프 / 물리 / 카메라 | `Character`, `FollowCamera`, `DashAfterImage` |
| 씬 전환 | 페이드 → 정리 → 로드 → 페이드 | `SceneLoader.LoadAsync` |
| `OnDisable` / `OnDestroy` | 구독 해제, 서비스 해제, 토큰 취소 | `Character`, `RoomManager`, `UICanvas` |
| 포커스 잃음 / 종료 | 설정을 디스크에 기록 | `GameBootstrap` |

### 첫 씬보다 먼저: BeforeSceneLoad

`GameBootstrap` 은 첫 씬의 `Awake` 보다 먼저 만들어집니다([Composition Root](#composition-root--service-locator)).
그래서 씬의 어떤 오브젝트든 `Awake` 에서 서비스를 꺼낼 수 있습니다.

`Compose` 는 의존하는 쪽이 뒤에 오도록 순서를 정했습니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
private void Compose()
{
    ComposeSettings();      // PlayerPrefs 설정
    ComposeAudio();         // 오디오는 설정의 볼륨을 쓴다
    ComposeInput();
    ComposeData();          // 정적 테이블, 언어
    ComposeSave();
    ComposeProgression();   // 세이브 참여자들은 테이블과 세이브 서비스를 쓴다
    ComposeFeedback();      // 풀, 카메라 흔들림, 전투 판정, 대화
    ComposeUI();            // 팝업, 씬 로더, 게임 세션
    ...
}

private void ComposeData()
{
    var tables = new GameTables();
    Services.Register(tables);

    // 타이틀 화면이 Awake 에서 꺼내므로 씬보다 먼저 등록한다
    localization = new Localization(tables, Services.Get<GameplayOptions>().Language);
    Services.Register<ILocalization>(localization);
}
```

세이브 참여자는 등록 순서대로 불립니다. 처음 스킬을 넣는 `StartingLoadout` 은 스킬 · 유물 참여자가 자기 섹션을 읽은 뒤에 돌아야 하므로 마지막에 등록합니다.

```csharp
// 안내 기록 · 보스 집계 · 늘어난 포션 수 · 처음 스킬과 유물 슬롯 (스킬 · 유물보다 뒤에 등록)
Services.Get<ISaveService>().Register(playRecord);
Services.Get<ISaveService>().Register(potions);
Services.Get<ISaveService>().Register(new StartingLoadout(skillProgression, relics));
```

### Start 로 미루는 것

`AudioMixer.SetFloat` 은 첫 씬이 뜨기 전에 부르면 반영되지 않습니다. 저장된 볼륨은 `Start` 에서 적용합니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
private void Start()
{
    // AudioMixer.SetFloat 은 첫 씬이 뜨기 전에 호출하면 무시되므로 여기서 저장된 볼륨을 적용한다
    mixerApplier?.Apply();
}
```

`LetterboxManager` 는 `AfterSceneLoad` 에 만들어지고, `Camera.allCameras` 를 매 프레임 검사해 16:9 영역을 적용합니다. 씬 전환이나 카메라가 켜지는 시점을 따로 추적하지 않습니다.

### 씬 오브젝트: Awake / OnEnable / Start

| 단계 | 하는 일 |
|---|---|
| `Awake` | 자기 컴포넌트 · 서비스 참조를 잡고, 자기를 서비스로 등록한다 |
| `OnEnable` / `OnDisable` | 이벤트를 구독하고 해제한다 |
| `Start` | 다른 오브젝트가 `Awake` 에서 준비한 것을 쓴다 |

```csharp
// World/Room/RoomManager.cs
private void Awake()
{
    // 타이틀을 거치지 않고 전투 씬을 열면 타이틀로 보낸다
    if (!Services.Get<IGameSession>().Started) { SceneManager.LoadScene(ConstValues.TitleScene); return; }

    Services.Register<IRoomWorld>(this);
    navigator = new RoomNavigator(...);
    Services.Register<IRoomNavigator>(navigator);
}

private void Start() => StartAsync().Forget();

private async UniTaskVoid StartAsync()
{
    var players = Services.Get<IPlayerPool>();
    players.BuildParty();                        // 파티를 꾸린 뒤

    foreach (var room in totalRoom.RoomArray)    // 방마다 세이브 기록 반영 · 몬스터 배치
    {
        room.InfoSetting();
        room.SetupMonsters();
        ...
    }
    ...                                          // 세이브 지점의 방에서 시작
}

private void OnDestroy()
{
    Services.Unregister<IRoomWorld>(this);
    ...
}
```

```csharp
// World/Camera/FollowCamera.cs
private void Awake()
{
    myCamera = GetComponent<Camera>();
    party = Services.Get<IPlayerParty>();
    shake = Services.Get<ICameraShakeSource>();
}

private void OnEnable()  { party.CurrentChanged += OnCurrentChanged; ... }
private void OnDisable() { party.CurrentChanged -= OnCurrentChanged; CancelZoom(); }
private void LateUpdate() => TrackTarget();   // 캐릭터가 이번 프레임에 움직인 뒤 따라간다
```

`UICanvas` 도 같습니다. `Awake` 에서 `IHud` 를 등록하고, `Start` 에서 HUD 를 만들어 Presenter 를 연결합니다.

### 풀 오브젝트: OnEnable 이 초기화

`Awake` 는 오브젝트당 한 번만 불립니다. 풀에서 다시 꺼낼 때마다 되돌려야 하는 상태는 `OnEnable` 에서 초기화합니다.

```csharp
// Character/Character.cs
protected virtual void OnEnable()
{
    lifetimeSource = new CancellationTokenSource();
    isDie = false;
    // 풀에서 재사용될 때 살아 있는 토큰으로 시작한다
    action.Replace();
    jump.Replace();
    knockBack.Replace();
}

protected virtual void OnDisable()
{
    action.Cancel();
    jump.Cancel();
    knockBack.Cancel();
    lifetimeSource?.Cancel();
    ...
}
```

```csharp
// Character/Monster/Monster.cs
protected override void OnEnable()
{
    base.OnEnable();
    stats.Init(profile.BaseStat.Clone());   // 스탯
    patternBook.ResetForSpawn();            // 패턴 상태
    health.ResetForSpawn();                 // 체력
    ...
}
```

`Npc` 는 `OnEnable` / `OnDisable` 에서 `NpcDirectory` 에 자기를 넣고 뺍니다. 대화는 이 목록에서 말하는 사람을 찾습니다.

### 같은 프레임 안의 순서

- `Character.FixedUpdate` 는 낙하 속도 제한 → 충돌 검사 → 파생 클래스 처리(`FixedTick`) → 지면 고정 순서로 돕니다.
  파생 클래스가 `FixedUpdate` 를 override 하지 않고 `FixedTick` 을 쓰게 해서 순서를 고정했습니다.
- 대시 잔상은 무기 스프라이트가 `LateUpdate` 에서 바뀐 뒤에 찍어야 같은 프레임의 모습이 됩니다. 실행 순서를 늦춥니다.

```csharp
// Character/Player/Parts/DashAfterImage.cs
// 무기 스프라이트는 WeaponSpriteSync 의 LateUpdate 이후에 읽어야 같은 프레임이 되므로 실행 순서를 늦춘다.
[DefaultExecutionOrder(100)]
public class DashAfterImage : MonoBehaviour
```

### 씬 전환

```csharp
// Core/Scenes/SceneLoader.cs
public async UniTask LoadAsync(string sceneName)
{
    bgm.FadeOut(FadeOutTime);
    await fader.FadeAsync(0f, 1f, FadeOutTime);

    Unloading?.Invoke(sceneName);        // 시간 정지 요청 · 연출 토큰 · (타이틀로 갈 때) 플레이어 정리

    foreach (var pool in pools)          // 풀 오브젝트는 씬이 바뀌어도 남으므로 거둔다
        pool.DespawnAll();

    KillSceneTweens(SceneManager.GetActiveScene());   // 이 씬 오브젝트에 걸린 트윈 (일시정지 중인 것 포함)

    var loading = SceneManager.LoadSceneAsync(sceneName);
    await UniTask.WaitUntil(() => loading.isDone);

    flow.BaseTimeScale = 1f;             // 이전 씬에서 멈춘 시간이 남지 않게 한다
    await fader.FadeAsync(1f, 0f, FadeInTime);
}
```

`Unloading` 은 화면이 어두워진 뒤, 이전 씬의 `OnDestroy` 보다 먼저 불립니다. 이 시점에 씬에 묶인 상태를 정리합니다.

- `GameFlow.ClearAll`: 정지를 요청한 팝업이 씬과 함께 사라져 풀지 못한 요청을 지웁니다.
- `ProductionFlow.EndScene`: 연출의 취소 토큰은 모두 씬 토큰에 연결되어 있어, 씬 토큰 하나를 취소하면 진행 중인 연출이 모두 멈춥니다.

```csharp
// Core/Flow/ProductionFlow.cs
public CancellationToken Restart()
{
    // 이전 토큰은 그대로 둔다 (씬 토큰이 취소될 때 함께 취소된다)
    current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
    return current.Token;
}

public void EndScene()
{
    scene.Cancel();
    scene.Dispose();
    scene = new CancellationTokenSource();
    current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
    ...
}
```

비동기 대기는 `Wait` 를 거칩니다. 취소되면 예외 대신 `false` 를 돌려주므로, 오브젝트가 꺼지거나 씬이 바뀌면 한 줄로 빠져나옵니다.

```csharp
// Character/Parts/Wait.cs
public static async UniTask<bool> Seconds(float seconds, CancellationToken ct)
{
    return !await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: ct).SuppressCancellationThrow();
}

// 사용
if (!await Wait.Seconds(0.3f, ct)) return;
```

비동기 메서드는 두 가지로 씁니다. `async void` 는 쓰지 않습니다.

- **이어서 기다릴 수 있는 작업**은 `UniTask` 를 돌려줍니다(방 연출 `IRoomProduction.Play`, 씬 로드, 페이드).
- **기다리지 않고 시작만 하는 진입점**은 `async UniTaskVoid` 로 만들고 부르는 쪽에서 `.Forget()` 합니다.
  Unity 메시지(`Start`, `OnEnable`)와 `override` 는 반환형을 바꿀 수 없으므로 한 줄로 넘깁니다.
- MonoBehaviour 의 대기는 `destroyCancellationToken` 에 연결합니다. 오브젝트가 파괴되면 대기도 함께 끝납니다.

```csharp
// World/Room/RoomManager.cs
private void Start() => StartAsync().Forget();

private async UniTaskVoid GameOverCycle()
{
    await UniTask.WaitUntil(() => Services.Get<IGameSession>().InGame && CurPlayer.IsDie,
        cancellationToken: destroyCancellationToken);
    ...
    dieCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
    if (!await Wait.Seconds(1.0f, dieCancellation.Token))
        return;
    ...
}
```

`UniTaskVoid` 안에서 난 예외는 `UniTaskScheduler.UnobservedTaskException` 으로 모이고, `ExceptionReporter` 가 이를 받아 기록합니다.

### 종료

```csharp
// Core/Bootstrap/GameBootstrap.cs
private void OnApplicationFocus(bool hasFocus)
{
    // 강제 종료에 대비해 포커스를 잃을 때 설정을 디스크에 기록한다
    if (!hasFocus)
        settingsStore?.Flush();
}

private void OnApplicationQuit() => settingsStore?.Flush();

private void OnDestroy()
{
    videoApplier?.Dispose();   // 설정 · 이벤트 구독 해제
    mixerApplier?.Dispose();
    ...
}
```

---

## 데이터 불러오는 방식

| 종류 | 위치 | 읽는 곳 | 시점 |
|---|---|---|---|
| 정적 테이블 | `Resources/JsonFolder/*.json` (21개) | `GameTables` | 부트스트랩, 한 번 |
| 에셋 카탈로그 | `Resources/Catalog/*` (ScriptableObject) | `GameBootstrap` | 부트스트랩, 한 번 |
| 세이브 | `Application.persistentDataPath/Save/` | `SaveService` | 슬롯을 고를 때 |
| 설정 | `PlayerPrefs` | `AudioOptions` · `VideoOptions` · `GameplayOptions`, `KeyBindingService` | 부트스트랩 |

### 정적 테이블: GameTables

JSON 을 `JsonUtility` 로 읽고, 생성자에서 id 사전을 만듭니다. 이후에는 읽기만 합니다.

```csharp
// Core/Data/GameTables.cs
public GameTables()
{
    attackById = Index(Load<AttackDataList>("Attack")?.Attack, x => x.id, nameof(AttackData));
    monsterById = Index(Load<MonsterDataList>("Monster")?.Monster, x => x.id, nameof(MonsterData));
    ...
    GroupBy(Load<DialogueChoiceDataList>("DialogueChoice")?.DialogueChoice, x => x.npc, choicesByNpc);   // 한 키에 여러 줄 (순서 유지)
}

private static T Load<T>(string fileName) where T : class
{
    var text = Resources.Load<TextAsset>(Folder + fileName);
    if (!text) { Debug.LogError(...); return null; }
    return JsonUtility.FromJson<T>(text.text);
}

// id 가 겹치면 먼저 나온 것을 쓴다. 중복은 시트 실수이므로 경고를 남긴다.
private static Dictionary<string, T> Index<T>(List<T> list, Func<T, string> key, string typeName)
{
    ...
    if (!dic.TryAdd(id, item))
        Debug.LogWarning($"[GameTables] {typeName} 에 중복된 id 가 있습니다: {id}");
}

public AttackData GetAttack(string id) => Get(attackById, id);
public IReadOnlyList<DialogueChoiceData> GetChoices(string npcId) => ...;
```

- 조회는 `Get*` 메서드로만 합니다. 리스트를 `Find` 로 훑지 않습니다.
- 한 셀에 여러 값이 든 칸(`"a;b;c"`)은 문자열로 두고, 쓰는 곳에서 `TableParse.Split` 으로 나눕니다.
- 해석 비용이 있는 줄은 해석한 결과를 캐시합니다. 같은 종류의 몬스터는 `MonsterProfile` 하나를 같이 씁니다.

```csharp
// Character/Monster/MonsterProfile.cs
public MonsterProfile Get(string id)
{
    if (cache.TryGetValue(id, out var profile))
        return profile;

    var data = tables.GetMonster(id);
    profile = data != null ? MonsterProfile.From(data) : null;   // 패턴 · 범위 · 쿨타임 문자열을 한 번만 자른다
    cache[id] = profile;
    return profile;
}
```

### 에셋 카탈로그: ScriptableObject

풀에 넣을 프리팹(`PoolPrefabCatalog`), 효과음 · 배경음(`SoundCatalog`), 무기 스킨(`WeaponSkinCatalog`)은 ScriptableObject 에 목록으로 둡니다.
목록은 에디터에서 인스펙터 우클릭(Cache Prefabs, Cache Sounds)으로 채워 두고, 실행 중에는 폴더를 훑지 않습니다.

카탈로그를 찾지 못하면 에러를 남기고 빈 구현으로 대신해 게임은 계속 돕니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
var catalog = Resources.Load<SoundCatalog>(SoundCatalog.ResourcePath);
if (!catalog)
{
    Debug.LogError(...);
    Services.Register<ISoundPlayer>(new NullSoundPlayer());
    Services.Register<IBgmPlayer>(new NullBgmPlayer());
    return;
}
Services.Register<ISoundPlayer>(new SoundPlayer(catalog, sfxHost));
```

### 세이브: SaveService

슬롯을 고르면 `GameSession` 이 세이브를 읽거나 새로 만든 뒤 전투 씬으로 넘어갑니다.

```csharp
// Core/Scenes/GameSession.cs
private void Load()
{
    if (saveService.HasSave(Slot))
    {
        // 원본과 .bak 모두 읽지 못했다. 새 게임으로 덮어쓰지 않는다.
        if (!saveService.Load(Slot))
            throw new InvalidOperationException(...);
    }
    else
    {
        saveService.NewGame(Slot);
    }
}
```

`SaveService` 는 세이브 내용을 모릅니다. 각 시스템이 `ISaveParticipant` 로 자기 섹션만 읽고 씁니다.

```csharp
// Core/Save/ISaveParticipant.cs
public interface ISaveParticipant
{
    void OnNewGame(SaveData data);   // 자기 섹션을 기본값으로 채운다
    void OnLoaded(SaveData data);    // 자기 섹션을 읽어 런타임 상태를 만든다
    void OnSaving(SaveData data);    // 런타임 상태를 자기 섹션에 기록한다
}

// Core/Save/SaveService.cs
public bool Load(int slot)
{
    if (!TryPeek(slot, out SaveData data))   // 파일 읽기 + 버전 변환
        return false;

    Current = data;
    foreach (var participant in participants)
        participant.OnLoaded(Current);
    return true;
}
```

**파일 쓰기**는 임시 파일에 먼저 쓰고 교체합니다. 쓰는 도중 꺼져도 원본이 남고, 원본이 깨졌으면 직전 저장본(`.bak`)으로 읽습니다.

```csharp
// Core/Save/JsonFileSaveStorage.cs
File.WriteAllText(tempPath, json, Utf8NoBom);

if (File.Exists(path))
    File.Replace(tempPath, path, path + BackupExtension);
else
    File.Move(tempPath, path); // 최초 저장은 원본이 없어서 Replace 불가

public bool TryRead<T>(string name, out T data)
{
    if (TryReadFile(path, out data))
        return true;

    // 원본이 없거나 깨졌으면 직전 저장본으로 복구
    return TryReadFile(path + BackupExtension, out data);
}
```

**버전 변환**: 세이브 구조가 바뀌면 `ISaveMigration` 을 하나 추가합니다. 읽을 때 현재 버전까지 차례로 올립니다.

```csharp
// Core/Save/SaveMigrator.cs
public void Migrate(SaveData data)
{
    if (data.version > currentVersion)
        return;   // 더 새로운 빌드에서 만든 세이브. 내리지 않고 그대로 쓴다.

    while (data.version < currentVersion)
    {
        if (migrations.TryGetValue(data.version, out ISaveMigration migration))
            migration.Apply(data);
        data.version++;
    }
}
```

- `JsonUtility` 는 `Dictionary` 를 직렬화하지 못합니다. 세이브의 목록(`progress.players`, `relics.owned` 등)은 `List` 로 둡니다. 항목이 3~20개라 선형 탐색으로 충분합니다.
- 방 기록은 로드할 때마다 씬에 배치된 오브젝트와 개수를 맞춥니다(`Room.InfoSetting`). 방에 상자를 더 놓아도 이미 있는 세이브를 그대로 읽습니다.

### 설정: PlayerPrefs

키 설정 · 볼륨 · 해상도 · 언어는 슬롯과 상관없이 기기에 적용되므로 세이브와 따로 `PlayerPrefs` 에 둡니다.
설정 하나는 `Setting<T>` 이고 키 · 기본값 · 현재값을 함께 가집니다.

```csharp
// Core/Settings/Setting.cs
public T Value
{
    get => value;
    set
    {
        T sanitized = Sanitize(value);              // 범위 보정
        if (EqualityComparer<T>.Default.Equals(this.value, sanitized))
            return;                                 // 값이 실제로 바뀌었을 때만 알린다

        this.value = sanitized;
        Write(sanitized);
        Changed?.Invoke(sanitized);
        ValueChanged?.Invoke();
    }
}
```

- 해상도는 가로 · 세로를 한 값(`Vector2Int`)으로 다룹니다. 한쪽만 바뀐 중간 상태가 적용되지 않습니다.
- 설정 묶음(`OptionsGroup`)은 불러온 뒤 `Changed` 를 한 번 알립니다. 적용하는 쪽(`VideoOptionsApplier` 등)은 `Load` 전에 구독해 두어 초기값을 반영합니다.

```csharp
// Core/Bootstrap/GameBootstrap.cs
// 적용하는 쪽이 먼저 구독해야 Load 의 Changed 로 초기값이 반영된다
videoApplier = new VideoOptionsApplier(video);

audio.Load();
video.Load();
gameplay.Load();
```
