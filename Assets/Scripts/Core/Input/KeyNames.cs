// 화면에 보여 줄 키 이름 (방향키는 화살표, Esc, Enter, Shift ...)

public static class KeyNames
{
    // 액션의 키보드 바인딩 이름. 바인딩이 없으면 빈 문자열.
    public static string Keyboard(IKeyBindingService keyBindings, string actionName)
    {
        int index = keyBindings.FindBindingIndex(actionName, InputNames.KeyboardScheme);
        if (index < 0)
            return string.Empty;

        var binding = keyBindings.Actions.FindAction(actionName, throwIfNotFound: true).bindings[index];
        return Format(binding.effectivePath, keyBindings.GetDisplayString(actionName, index));
    }

    private static string Format(string path, string displayString)
    {
        string control = path?.Substring(path.LastIndexOf('/') + 1);
        return control switch
        {
            "leftArrow" => "←",
            "rightArrow" => "→",
            "upArrow" => "↑",
            "downArrow" => "↓",
            "escape" => "Esc",
            "enter" or "numpadEnter" => "Enter",
            "leftShift" or "rightShift" => "Shift",
            "leftCtrl" or "rightCtrl" => "Ctrl",
            "leftAlt" or "rightAlt" => "Alt",
            "backquote" => "`",
            "tab" => "Tab",
            "space" => "Space",
            _ => displayString.ToUpperInvariant(),
        };
    }
}
