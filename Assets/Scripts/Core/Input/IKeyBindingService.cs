// 키 바인딩 관리 - 조회, 리바인딩, 저장, 초기화

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.InputSystem;

public interface IKeyBindingService
{
    InputActionAsset Actions { get; }

    // 바인딩이 바뀌면 발생한다 (리바인딩, 초기화)
    event Action BindingsChanged;

    // 액션의 특정 스킴 바인딩 인덱스. Move 같은 컴포지트는 part(up/down/left/right)로 찾는다. 없으면 -1.
    int FindBindingIndex(string actionName, string scheme, string compositePart = null);

    // 설정 화면 표시용 키 이름
    string GetDisplayString(string actionName, int bindingIndex);

    // 입력을 기다렸다가 바인딩을 바꾼다. 취소되면 false.
    // 다른 액션이 이미 그 키를 쓰고 있으면 두 바인딩을 맞바꾼다.
    UniTask<bool> RebindAsync(string actionName, int bindingIndex, CancellationToken cancellationToken);

    void ResetBinding(string actionName, int bindingIndex);
    void ResetAll();
}
