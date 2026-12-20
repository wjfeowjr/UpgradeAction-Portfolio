// 무기 스킨 한 벌: 몸 스프라이트 → 무기 스프라이트 대응표
// 무기 스프라이트는 모두 같은 크기·Center 피벗이고, 위치는 무기 Transform 으로 맞추므로 스프라이트만 바꿔 끼운다.
// 에셋 이름이 스킨 ID 다 (예: Berserker_Weapon_Basic, Berserker_Weapon_Red). WeaponSkinCatalog 에 등록한다.
// 인스펙터 우클릭 → Cache Sprites 로 두 폴더의 스프라이트를 끝 번호(_nnnn)로 짝지어 다시 채운다.
// 무기 폴더에서는 파일 이름이 "{에셋 이름}_nnnn" 인 것만 쓴다.

using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "WeaponSkin", menuName = "UpgradeAction/Weapon Skin")]
public class WeaponSkin : ScriptableObject
{
    [Serializable]
    public struct Frame
    {
        public Sprite body;
        public Sprite weapon;
    }

    [SerializeField] private List<Frame> frames = new List<Frame>();

    private Dictionary<Sprite, Sprite> weaponByBody;

    // 몸 프레임에 대응하는 무기 스프라이트 (없으면 null)
    public Sprite GetWeapon(Sprite body)
    {
        if (!body)
            return null;

        if (weaponByBody == null)
        {
            weaponByBody = new Dictionary<Sprite, Sprite>(frames.Count);
            foreach (var frame in frames)
            {
                if (frame.body)
                    weaponByBody[frame.body] = frame.weapon;
            }
        }

        return weaponByBody.TryGetValue(body, out var weapon) ? weapon : null;
    }

    private void OnValidate()
    {
        weaponByBody = null;
    }

#if UNITY_EDITOR
    [SerializeField] private DefaultAsset bodyFolder;
    [SerializeField] private DefaultAsset weaponFolder;

    [ContextMenu("Cache Sprites")]
    public void CacheSprites()
    {
        if (!bodyFolder || !weaponFolder)
        {
            Debug.LogError($"[WeaponSkin] {name}: bodyFolder / weaponFolder 를 지정하세요.", this);
            return;
        }

        // 무기 폴더에는 여러 스킨이 함께 있으므로 에셋 이름과 같은 접두어(예: Berserker_Weapon_Red_0001)만 쓴다
        var weapons = LoadSpritesByNumber(weaponFolder, name);
        var bodies = LoadSpritesByNumber(bodyFolder, null);

        frames.Clear();
        var missing = new List<string>();
        foreach (var pair in bodies)
        {
            if (weapons.TryGetValue(pair.Key, out var weapon))
                frames.Add(new Frame { body = pair.Value, weapon = weapon });
            else
                missing.Add(pair.Value.name);
        }

        weaponByBody = null;
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssetIfDirty(this);

        Debug.Log($"[WeaponSkin] {name}: {frames.Count}개 프레임을 짝지었습니다.", this);
        if (missing.Count > 0)
            Debug.LogWarning($"[WeaponSkin] {name}: 무기 스프라이트가 없는 프레임 {missing.Count}개 - {string.Join(", ", missing)}", this);
    }

    // 폴더 안 텍스처를 파일 이름 끝 번호(_nnnn)로 묶는다
    // Multiple 모드로 잘린 텍스처(스프라이트 이름이 _nnnn_0)도 파일 이름 기준으로 첫 스프라이트를 쓴다
    // prefix: 번호 앞부분이 이것과 같은 파일만 쓴다 (null 이면 모두)
    private static SortedDictionary<int, Sprite> LoadSpritesByNumber(DefaultAsset folder, string prefix)
    {
        var result = new SortedDictionary<int, Sprite>();
        string folderPath = AssetDatabase.GetAssetPath(folder);

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            int underscore = fileName.LastIndexOf('_');
            if (underscore < 0 || !int.TryParse(fileName.Substring(underscore + 1), out int number))
                continue;
            if (prefix != null && fileName.Substring(0, underscore) != prefix)
                continue;

            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    result[number] = sprite;
                    break;
                }
            }
        }

        return result;
    }
#endif
}
