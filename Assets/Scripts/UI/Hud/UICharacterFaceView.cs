// 현재 캐릭터 얼굴

using UnityEngine;
using UnityEngine.UI;

public class UICharacterFaceView : MonoBehaviour
{
    [SerializeField] private Image faceImage;

    public void SetFace(Sprite face)
    {
        if (face)
            faceImage.sprite = face;
    }
}
