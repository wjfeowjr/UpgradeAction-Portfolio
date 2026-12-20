// 무기 스킨 목록. 스킨 에셋 이름이 그대로 ID 다.
// - 무기를 장착하면 무기 Id 와 같은 이름의 스킨 (예: Berserker_Weapon_Red)
// - 장착하지 않으면 {캐릭터 id}_Weapon_Basic
// 에셋은 Resources/Catalog/WeaponSkinCatalog 에 둔다 (GameBootstrap 이 불러온다).
// 인스펙터 우클릭 → Cache Skins 로 Assets/Data/WeaponSkin 아래 스킨을 다시 채운다.

using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "WeaponSkinCatalog", menuName = "UpgradeAction/Weapon Skin Catalog")]
public class WeaponSkinCatalog : ScriptableObject
{
    public const string ResourcePath = "Catalog/WeaponSkinCatalog";
    private const string BasicSuffix = "_Weapon_Basic";

    [SerializeField] private List<WeaponSkin> skins = new List<WeaponSkin>();

    private Dictionary<string, WeaponSkin> skinById;

    // 무기를 장착하지 않았을 때의 스킨 이름
    public static string BasicSkinId(string playerId) => playerId + BasicSuffix;

    // 없으면 null
    public WeaponSkin Get(string skinId)
    {
        if (string.IsNullOrEmpty(skinId))
            return null;

        if (skinById == null)
        {
            skinById = new Dictionary<string, WeaponSkin>(skins.Count);
            foreach (var skin in skins)
            {
                if (skin)
                    skinById[skin.name] = skin;
            }
        }

        return skinById.TryGetValue(skinId, out var found) ? found : null;
    }

    private void OnValidate()
    {
        skinById = null;
    }

#if UNITY_EDITOR
    private const string SkinFolder = "Assets/Data/WeaponSkin";

    [ContextMenu("Cache Skins")]
    public void CacheSkins()
    {
        skins.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponSkin", new[] { SkinFolder }))
        {
            var skin = AssetDatabase.LoadAssetAtPath<WeaponSkin>(AssetDatabase.GUIDToAssetPath(guid));
            if (skin)
                skins.Add(skin);
        }

        skinById = null;
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssetIfDirty(this);
        Debug.Log($"[WeaponSkinCatalog] 스킨 {skins.Count}개를 등록했습니다.", this);
    }
#endif
}
