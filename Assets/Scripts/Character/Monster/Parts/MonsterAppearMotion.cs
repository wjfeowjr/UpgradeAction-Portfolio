// 몬스터 등장 연출: 세로로 늘어났다가 줄어들며 나타난다. 등장 이미지(appearMotions)는 함께 흐려진다.
// Monster 가 Awake 에서 만든다. 언제 할지는 Monster.PlayAppear 가 정한다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class MonsterAppearMotion
{
    private const float Stretch = 2.6f;
    private const float ShrinkSpeed = 25f;
    private const float FadeSpeed = 20f;

    private readonly Transform animatorTransform;
    private readonly SpriteRenderer[] motions;
    private readonly Vector3 defaultScale;

    public MonsterAppearMotion(Transform animatorTransform, SpriteRenderer[] motions)
    {
        this.animatorTransform = animatorTransform;
        this.motions = motions;
        defaultScale = animatorTransform.localScale;
    }

    // 끝까지 했으면 true. 등장 이미지가 없거나 취소되면 false (어느 쪽이든 원래 모습으로 되돌린다)
    public async UniTask<bool> Play(CancellationToken ct)
    {
        if (motions == null || motions.Length == 0)
            return false;

        animatorTransform.localScale = new Vector3(defaultScale.x, defaultScale.y * Stretch, defaultScale.z);
        foreach (var motion in motions)
        {
            motion.gameObject.SetActive(true);
            motion.color = Color.white;
        }

        float yScale = animatorTransform.localScale.y;
        float alpha = 1f;
        while (yScale > defaultScale.y)
        {
            yScale -= ShrinkSpeed * defaultScale.y * Time.deltaTime;
            alpha -= FadeSpeed * Time.deltaTime;
            animatorTransform.localScale = new Vector3(animatorTransform.localScale.x, yScale, 1);
            foreach (var motion in motions)
            {
                var color = motion.color;
                color.a = alpha;
                motion.color = color;
            }

            if (!await Wait.NextFrame(ct))
            {
                Hide();
                return false;
            }
        }

        Hide();
        return true;
    }

    private void Hide()
    {
        animatorTransform.localScale = defaultScale;
        if (motions == null)
            return;

        foreach (var motion in motions)
            motion.gameObject.SetActive(false);
    }
}
