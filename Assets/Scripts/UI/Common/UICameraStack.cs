// 팝업 캔버스를 그리는 UI 카메라를 씬의 메인 카메라 위에 겹쳐 그린다 (URP 카메라 스택)
// 팝업 캔버스를 카메라 기준으로 그려야 팝업 안의 파티클 이펙트(특성 구매 등)가 보인다.
// 씬이 바뀔 때마다 새 메인 카메라의 스택에 자신을 넣는다.

using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Camera))]
public class UICameraStack : MonoBehaviour
{
    private Camera uiCamera;

    private void Awake()
    {
        uiCamera = GetComponent<Camera>();
        uiCamera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        AttachToMain();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToMain();
    }

    private void AttachToMain()
    {
        var main = Camera.main;
        if (!main || main == uiCamera)
            return;

        var stack = main.GetUniversalAdditionalCameraData().cameraStack;
        if (!stack.Contains(uiCamera))
            stack.Add(uiCamera);
    }
}
