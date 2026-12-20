// 디버그 콘솔 (IngameDebugConsole) - 에디터와 개발 빌드에서만 만든다
// GameBootstrap 이 Resources/Debug/DebugConsole 프리팹을 띄운다. ` 키로 열고 닫는다.
// 콘솔이 열려 있는 동안은 게임 입력(Player · UI 맵)을 꺼서, 명령어를 치는 글자가 이동 · 스킬로 들어가지 않게 한다.

#if UNITY_EDITOR || DEVELOPMENT_BUILD
using IngameDebugConsole;
using UnityEngine;
using UnityEngine.InputSystem;

public class DebugConsole : MonoBehaviour
{
    public const string ResourcePath = "Debug/DebugConsole";

    private DebugLogManager console;
    private InputActionMap[] gameMaps;

    // 콘솔 프리팹이 스스로 씬을 넘어 유지된다 (DontDestroyOnLoad)
    public static void Create(InputActionAsset actions)
    {
        var prefab = Resources.Load<DebugLogManager>(ResourcePath);
        if (!prefab)
        {
            Debug.LogWarning($"[DebugConsole] Resources/{ResourcePath} 를 찾을 수 없습니다. 디버그 콘솔 없이 진행합니다.");
            return;
        }

        var console = Instantiate(prefab);
        console.name = prefab.name;
        var host = console.gameObject.AddComponent<DebugConsole>();
        host.console = console;
        host.gameMaps = new[]
        {
            actions.FindActionMap(InputNames.PlayerMap, throwIfNotFound: true),
            actions.FindActionMap(InputNames.UIMap, throwIfNotFound: true),
        };
    }

    private void Start()
    {
        console.OnLogWindowShown += BlockGameInput;
        console.OnLogWindowHidden += RestoreGameInput;
    }

    private void OnDestroy()
    {
        if (!console)
            return;

        console.OnLogWindowShown -= BlockGameInput;
        console.OnLogWindowHidden -= RestoreGameInput;
    }

    private void BlockGameInput()
    {
        foreach (var map in gameMaps)
            map.Disable();
    }

    private void RestoreGameInput()
    {
        foreach (var map in gameMaps)
            map.Enable();
    }
}
#endif
