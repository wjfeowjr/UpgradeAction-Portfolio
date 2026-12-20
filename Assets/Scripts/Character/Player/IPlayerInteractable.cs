// 플레이어가 닿으면 반응하는 대상 (NPC, 상호작용 오브젝트)
// 태그가 Npc 또는 Interaction 인 콜라이더에 붙인다.

public interface IPlayerInteractable
{
    void OnPlayerEnter(Player player);
    void OnPlayerExit(Player player);
}
