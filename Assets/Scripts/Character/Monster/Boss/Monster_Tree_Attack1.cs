// 나무 보스의 뿌리 공격: 소환된 뒤 자기 위쪽 방향으로 자라난다

using DG.Tweening;
using UnityEngine;

public class Monster_Tree_Attack1 : MonoBehaviour
{
    [SerializeField] private Transform[] fragmentsPos; // 사라질 때 파편이 튀는 위치
    [SerializeField] private float startDownValue;     // 시작할 때 아래로 숨겨 두는 거리

    public Transform[] FragmentsPos => fragmentsPos;

    // duration 동안 위쪽(로컬 y) 방향으로 height 만큼 자란다.
    // 회전은 소환된 다음에 적용되므로 실제 이동은 트윈이 시작될 때(다음 프레임) 계산한다.
    public void Grow(float height, float duration)
    {
        float prev = 0f;
        DOTween.To(() => prev, distance =>
            {
                transform.position += transform.up * (distance - prev);
                prev = distance;
            }, height, duration)
            .OnStart(() => transform.position -= transform.up * startDownValue)
            .SetTarget(transform);
    }

    private void OnDisable()
    {
        transform.DOKill();
    }
}
