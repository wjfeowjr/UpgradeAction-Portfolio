// ExceptionReporter 가 모은 예외를 에디터 메뉴에서 본다.
// 인게임 디버그 콘솔(` 키, 에디터 · 개발 빌드)의 exceptions 명령과 같은 내용이다.

using UnityEditor;
using UnityEngine;

public static class ExceptionReporterMenu
{
    [MenuItem("Tools/예외 목록/보기 _F11")]
    private static void Show()
    {
        Debug.Log(ExceptionReporter.Dump());
    }

    [MenuItem("Tools/예외 목록/비우기")]
    private static void Clear()
    {
        ExceptionReporter.Clear();
        Debug.Log("[ExceptionReporter] 비웠다");
    }
}
