// 지금 씬에 있는 NPC 목록 (대사의 말하는 사람 · 자세를 id 로 찾는다)
// Npc 가 켜질 때 등록하고 꺼질 때 뺀다.

using System.Collections.Generic;

public interface INpcDirectory
{
    // 없으면 null
    Npc Find(string npcId);
}

public class NpcDirectory : INpcDirectory
{
    private readonly Dictionary<string, Npc> npcs = new Dictionary<string, Npc>();

    public Npc Find(string npcId) => npcId != null && npcs.TryGetValue(npcId, out var npc) && npc ? npc : null;

    public void Add(Npc npc) => npcs[npc.Id] = npc;

    public void Remove(Npc npc)
    {
        if (npcs.TryGetValue(npc.Id, out var current) && current == npc)
            npcs.Remove(npc.Id);
    }
}
