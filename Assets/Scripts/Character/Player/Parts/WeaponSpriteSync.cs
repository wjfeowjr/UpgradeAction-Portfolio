// 몸 SpriteRenderer 의 현재 프레임에 맞춰 무기 스프라이트를 덮어씌운다
// Animator 는 몸에만 있고, 무기는 매 프레임 LateUpdate 에서 따라간다 (Animator 갱신 이후).
// 렌더러 on/off·색·머티리얼은 Character 가 자식 렌더러 전체에 적용하므로 여기서는 스프라이트만 다룬다.

using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class WeaponSpriteSync : MonoBehaviour
{
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private WeaponSkin skin;

    private SpriteRenderer weaponRenderer;
    private Sprite lastBody;

    public WeaponSkin Skin => skin;

    // 대시 잔상 등에서 몸·무기의 현재 프레임을 읽을 때 쓴다
    public SpriteRenderer BodyRenderer
    {
        get { ResolveRenderers(); return body; }
    }

    public SpriteRenderer WeaponRenderer
    {
        get { ResolveRenderers(); return weaponRenderer; }
    }

    private void Awake()
    {
        ResolveRenderers();
    }

    // 부모(Player)의 Awake 에서 SetSkin 이 먼저 불릴 수 있어 늦게라도 찾는다
    private void ResolveRenderers()
    {
        if (!weaponRenderer)
            weaponRenderer = GetComponent<SpriteRenderer>();
        if (!body && transform.parent)
            body = transform.parent.GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!body)
            return;

        Sprite current = body.sprite;
        if (current == lastBody)
            return;

        lastBody = current;
        Apply();
    }

    // 장비 변경 시 호출
    public void SetSkin(WeaponSkin newSkin)
    {
        skin = newSkin;
        Apply();
    }

    private void Apply()
    {
        ResolveRenderers();
        weaponRenderer.sprite = skin ? skin.GetWeapon(body ? body.sprite : null) : null;
    }

    private void Reset()
    {
        if (transform.parent)
            body = transform.parent.GetComponent<SpriteRenderer>();
    }
}
