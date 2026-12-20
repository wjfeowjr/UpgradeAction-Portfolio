// 경고 문구 팝업 (입력을 막지 않는다)

using Cysharp.Threading.Tasks;
using UnityEngine;

public class WarningPopup : MonoBehaviour
{
    private const float DefaultHoldTime = 1.2f;

    [SerializeField] private WarningView warningView;

    public void Show(string message, float holdTime = DefaultHoldTime)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        warningView.Show(message, holdTime).Forget();
    }
}
