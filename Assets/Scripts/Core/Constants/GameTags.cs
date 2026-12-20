// 태그·레이어 이름 (ProjectSettings/TagManager 와 같아야 한다)

using UnityEngine;

public static class GameTags
{
    public const string Player = "Player";
    public const string Monster = "Monster";
    public const string Ground = "Ground";
    public const string Platform = "Platform";
    public const string Npc = "Npc";
    public const string Interaction = "Interaction";
}

public static class GameLayers
{
    public static readonly int Ground = LayerMask.NameToLayer("Ground");
    public static readonly int Platform = LayerMask.NameToLayer("Platform");
    public static readonly int Player = LayerMask.NameToLayer("Player");
    public static readonly int Monster = LayerMask.NameToLayer("Monster");
    public static readonly int WallBody = LayerMask.NameToLayer("WallBody");
    public static readonly int Trap = LayerMask.NameToLayer("Trap");

    public static int Mask(params int[] layers)
    {
        int mask = 0;
        foreach (int layer in layers)
        {
            // 프로젝트에 없는 레이어(-1)는 건너뛴다
            if (layer >= 0)
                mask |= 1 << layer;
        }
        return mask;
    }
}
