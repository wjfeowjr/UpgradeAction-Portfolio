// UIAtlas 에서 이름으로 스프라이트를 찾는다 (스킬 아이콘 · 캐릭터 얼굴 등)
// SpriteAtlas.GetSprite 는 부를 때마다 새 Sprite 를 만들므로 한 번 찾은 것은 들고 있는다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

public class UISpriteSource
{
    private const string FaceSuffix = "_Face";

    private readonly SpriteAtlas[] atlases;
    private readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // 여러 아틀라스를 앞에서부터 찾는다 (방 배경 · 아이템)
    public UISpriteSource(params SpriteAtlas[] atlases)
    {
        this.atlases = atlases;
    }

    // 없으면 null
    public Sprite Get(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName) || atlases == null)
            return null;

        if (cache.TryGetValue(spriteName, out var sprite))
            return sprite;

        foreach (var atlas in atlases)
        {
            if (atlas && (sprite = atlas.GetSprite(spriteName)))
                break;
        }
        if (!sprite)
            Debug.LogWarning($"[UISpriteSource] 아틀라스에 {spriteName} 이(가) 없습니다.");

        cache[spriteName] = sprite;
        return sprite;
    }

    public Sprite Face(string characterId) => Get(characterId + FaceSuffix);
}
