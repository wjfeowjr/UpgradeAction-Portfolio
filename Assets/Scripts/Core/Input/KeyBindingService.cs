// Input System 기반 키 바인딩
// 기본 키는 InputActionAsset 에 있고, 사용자가 바꾼 것만 오버라이드로 저장한다.
// 오버라이드 전체를 JSON 하나로 ISettingsStore 에 저장한다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyBindingService : IKeyBindingService, IDisposable
{
    // 리바인딩 중 이 키를 누르면 취소된다
    private const string CancelPath = "<Keyboard>/escape";

    // 메뉴 확인 키는 지정할 수 없다 (Enter 를 누르면 키 변경이 취소된다)
    private const string EnterPath = "<Keyboard>/enter";
    private const string NumpadEnterPath = "<Keyboard>/numpadEnter";

    private readonly ISettingsStore store;

    public InputActionAsset Actions { get; }

    public event Action BindingsChanged;

    public KeyBindingService(InputActionAsset sourceAsset, ISettingsStore store)
    {
        // 원본 에셋에 런타임 상태가 남지 않도록 복제본을 쓴다
        Actions = UnityEngine.Object.Instantiate(sourceAsset);
        this.store = store;

        Load();
    }

    public void Dispose()
    {
        Actions.Disable();
        UnityEngine.Object.Destroy(Actions);
    }

    public int FindBindingIndex(string actionName, string scheme, string compositePart = null)
    {
        InputAction action = GetAction(actionName);
        var bindings = action.bindings;

        for (int i = 0; i < bindings.Count; i++)
        {
            InputBinding binding = bindings[i];
            if (binding.isComposite)
                continue;

            if (!InputBinding.MaskByGroup(scheme).Matches(binding))
                continue;

            if (compositePart != null && !string.Equals(binding.name, compositePart, StringComparison.OrdinalIgnoreCase))
                continue;

            return i;
        }

        return -1;
    }

    public string GetDisplayString(string actionName, int bindingIndex)
    {
        return GetAction(actionName).GetBindingDisplayString(bindingIndex);
    }

    public async UniTask<bool> RebindAsync(string actionName, int bindingIndex, CancellationToken cancellationToken)
    {
        InputAction action = GetAction(actionName);
        InputBinding target = action.bindings[bindingIndex];
        string previousPath = target.effectivePath;
        string scheme = GetScheme(target);

        // 리바인딩 중에는 액션이 꺼져 있어야 한다
        bool wasEnabled = action.enabled;
        action.Disable();

        var completion = new UniTaskCompletionSource<bool>();
        var operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithBindingGroup(scheme)
            .WithControlsHavingToMatchPath(scheme == InputNames.GamepadScheme ? "<Gamepad>" : "<Keyboard>")
            .WithCancelingThrough(CancelPath)
            .WithControlsExcluding(EnterPath)
            .WithControlsExcluding(NumpadEnterPath)
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(_ => completion.TrySetResult(true))
            .OnCancel(_ => completion.TrySetResult(false));

        bool completed;
        try
        {
            operation.Start();
            using (cancellationToken.Register(() => operation.Cancel()))
                completed = await completion.Task;
        }
        finally
        {
            operation.Dispose();
            if (wasEnabled)
                action.Enable();
        }

        if (!completed)
            return false;

        SwapIfDuplicated(action, bindingIndex, previousPath);
        Save();
        return true;
    }

    public void ResetBinding(string actionName, int bindingIndex)
    {
        GetAction(actionName).RemoveBindingOverride(bindingIndex);
        Save();
    }

    public void ResetAll()
    {
        Actions.RemoveAllBindingOverrides();
        Save();
    }

    private void Load()
    {
        string json = store.GetString(PrefsKeys.KeyBindings, string.Empty);
        if (string.IsNullOrEmpty(json))
            return;

        try
        {
            Actions.LoadBindingOverridesFromJson(json);
        }
        catch (Exception e)
        {
            // 저장된 값이 깨졌으면 기본 키로 시작한다
            Debug.LogError($"[KeyBindingService] 키 설정 로드 실패, 기본값 사용: {e}");
            Actions.RemoveAllBindingOverrides();
        }
    }

    private void Save()
    {
        store.SetString(PrefsKeys.KeyBindings, Actions.SaveBindingOverridesAsJson());
        store.Flush();
        BindingsChanged?.Invoke();
    }

    // 새로 지정한 키를 같은 스킴의 다른 바인딩이 쓰고 있으면, 그 바인딩에 이전 키를 넘겨준다
    private void SwapIfDuplicated(InputAction changedAction, int changedIndex, string previousPath)
    {
        InputBinding changed = changedAction.bindings[changedIndex];
        string newPath = changed.effectivePath;
        string scheme = GetScheme(changed);

        foreach (InputAction action in changedAction.actionMap.actions)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (action == changedAction && i == changedIndex)
                    continue;

                InputBinding other = bindings[i];
                if (other.isComposite || GetScheme(other) != scheme)
                    continue;

                if (!string.Equals(other.effectivePath, newPath, StringComparison.OrdinalIgnoreCase))
                    continue;

                action.ApplyBindingOverride(i, previousPath);
                return;
            }
        }
    }

    private static string GetScheme(InputBinding binding)
    {
        if (InputBinding.MaskByGroup(InputNames.GamepadScheme).Matches(binding))
            return InputNames.GamepadScheme;

        return InputNames.KeyboardScheme;
    }

    private InputAction GetAction(string actionName)
    {
        InputAction action = Actions.FindAction(actionName, throwIfNotFound: false);
        if (action == null)
            throw new ArgumentException($"[KeyBindingService] 액션을 찾을 수 없습니다: {actionName}", nameof(actionName));

        return action;
    }
}
