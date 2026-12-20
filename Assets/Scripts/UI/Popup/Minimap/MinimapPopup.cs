// 미니맵. 방향키로 미니맵 카메라를 움직이고, 결정 키로 체크 표시를 찍고, 미니맵 · 취소 키로 닫는다.
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class MinimapRequest
{
    public Transform camera;            // 움직일 미니맵 카메라
    public Rect limits;                 // 카메라가 움직일 수 있는 범위
    public Action check;                // 체크 표시 찍기 · 지우기
    public Action closed;
}

public class MinimapPopup : PopupBase
{
    private const int TalkCheck = 30101;
    private const int TalkClose = 30102;
    private const float FadeTime = 0.1f;
    private const float MoveSpeed = 60f;

    [SerializeField] private PopupMinimapView minimapView;

    private MinimapRequest request;
    private bool isClosing;
    private readonly bool[] atLimit = new bool[4];

    public void Open(MinimapRequest minimap)
    {
        // 꺼져 있던 팝업은 켜야 Awake 가 돌아 서비스를 받는다
        gameObject.SetActive(true);
        request = minimap;
        isClosing = false;
        minimapView.SetMinimapText(
            string.Format(localization.GetTalk(TalkCheck), KeyInput.Name(InputNames.Submit)),
            string.Format(localization.GetTalk(TalkClose), KeyInput.Name(InputNames.Cancel)));
        minimapView.SetMinimapActive(true);
        FadeOpen(FadeTime, timeStop: true, playSound: false).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete || isClosing)
            return;

        MoveCamera(input.Navigate);

        if (input.Submit)
            request.check?.Invoke();

        if (input.Minimap || input.Cancel)
        {
            isClosing = true;
            CloseAsync().Forget();
        }
    }

    // 시간이 멈춰 있으므로 실제 시간으로 움직인다. 끝에 닿은 방향은 화살표를 숨긴다.
    private void MoveCamera(Vector2 direction)
    {
        var camera = request.camera;
        var pos = camera.position;
        var limits = request.limits;

        if (direction.x < 0f && pos.x > limits.xMin || direction.x > 0f && pos.x < limits.xMax)
            camera.Translate(new Vector2(Mathf.Sign(direction.x), 0f) * (MoveSpeed * Time.unscaledDeltaTime));
        if (direction.y > 0f && pos.y < limits.yMax || direction.y < 0f && pos.y > limits.yMin)
            camera.Translate(new Vector2(0f, Mathf.Sign(direction.y)) * (MoveSpeed * Time.unscaledDeltaTime));

        atLimit[0] = pos.x <= limits.xMin;
        atLimit[1] = pos.x >= limits.xMax;
        atLimit[2] = pos.y >= limits.yMax;
        atLimit[3] = pos.y <= limits.yMin;
        minimapView.LimitAction(atLimit);
    }

    private async UniTaskVoid CloseAsync()
    {
        await FadeClose(FadeTime, playSound: false);
        request.closed?.Invoke();
    }
}
