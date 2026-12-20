// 아레나 대전
// 방의 연출(Room.StartArena)이 PlayAsync 로 시작한다:
//   1. 카메라 좌우 제한을 곧바로 아레나 벽 안쪽(limitPos)으로 좁힌다 (한 화면보다 좁으면 가운데 고정)
//   2. 벽 타일(TileFactory)이 생긴다 (플레이어는 계속 조작 가능)
//   3. 0.5초 뒤 아레나 배경음과 함께 라운드 시작.
//      라운드에 살아 있는 몬스터가 다음 라운드의 triggerCount 까지 줄면 바로 다음 라운드가 나온다.
//      triggerCount 가 0 이면(기본) 모두 죽은 뒤 0.1초 쉬고 나온다.
//   4. 모든 라운드의 몬스터가 죽으면 슬로우 → 벽이 부서지고 카메라 제한을 되돌린다
// 어떤 몬스터가 나올지는 Arena.json 에서 이 오브젝트 이름(arenaId)의 줄들을 읽는다 (round 순서, posIdx 위치).
// 몬스터는 시작할 때 방 아래(monsterPool)에 숨겨 만들어 두고, 라운드마다 꺼낸다.
// 끝냈는지는 방의 연출 기록(roomProduct)이 세이브한다.
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Arena : MonoBehaviour
{
    private const string ArenaBgm = "BGM_Arena";
    private const float MonsterDelay = 0.5f; // 벽이 생기고 배경음 · 첫 몬스터가 나오기까지
    private const float MonsterInterval = 0.15f;
    private const float RoundInterval = 0.1f;
    private const float ClearTimeScale = 0.2f;
    private const float ClearSlowTime = 0.5f;

    [SerializeField] private Transform monsterPool;
    [Tooltip("Arena.json 의 posIdx 순서")]
    [SerializeField] private Transform[] monsterPos;
    [Tooltip("벽 안쪽 끝: 몬스터 이동 · 카메라 제한 (0: 왼쪽, 1: 오른쪽)")]
    [SerializeField] private Transform[] limitPos;
    [SerializeField] private TileFactory tileFactory;

    private Room room;
    private IGameFlow flow;
    private IBgmPlayer bgm;
    private IMonsterEvents monsterEvents;

    // 라운드별 몬스터와 등장 조건 (앞 라운드에 살아 있는 몬스터 수)
    private readonly List<List<Monster>> rounds = new List<List<Monster>>();
    private readonly List<int> triggerCounts = new List<int>();
    // 살아 있는 몬스터와 그 라운드. 죽음은 IMonsterEvents.Died 로 센다.
    private readonly Dictionary<Monster, int> alive = new Dictionary<Monster, int>();
    private bool started;

    public string ArenaId => name;

    private void Awake()
    {
        room = GetComponentInParent<Room>(true);
        flow = Services.Get<IGameFlow>();
        bgm = Services.Get<IBgmPlayer>();
        monsterEvents = Services.Get<IMonsterEvents>();
        monsterEvents.Died += OnMonsterDied;
    }

    private void Start()
    {
        // 벽 타일은 TileFactory 가 타일을 읽은 뒤(Awake) 숨긴다
        tileFactory.gameObject.SetActive(false);
        BuildRounds();
    }

    private void OnDestroy()
    {
        monsterEvents.Died -= OnMonsterDied;
        // 연출 도중에 씬을 떠나면 슬로우를 풀어 둔다
        if (started)
            flow.BaseTimeScale = 1f;
    }

    private void BuildRounds()
    {
        var rows = Services.Get<GameTables>().GetArena(ArenaId);
        if (rows.Count == 0)
        {
            Debug.LogError($"[Arena] Arena.json 에 {ArenaId} 가 없습니다.", this);
            return;
        }

        foreach (var row in rows)
        {
            if (row.posIdx < 0 || row.posIdx >= monsterPos.Length)
            {
                Debug.LogError($"[Arena] {ArenaId}: 등장 위치 {row.posIdx} 번이 없습니다 (MonsterPos {monsterPos.Length}개).", this);
                continue;
            }

            while (rounds.Count < row.round)
            {
                rounds.Add(new List<Monster>());
                triggerCounts.Add(0);
            }

            // 등장 위치에서 좌우로 range 만큼 흩어 둔다
            var anchor = monsterPos[row.posIdx].position;
            var position = new Vector3(anchor.x + Random.Range(-row.range, row.range), anchor.y, anchor.z);
            var monster = SpawnMonster(row.monster, position);
            rounds[row.round - 1].Add(monster);

            if (row.firstWave)
                triggerCounts[row.round - 1] = row.triggerCount;
        }
    }

    // 끝까지 했으면 true (취소되면 false)
    public async UniTask<bool> PlayAsync(CancellationToken ct)
    {
        if (started || rounds.Count == 0)
            return false;
        started = true;

        // 카메라 좌우 제한을 아레나 벽 안쪽으로 바로 좁힌다 (위아래는 그대로)
        room.SetCameraLimitXInside(limitPos[0].position.x, limitPos[1].position.x);

        // 벽이 생기는 동안에도 플레이어는 계속 움직일 수 있다
        tileFactory.gameObject.SetActive(true);
        tileFactory.Build();

        bool finished = await Wait.Seconds(MonsterDelay, ct);
        if (finished)
        {
            bgm.Play(ArenaBgm, immediately: true);
            finished = await PlayRounds(ct) && await Finish(ct);
        }

        if (finished)
            room.RestoreCameraLimits();
        started = false;
        return finished;
    }

    // 앞 라운드가 남아 있는 채로 다음 라운드가 나올 수 있으므로, 끝은 모든 라운드의 몬스터가 죽었을 때다
    private async UniTask<bool> PlayRounds(CancellationToken ct)
    {
        alive.Clear();
        for (int r = 0; r < rounds.Count; r++)
        {
            for (int i = 0; i < rounds[r].Count; i++)
            {
                var monster = rounds[r][i];
                Spawn(monster, -2 - i);
                alive[monster] = r;
                if (!await Wait.Seconds(MonsterInterval, ct))
                    return false;
            }

            if (r == rounds.Count - 1)
                break;

            int round = r;
            int trigger = triggerCounts[r + 1];
            if (!await Wait.Until(() => AliveCount(round) <= trigger, ct))
                return false;
            // 모두 죽어서 넘어갈 때만 쉰다
            if (trigger == 0 && !await Wait.Seconds(RoundInterval, ct))
                return false;
        }

        return await Wait.Until(() => alive.Count == 0, ct);
    }

    private void OnMonsterDied(Monster monster, int gold, Vector2 position) => alive.Remove(monster);

    private int AliveCount(int round)
    {
        int count = 0;
        foreach (var pair in alive)
        {
            if (pair.Value == round)
                count++;
        }
        return count;
    }

    // 승리 연출: 슬로우가 끝나면 바로 벽이 부서진다 (조작은 계속 가능)
    private async UniTask<bool> Finish(CancellationToken ct)
    {
        flow.BaseTimeScale = ClearTimeScale;
        bgm.Play(string.Empty);
        bool done = await Wait.Seconds(ClearSlowTime, ct);
        flow.BaseTimeScale = 1f;
        if (!done)
            return false;

        tileFactory.Crash();
        tileFactory.gameObject.SetActive(false);
        return true;
    }

    // 처음부터 플레이어를 쫓는다. 추적 상태는 켜질 때(OnEnable) 정해지므로 끈 채로 설정한 뒤 켠다.
    private void Spawn(Monster monster, int sortingOrder)
    {
        monster.gameObject.SetActive(false);
        monster.ExplodeOnDeath = true;
        monster.MonsterType = EMonsterType.Normal;
        monster.AlwaysAgro = true;
        monster.gameObject.SetActive(true);
        monster.SetMoveLimit(limitPos[0].position.x, limitPos[1].position.x);
        monster.SetSortingGroup(sortingOrder);
        monster.Appear().Forget();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (monsterPos != null)
        {
            foreach (var pos in monsterPos)
            {
                if (pos)
                    Gizmos.DrawWireSphere(pos.position, 0.3f);
            }
        }

        Gizmos.color = Color.cyan;
        if (limitPos != null)
        {
            foreach (var pos in limitPos)
            {
                if (pos)
                    Gizmos.DrawLine(pos.position + Vector3.down * 2f, pos.position + Vector3.up * 2f);
            }
        }
    }

    // 아레나 몬스터는 풀에서 재사용하지 않고 이 아레나 아래에 숨긴 채 만든다
    private Monster SpawnMonster(string id, Vector3 position)
    {
        var obj = Services.Get<IObjectPool>().SpawnNew(id, position);
        obj.SetActive(false);
        obj.transform.SetParent(monsterPool);
        var monster = obj.GetComponent<Monster>();
        monster.ExplodeOnDeath = true;
        monster.MonsterType = EMonsterType.Normal;
        monster.gameObject.SetActive(false);
        return monster;
    }
}
