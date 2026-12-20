// 좌우로 값을 바꾸는 설정 항목의 공통 부분: 양옆 화살표가 바깥쪽으로 살짝 오가며 움직인다.

using DG.Tweening;
using UnityEngine;

public abstract class OptionFrame : ExpansionUiObject
{
    [SerializeField] private Transform leftArrow;
    [SerializeField] private Transform rightArrow;
    [SerializeField] private float arrowOffset = 8f;
    [SerializeField] private float arrowDuration = 0.4f;

    private Vector3 leftOrigin;
    private Vector3 rightOrigin;

    protected virtual void Awake()
    {
        leftOrigin = leftArrow.localPosition;
        rightOrigin = rightArrow.localPosition;
    }

    protected virtual void OnEnable()
    {
        Bounce(leftArrow, leftOrigin, -arrowOffset);
        Bounce(rightArrow, rightOrigin, arrowOffset);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopBounce(leftArrow, leftOrigin);
        StopBounce(rightArrow, rightOrigin);
    }

    private void Bounce(Transform arrow, Vector3 origin, float offset)
    {
        arrow.localPosition = origin;
        arrow.DOLocalMoveX(origin.x + offset, arrowDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true);
    }

    private static void StopBounce(Transform arrow, Vector3 origin)
    {
        arrow.DOKill();
        arrow.localPosition = origin;
    }
}
