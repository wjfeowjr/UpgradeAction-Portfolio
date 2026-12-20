// 월드 공간 UI 캔버스
// 몬스터 체력바처럼 월드를 따라다니는 UI 는 이 캔버스 안의 풀(IWorldUIPool)에서 꺼내 쓴다.
// 데미지 숫자(DamageTextSpawner)도 이 캔버스에 그린다.
// GameBootstrap 이 Resources/UI/WorldUICanvas 프리팹을 만들어 등록한다.

using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class WorldUICanvas : MonoBehaviour
{
    public const string ResourcePath = "UI/WorldUICanvas";

    [Tooltip("풀에서 꺼낼 UI 프리팹 (이름이 id)")]
    [SerializeField] private GameObject[] prefabs;
    [SerializeField] private DamageTextSpawner damageText;

    private WorldUIPool pool;

    public IWorldUIPool Pool => pool ??= new WorldUIPool(prefabs, transform);
    public IDamageTextSpawner DamageText => damageText ? damageText : new NullDamageTextSpawner();
}
