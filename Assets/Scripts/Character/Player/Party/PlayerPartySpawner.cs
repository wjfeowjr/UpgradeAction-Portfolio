// 씬에 두는 파티 생성기
// 함께 다니는 캐릭터 목록(IPartyRoster)의 순서대로 캐릭터를 만들어 파티로 꾸린다. 첫 번째 캐릭터가 spawnPoint 위치에 나온다.
// 인스펙터의 memberPrefabs 는 만들 수 있는 캐릭터 프리팹 전부다 (목록에 없는 캐릭터는 만들지 않는다).
// 씬에 있는 동안 동료가 합류하면 바로 만들어 파티 맨 뒤에 넣는다.
// spawnPoint 를 비워 두면 이 오브젝트 위치에 나온다.
// 씬 뷰에 생성 위치가 표시된다 (선택하지 않아도 보인다).
// 테스트할 때는 캐릭터 프리팹 대신 이것 하나만 씬에 두면 된다.
// testMembers 를 채우면 세이브의 파티 목록 대신 그 캐릭터들로 꾸린다 (테스트 씬용, 세이브는 건드리지 않는다).

using System.Collections.Generic;
using UnityEngine;

public class PlayerPartySpawner : MonoBehaviour
{
    private static readonly Color GizmoColor = new Color(0.2f, 0.8f, 1f);
    private static readonly Vector3 GizmoSize = new Vector3(0.8f, 1.6f, 0f); // 캐릭터 크기 정도
    private const float GizmoArrowLength = 0.6f;

    [Tooltip("만들 수 있는 캐릭터 프리팹 (Player.json 의 id 로 찾는다)")]
    [SerializeField] private Player[] memberPrefabs;
    [SerializeField] private Transform spawnPoint;
    [Tooltip("테스트용: 채우면 세이브의 파티 목록 대신 이 캐릭터들로 꾸린다 (Player.json 의 id). 비우면 세이브대로.")]
    [SerializeField] private string[] testMembers;

    private readonly List<Player> members = new List<Player>();
    private PlayerParty party;
    private IPartyRoster roster;

    public Vector3 SpawnPosition => spawnPoint ? spawnPoint.position : transform.position;

    // 스테이지가 시작 위치를 정할 때 (Start 전에 불러야 한다)
    public void SetSpawnPoint(Transform point)
    {
        spawnPoint = point;
    }

    private void Start()
    {
        party = Services.Get<PlayerParty>();
        roster = Services.Get<IPartyRoster>();

        Vector3 position = SpawnPosition;
        IEnumerable<string> ids = testMembers?.Length > 0 ? testMembers : roster.Members;
        foreach (string playerId in ids)
        {
            var member = Create(playerId, position);
            if (member)
                members.Add(member);
        }

        party.SetMembers(members, position);
        roster.MemberAdded += OnMemberAdded;
    }

    private void OnDestroy()
    {
        if (roster != null)
            roster.MemberAdded -= OnMemberAdded;
        party?.Clear();
    }

    private void OnMemberAdded(string playerId)
    {
        // testMembers 로 이미 만든 캐릭터면 또 만들지 않는다
        if (members.Exists(m => m && m.PlayerId == playerId))
            return;

        var position = party.Current ? party.Current.transform.position : SpawnPosition;
        var member = Create(playerId, position);
        if (!member)
            return;

        members.Add(member);
        party.AddMember(member);
    }

    private Player Create(string playerId, Vector3 position)
    {
        foreach (var prefab in memberPrefabs)
        {
            if (!prefab || prefab.PlayerId != playerId)
                continue;

            var member = Instantiate(prefab, position, Quaternion.identity);
            member.name = prefab.name;
            return member;
        }

        Debug.LogError($"[PlayerPartySpawner] {playerId} 프리팹이 memberPrefabs 에 없습니다.", this);
        return null;
    }

    // 생성 위치를 발 기준 사각형과 바라보는 방향(오른쪽) 화살표로 표시한다
    private void OnDrawGizmos()
    {
        Vector3 foot = SpawnPosition;
        Vector3 center = foot + new Vector3(0, GizmoSize.y * 0.5f, 0);

        Gizmos.color = GizmoColor;
        Gizmos.DrawWireCube(center, GizmoSize);
        Gizmos.DrawLine(center, center + Vector3.right * GizmoArrowLength);
        Gizmos.DrawSphere(foot, 0.08f);

        if (spawnPoint)
            Gizmos.DrawLine(transform.position, foot);
    }
}
