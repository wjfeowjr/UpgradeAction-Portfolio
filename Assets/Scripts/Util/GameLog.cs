// 개발용 로그
//
// Unity 의 Debug.Log 는 빌드에서 자동으로 제거되지 않는다.
// 출시 빌드에서도 호출되고, 인자로 넘긴 문자열도 그대로 만들어진다.
//
//     Debug.Log($"상위 판정이 존재함: {normalState}");
//
// 이 한 줄은 로그를 끄더라도 문자열 보간 비용이 남는다.
// 전투 중 반복 호출되는 자리에서는 그대로 GC 부담이 된다.
//
// [Conditional] 은 조건이 맞지 않으면 '호출 자체'를 컴파일 단계에서 지운다.
// 인자 계산도 함께 사라지므로 문자열이 만들어지지 않는다.
//
// 에디터와 개발 빌드에서만 살아있고, 출시 빌드에서는 완전히 사라진다.
//
// 경고와 오류(Debug.LogWarning / Debug.LogError)는 출시 빌드에서도 남겨야 하므로
// 이 유틸을 거치지 않고 그대로 쓴다.

using System.Diagnostics;
using UnityEngine;

public static class GameLog
{
    [Conditional("UNITY_EDITOR")]
    [Conditional("DEVELOPMENT_BUILD")]
    public static void Info(object message)
    {
        UnityEngine.Debug.Log(message);
    }
}
