using System;
using UnityEngine;

public class Npc_Fighter : Npc
{
    private void Start()
    {
        Flip(-1);
    }

    protected override void StartDialogue()
    {
        LookAt(Services.Get<IPlayerParty>().Current.transform.position.x);
        base.StartDialogue();
    }
}
