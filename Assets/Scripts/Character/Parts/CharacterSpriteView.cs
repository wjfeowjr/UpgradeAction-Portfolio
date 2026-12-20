// 캐릭터 스프라이트 연출: 피격 플래시, 흔들기, 깜빡이다 사라지기, 표시 켜고 끄기
// Character 가 Awake 에서 만든다. 언제 연출할지는 Character 가 정하고, 여기서는 보이는 것만 바꾼다.

using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class CharacterSpriteView
{
    private readonly GameObject owner;
    private readonly Transform animatorTransform; // 흔들기 대상 (스프라이트들의 부모)
    private readonly SpriteRenderer[] renderers;
    private readonly Material[] defaultMaterials;
    private readonly Material hitMaterial;        // 맞았을 때 잠깐 바꿔 끼울 머티리얼 (없으면 플래시 안 함)
    private readonly Vector3 originPos;

    public IReadOnlyList<SpriteRenderer> Renderers => renderers;

    public CharacterSpriteView(GameObject owner, Transform animatorTransform, Material hitMaterial)
    {
        this.owner = owner;
        this.animatorTransform = animatorTransform;
        this.hitMaterial = hitMaterial;

        renderers = owner.GetComponentsInChildren<SpriteRenderer>();
        defaultMaterials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            defaultMaterials[i] = renderers[i].sharedMaterial;

        originPos = animatorTransform ? animatorTransform.localPosition : Vector3.zero;
    }

    // 좌우로 range 안에서 무작위로 흔든다 (매 프레임 부르면 떨린다)
    public void Shake(float range)
    {
        float x = Random.Range(originPos.x - range, originPos.x + range);
        animatorTransform.localPosition = new Vector3(x, 0, 0);
    }

    public void ResetPosition()
    {
        if (animatorTransform)
            animatorTransform.localPosition = originPos;
    }

    public void SetVisible(bool visible)
    {
        foreach (var renderer in renderers)
            renderer.enabled = visible;
    }

    // 투명하게 만든 색을 되돌린다
    public void ResetColor()
    {
        foreach (var renderer in renderers)
            renderer.color = Color.white;
    }

    // 맞았을 때 잠깐 하얗게
    public void Flash(CancellationToken ct)
    {
        if (!hitMaterial || !owner.activeSelf)
            return;

        FlashRoutine(ct).Forget();
    }

    private async UniTaskVoid FlashRoutine(CancellationToken ct)
    {
        foreach (var renderer in renderers)
            renderer.sharedMaterial = hitMaterial;

        // 비활성화로 취소돼도 원래 머티리얼로 되돌린다
        await Wait.Seconds(CombatConst.HitFlashSecond, ct);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i])
                renderers[i].sharedMaterial = defaultMaterials[i];
        }
    }

    // 깜빡인다. 끝까지 깜빡였으면 true, 취소됐으면 false
    public async UniTask<bool> Blink(CancellationToken ct)
    {
        for (int i = 0; i < CombatConst.BlinkCount; i++)
        {
            SetVisible(false);
            if (!await Wait.Seconds(CombatConst.BlinkSecond, ct))
                return false;

            SetVisible(true);
            if (!await Wait.Seconds(CombatConst.BlinkSecond, ct))
                return false;
        }
        return true;
    }
}
