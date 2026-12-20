// 오브젝트 풀에 등록할 프리팹 목록
// 에셋은 Resources/Catalog/PoolPrefabCatalog 에 둔다 (GameBootstrap 이 불러온다).
// 인스펙터 우클릭 → Cache Prefabs 로 Assets/Prefab 아래 프리팹을 모두 다시 채운다.
// 월드 UI 프리팹(Assets/Prefab/UI/WorldUI)은 UI 캔버스 풀(WorldUICanvas)이 따로 들고 있으므로 뺀다.

using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "PoolPrefabCatalog", menuName = "UpgradeAction/Pool Prefab Catalog")]
public class PoolPrefabCatalog : ScriptableObject
{
    public const string ResourcePath = "Catalog/PoolPrefabCatalog";
    private const string PrefabFolder = "Assets/Prefab";
    private const string WorldUIFolder = "Assets/Prefab/UI/WorldUI/";

    [SerializeField] private List<GameObject> prefabs = new List<GameObject>();

    public IReadOnlyList<GameObject> Prefabs => prefabs;

#if UNITY_EDITOR
    [ContextMenu("Cache Prefabs")]
    public void CachePrefabs()
    {
        prefabs.Clear();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(WorldUIFolder))
                continue;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab)
                prefabs.Add(prefab);
        }

        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssetIfDirty(this);
        Debug.Log($"[PoolPrefabCatalog] {PrefabFolder} 에서 프리팹 {prefabs.Count}개를 등록했습니다.");
    }
#endif
}
