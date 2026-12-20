// 설정 [키보드] 페이지: 동작 15개의 키 변경 · 기본값 · 뒤로
// 키 항목은 2열 격자, 맨 아래 포션 · 기본값 · 뒤로는 한 줄씩이다.
// 결정을 누르면 새 키를 기다린다. Esc · Enter 는 취소. 다른 동작이 쓰던 키면 서로 맞바꾼다 (IKeyBindingService).

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class KeySettingView : PopupPageView
{
    private const int Cols = 2;

    // 격자 순서대로 (동작, 이름 Talk)
    private static readonly (string action, int talk)[] Keys =
    {
        (InputNames.MoveLeft, 30035),
        (InputNames.MoveRight, 30036),
        (InputNames.MoveUp, 30037),
        (InputNames.MoveDown, 30038),
        (InputNames.MiniMap, 30039),
        (InputNames.CharacterInfo, 30040),
        (InputNames.Attack, 30041),
        (InputNames.Jump, 30042),
        (InputNames.Dash, 30043),
        (InputNames.ChangeCharacter, 30044),
        (InputNames.Skill1, 30045),
        (InputNames.Skill2, 30046),
        (InputNames.Skill3, 30047),
        (InputNames.Skill4, 30048),
        (InputNames.Potion, 30071),
    };

    [SerializeField] private KeySettingFrame leftKey;
    [SerializeField] private KeySettingFrame rightKey;
    [SerializeField] private KeySettingFrame upKey;
    [SerializeField] private KeySettingFrame downKey;
    [SerializeField] private KeySettingFrame miniMapKey;
    [SerializeField] private KeySettingFrame characterInfoKey;
    [SerializeField] private KeySettingFrame attackKey;
    [SerializeField] private KeySettingFrame jumpKey;
    [SerializeField] private KeySettingFrame dashKey;
    [SerializeField] private KeySettingFrame changeCharacterKey;
    [SerializeField] private KeySettingFrame skillKey1;
    [SerializeField] private KeySettingFrame skillKey2;
    [SerializeField] private KeySettingFrame skillKey3;
    [SerializeField] private KeySettingFrame skillKey4;
    [SerializeField] private KeySettingFrame potionKey;
    [SerializeField] private ExpansionUiObject[] defaultButtons; // [0] 기본값, [1] 뒤로

    private IKeyBindingService keyBindings;
    private KeySettingFrame[] keyFrames;
    private MenuCursor cursor;
    private CancellationTokenSource rebinding;
    private int rebindEndFrame = -1;

    private int PotionIndex => keyFrames.Length - 1;
    private int DefaultIndex => keyFrames.Length;
    private int BackIndex => keyFrames.Length + 1;

    protected override void Awake()
    {
        base.Awake();
        keyBindings = Services.Get<IKeyBindingService>();
        keyFrames = new[]
        {
            leftKey, rightKey, upKey, downKey, miniMapKey, characterInfoKey, attackKey, jumpKey,
            dashKey, changeCharacterKey, skillKey1, skillKey2, skillKey3, skillKey4, potionKey,
        };

        var grid = new ExpansionUiObject[keyFrames.Length + defaultButtons.Length];
        keyFrames.CopyTo(grid, 0);
        defaultButtons.CopyTo(grid, keyFrames.Length);
        cursor = new MenuCursor(grid);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Set(0);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        CancelRebinding();
    }

    protected override void HandleInput()
    {
        // 키를 기다리는 중, 그리고 키 입력이 끝난 그 프레임에는 (같은 Esc · Enter 로) 메뉴가 움직이지 않는다
        if (rebinding != null)
        {
            if (input.Submit)
                CancelRebinding();
            return;
        }
        if (Time.frameCount == rebindEndFrame)
            return;

        if (input.Up)
            Navigate(0, -1);
        if (input.Down)
            Navigate(0, 1);
        if (input.Left)
            Navigate(-1, 0);
        if (input.Right)
            Navigate(1, 0);
        if (input.Submit)
            Submit();
        if (input.Cancel)
            Back();
    }

    private void Navigate(int dirX, int dirY)
    {
        int index = cursor.Index;
        int next;

        if (index >= PotionIndex)
        {
            // 포션 · 기본값 · 뒤로는 세로 한 줄. 좌우로는 움직이지 않는다.
            if (dirX != 0)
                return;

            if (index == PotionIndex)
                next = dirY > 0 ? DefaultIndex : PotionIndex - Cols;
            else if (index == DefaultIndex)
                next = dirY > 0 ? BackIndex : PotionIndex;
            else
                next = dirY > 0 ? 0 : DefaultIndex; // 뒤로 → 맨 위로
        }
        else if (index < Cols && dirY < 0)
        {
            next = BackIndex; // 맨 윗줄에서 위로 → 뒤로
        }
        else
        {
            // 2열 격자 (포션 줄까지 포함. 포션 오른쪽 칸은 기본값 버튼이다)
            int rows = (DefaultIndex + Cols) / Cols;
            int col = (index % Cols + dirX + Cols) % Cols;
            int row = (index / Cols + dirY + rows) % rows;
            next = row * Cols + col;
        }

        cursor.Set(next);
        PlayMove();
    }

    private void Submit()
    {
        if (cursor.Index == DefaultIndex)
        {
            keyBindings.ResetAll();
            RefreshKeys();
            PlaySelect();
        }
        else if (cursor.Index == BackIndex)
        {
            Back();
        }
        else
        {
            Rebind(cursor.Index).Forget();
        }
    }

    private async UniTaskVoid Rebind(int index)
    {
        string action = Keys[index].action;
        int bindingIndex = keyBindings.FindBindingIndex(action, InputNames.KeyboardScheme);
        if (bindingIndex < 0)
            return;

        rebinding = new CancellationTokenSource();
        keyFrames[index].SetWaiting();
        PlaySelect();

        bool changed = false;
        try
        {
            changed = await keyBindings.RebindAsync(action, bindingIndex, rebinding.Token);
        }
        finally
        {
            rebinding.Dispose();
            rebinding = null;
            rebindEndFrame = Time.frameCount;
        }

        // 맞바꾼 다른 항목도 바뀌었을 수 있으니 전부 다시 쓴다
        if (this)
            RefreshKeys();
        if (changed)
            PlaySelect();
    }

    private void CancelRebinding()
    {
        rebinding?.Cancel();
    }

    protected override void RefreshTexts()
    {
        RefreshKeys();
        defaultButtons[0].SetText(Talk(TalkDefault));
        defaultButtons[1].SetText(Talk(TalkBack));
    }

    private void RefreshKeys()
    {
        for (int i = 0; i < keyFrames.Length; i++)
            keyFrames[i].SetData(Talk(Keys[i].talk), KeyNames.Keyboard(keyBindings, Keys[i].action));
    }
}
