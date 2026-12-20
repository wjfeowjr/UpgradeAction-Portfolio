// 대시 잔상: 일정 간격으로 플레이어의 몸·무기 스프라이트를 그 자리에 복사해 두고 서서히 사라지게 한다
// 템플릿(꺼 둔 자식)의 Body / Weapon SpriteRenderer 를 복제해 쓰며, 색·머티리얼·정렬은 템플릿 설정을 따른다.
// 잔상은 찍힌 월드 위치에 남는다 (이펙트 루트가 플레이어를 따라 움직여도 고정).
// 무기 스프라이트는 WeaponSpriteSync 의 LateUpdate 이후에 읽어야 같은 프레임이 되므로 실행 순서를 늦춘다.

using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class DashAfterImage : MonoBehaviour
{
    [SerializeField] private GameObject template;         // 꺼 둔 잔상 원본 (Body, Weapon 을 자식으로 가짐)
    [SerializeField] private SpriteRenderer bodyTemplate;
    [SerializeField] private SpriteRenderer weaponTemplate;
    [SerializeField] private float interval = 0.04f;      // 잔상을 찍는 간격 (초)
    [SerializeField] private float lifetime = 0.2f;       // 잔상이 사라지는 데 걸리는 시간 (초)

    private class Part
    {
        public SpriteRenderer renderer;
        public Color baseColor;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
    }

    private class Ghost
    {
        public GameObject root;
        public Part body;
        public Part weapon;
        public float startTime;
    }

    private readonly List<Ghost> ghosts = new List<Ghost>();

    private SpriteRenderer bodySource;
    private SpriteRenderer weaponSource;
    private bool isRecording;
    private float nextTime;

    // 대시 시작: 이 렌더러들을 따라 잔상을 찍는다
    public void Begin(SpriteRenderer body, SpriteRenderer weapon)
    {
        bodySource = body;
        weaponSource = weapon;
        isRecording = bodySource;
        nextTime = Time.time;   // 첫 잔상은 이번 프레임 LateUpdate 에서 (애니메이션 갱신 이후)
    }

    // 대시 끝: 더 찍지 않고, 남은 잔상은 마저 사라진다
    public void End()
    {
        isRecording = false;
    }

    private void Awake()
    {
        if (template)
            template.SetActive(false);
    }

    private void OnDisable()
    {
        // 풀로 돌아갈 때 남은 잔상을 모두 치운다
        isRecording = false;
        foreach (var ghost in ghosts)
            ghost.root.SetActive(false);
    }

    private void LateUpdate()
    {
        if (isRecording && bodySource && Time.time >= nextTime)
        {
            Capture();
            nextTime = Time.time + interval;
        }

        foreach (var ghost in ghosts)
        {
            if (!ghost.root.activeSelf)
                continue;

            float t = lifetime > 0f ? (Time.time - ghost.startTime) / lifetime : 1f;
            if (t >= 1f)
            {
                ghost.root.SetActive(false);
                continue;
            }

            Hold(ghost.body, 1f - t);
            Hold(ghost.weapon, 1f - t);
        }
    }

    private void Capture()
    {
        var ghost = GetGhost();
        if (ghost == null)
            return;

        ghost.startTime = Time.time;
        ghost.root.SetActive(true);
        Copy(ghost.body, bodySource);
        Copy(ghost.weapon, weaponSource);
        Hold(ghost.body, 1f);
        Hold(ghost.weapon, 1f);
    }

    // 원본 렌더러의 현재 스프라이트와 월드 자세를 복사한다
    private static void Copy(Part part, SpriteRenderer source)
    {
        if (part == null)
            return;

        bool visible = source && source.enabled && source.sprite;
        part.renderer.enabled = visible;
        if (!visible)
            return;

        var t = source.transform;
        part.renderer.sprite = source.sprite;
        part.renderer.flipX = source.flipX;
        part.renderer.flipY = source.flipY;
        part.position = t.position;
        part.rotation = t.rotation;
        part.scale = t.lossyScale;
    }

    // 이펙트 루트가 움직여도 찍힌 월드 자세에 고정하고, 알파를 줄인다
    private static void Hold(Part part, float alphaRate)
    {
        if (part == null || !part.renderer.enabled)
            return;

        var t = part.renderer.transform;
        t.SetPositionAndRotation(part.position, part.rotation);

        var parentScale = t.parent ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(
            SafeDivide(part.scale.x, parentScale.x),
            SafeDivide(part.scale.y, parentScale.y),
            SafeDivide(part.scale.z, parentScale.z));

        var color = part.baseColor;
        color.a *= alphaRate;
        part.renderer.color = color;
    }

    private static float SafeDivide(float a, float b) => Mathf.Approximately(b, 0f) ? a : a / b;

    // 다 사라진 잔상을 재사용하고, 없으면 템플릿을 복제한다
    private Ghost GetGhost()
    {
        foreach (var ghost in ghosts)
        {
            if (!ghost.root.activeSelf)
                return ghost;
        }

        if (!template)
            return null;

        var root = Instantiate(template, template.transform.parent);
        root.name = $"{template.name}_{ghosts.Count}";
        var created = new Ghost
        {
            root = root,
            body = CreatePart(root, bodyTemplate),
            weapon = CreatePart(root, weaponTemplate),
        };
        ghosts.Add(created);
        return created;
    }

    // 복제본에서 템플릿 렌더러와 같은 경로의 렌더러를 찾는다
    private Part CreatePart(GameObject root, SpriteRenderer source)
    {
        if (!source)
            return null;

        string path = GetPath(template.transform, source.transform);
        var found = path == null ? null : root.transform.Find(path);
        var renderer = found ? found.GetComponent<SpriteRenderer>() : null;
        if (!renderer)
            return null;

        return new Part { renderer = renderer, baseColor = source.color };
    }

    private static string GetPath(Transform root, Transform target)
    {
        var names = new List<string>();
        for (var t = target; t != root; t = t.parent)
        {
            if (!t)
                return null;
            names.Insert(0, t.name);
        }
        return string.Join("/", names);
    }
}
