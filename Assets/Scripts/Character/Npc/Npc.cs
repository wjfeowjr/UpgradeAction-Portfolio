// NPC
// 말을 걸면: 첫 대화({id}_First) → 퀘스트 클리어 대화 → 첫마디(startDialog, 한 번) 뒤 선택지.
// 선택지가 Open_ 으로 시작하면 상점을 연다. 대사 진행은 IDialoguePlayer 가 한다.
// 연출(에어본 · 착지 · EpisodeMove)에 쓰이므로 Character 를 상속한다. 연출 · Room 이 쓰는 기능은 Npc.Production.cs.

using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 퀘스트 클리어 대화가 끝난 뒤 NPC 별 후속 연출
interface IQuestClearAction
{
    public UniTask QuestClearAction();
}

public partial class Npc : Character
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private const string FirstSuffix = "_First";
    private const string OpenPrefix = "Open_";

    public override Faction Faction => Faction.Npc;

    [Tooltip("Npc.json 의 id. 비우면 오브젝트 이름")]
    [SerializeField] private string npcId;

    // 인스펙터 연결을 빠뜨려도 같은 오브젝트에서 찾아 쓴다.
    [SerializeField] private InteractionController interaction;

    private GameTables tables;
    private readonly HashSet<string> triggers = new HashSet<string>();
    private NpcDirectory directory;
    private INpcProgress progress;
    private IDialoguePlayer dialogue;
    private IItemInventory items;
    private IPopupService popups;
    private bool greeted;

    public string Id => string.IsNullOrEmpty(npcId) ? name : npcId;

    public InteractionController Interaction
    {
        get
        {
            if (!interaction)
                interaction = GetComponent<InteractionController>();
            return interaction;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        tables = Services.Get<GameTables>();
        directory = Services.Get<NpcDirectory>();
        progress = Services.Get<INpcProgress>();
        dialogue = Services.Get<IDialoguePlayer>();
        items = Services.Get<IItemInventory>();
        popups = Services.Get<IPopupService>();

        // NPC 마다 애니메이터가 달라 없는 트리거가 있다 (발판에서 떨어질 때의 JumpDown 등)
        if (animator)
        {
            foreach (var parameter in animator.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Trigger)
                    triggers.Add(parameter.name);
            }
        }

        if (tables.GetNpc(Id) == null)
            Debug.LogWarning($"[Npc] Npc.json 에 {Id} 가 없습니다.", this);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        directory.Add(this);
    }

    protected override void OnDisable()
    {
        directory.Remove(this);
        base.OnDisable();
    }

    protected override void Update()
    {
        if (isDie || stats.Current.hp <= 0 || !Production.ControlEnabled)
            return;

        base.Update();
    }

    private async UniTask Talk()
    {
        Interaction.ReduceInteractionObject();
        Production.Restart();
        var ct = Production.Token;
        Production.ControlEnabled = false;

        bool handedOff = false;
        try
        {
            if (!progress.IsFirstDialogFinished(Id))
            {
                handedOff = await dialogue.PlayGroup(Id + FirstSuffix, this, ct);
                progress.FinishFirstDialog(Id);
                Services.Get<ISaveService>().Save();
            }
            else if (IsQuestReadyToClear())
            {
                handedOff = await dialogue.PlayGroup(tables.GetNpc(Id).questClearChoice, this, ct);
                if (!handedOff)
                    RestoreControl();
                if (TryGetComponent(out IQuestClearAction clearAction))
                    await clearAction.QuestClearAction();
                handedOff = true; // 조작은 위에서 돌려줬다
            }
            else
            {
                handedOff = await TalkWithChoices(ct);
            }
        }
        finally
        {
            // 방 연출로 넘어갔으면 조작은 연출이 돌려준다
            if (!handedOff)
                RestoreControl();
        }
    }

    private async UniTask<bool> TalkWithChoices(CancellationToken ct)
    {
        var data = tables.GetNpc(Id);
        if (data != null && !string.IsNullOrWhiteSpace(data.startDialog) && !greeted)
        {
            await dialogue.PlayLine(data.startDialog, this, ct);
            greeted = true;
        }

        string choiceId = await Choose(ct);
        if (string.IsNullOrEmpty(choiceId))
            return false;

        if (choiceId.StartsWith(OpenPrefix))
        {
            await OpenStore(choiceId.Substring(OpenPrefix.Length), ct);
            return false;
        }
        return await dialogue.PlayGroup(choiceId, this, ct);
    }

    // 지금 대화 키에 맞는 선택지를 띄우고 고른 id 를 돌려준다 (닫거나 선택지가 없으면 null)
    private async UniTask<string> Choose(CancellationToken ct)
    {
        if (!Interaction.SpawnInteractionSelect(Id))
            return null;

        var picked = new UniTaskCompletionSource<string>();
        Interaction.SetActionInteractionSelect(id => picked.TrySetResult(id), () => picked.TrySetResult(null));
        using (ct.Register(() => picked.TrySetResult(null)))
        {
            string id = await picked.Task;
            Interaction.ActiveInteractionSelect(false);
            return id;
        }
    }

    private async UniTask OpenStore(string storeId, CancellationToken ct)
    {
        bool closed = false;
        popups.OpenStore(storeId, () => closed = true);
        await Wait.Until(() => closed, ct);
    }

    // 재료를 다 모았고, 아직 클리어 대화를 하지 않았다 (클리어 묶음 첫 줄의 키가 꺼져 있다)
    private bool IsQuestReadyToClear()
    {
        var data = tables.GetNpc(Id);
        if (data == null || string.IsNullOrWhiteSpace(data.questClearChoice))
            return false;

        var ids = TableParse.Split(data.questItemId);
        if (ids.Length == 0)
            return false;

        var lines = tables.GetDialogueGroup(data.questClearChoice);
        if (lines.Count == 0 || string.IsNullOrWhiteSpace(lines[0].checkKey) || progress.GetKey(Id, lines[0].checkKey))
            return false;

        var counts = TableParse.Split(data.questItemCount);
        for (int i = 0; i < ids.Length; i++)
        {
            int need = i < counts.Length ? TableParse.Int(counts[i], 0, Id) : 0;
            if (items.CountOf(ids[i]) < need)
                return false;
        }
        return true;
    }

    private void RestoreControl()
    {
        Production.ControlEnabled = true;
        if (Interaction)
            Interaction.IsPlayerTouch = false;
        var current = Services.Get<IPlayerParty>().Current;
        if (current)
            current.Body.WakeUp();
    }

    protected override void StateSetting(ENormalState changeNormalState, string triggerName, string animId)
    {
        normalState = changeNormalState;
        if (!string.IsNullOrEmpty(triggerName) && triggers.Contains(triggerName))
            animator.SetTrigger(triggerName);
    }

    protected override void StateCheck() { }
    protected override void StateRecovery() { }
}
