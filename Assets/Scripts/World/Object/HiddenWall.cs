// 숨은 벽
// 평소에는 지형처럼 보이고, 플레이어가 닿아 있는 동안 반투명해져 뒤의 숨은 공간이 비친다.
// 몸으로 막지 않는다 (타일맵 콜라이더는 트리거). 지나가면 숨은 공간으로 들어간다.
// 타일맵 색으로 표식을 준다 (모든 숨은 벽이 같은 색을 써야 플레이어가 규칙을 배운다).

using DG.Tweening;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap), typeof(TilemapCollider2D))]
public class HiddenWall : MonoBehaviour
{
    [SerializeField] private float revealAlpha = 0.35f; // 닿아 있는 동안의 알파값
    [SerializeField] private float fadeDuration = 0.3f;

    private Tilemap tilemap;
    private Tween fadeTween;
    private int touchCount; // 플레이어 콜라이더가 여러 개일 수 있다

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        GetComponent<TilemapCollider2D>().isTrigger = true;
    }

    private void OnDestroy()
    {
        fadeTween?.Kill();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayerBody(other))
            return;

        touchCount++;
        if (touchCount == 1)
            Fade(revealAlpha);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayerBody(other) || touchCount == 0)
            return;

        touchCount--;
        if (touchCount == 0)
            Fade(1f);
    }

    // 플레이어 몸통만 (공격 판정 등 트리거 콜라이더는 무시)
    private static bool IsPlayerBody(Collider2D other) => !other.isTrigger && other.CompareTag(GameTags.Player);

    private void Fade(float targetAlpha)
    {
        fadeTween?.Kill();
        fadeTween = DOTween.To(() => tilemap.color.a, SetAlpha, targetAlpha, fadeDuration);
    }

    private void SetAlpha(float alpha)
    {
        var color = tilemap.color;
        color.a = alpha;
        tilemap.color = color;
    }
}
