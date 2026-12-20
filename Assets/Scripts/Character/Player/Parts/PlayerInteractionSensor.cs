// 플레이어가 상호작용 대상(NPC · 오브젝트)에 들어오고 나가는 것을 알린다
// Player 가 Awake 에서 붙인다. 트리거 콜백은 콜라이더가 있는 게임 오브젝트에서 받아야 하므로 같은 오브젝트에 둔다.

using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInteractionSensor : MonoBehaviour
{
    private readonly HashSet<IPlayerInteractable> touching = new HashSet<IPlayerInteractable>();
    private Player player;

    public void Init(Player owner)
    {
        player = owner;
    }

    private void OnTriggerStay2D(Collider2D col)
    {
        if (!player || !player.ControlEnabled)
            return;
        if (!col.CompareTag(GameTags.Interaction) && !col.CompareTag(GameTags.Npc))
            return;

        var target = col.GetComponent<IPlayerInteractable>();
        if (target != null && touching.Add(target))
            target.OnPlayerEnter(player);
    }

    private void OnTriggerExit2D(Collider2D col)
    {
        if (!player)
            return;

        var target = col.GetComponent<IPlayerInteractable>();
        if (target != null && touching.Remove(target))
            target.OnPlayerExit(player);
    }
}
