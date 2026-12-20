// 소환된 오브젝트(이펙트·공격 판정·투사체)의 공통 처리
// 방향에 따른 뒤집기, 유지 시간, 소환 사운드·카메라 셰이크, 크기 특성을 담당한다.
// 데이터는 SpawnedObject.json. CombatSpawner 가 붙이고 세팅한다.

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SpawnObjectInfo
{
    public string id;
    public bool xFlip;
    public bool yFlip;
    public bool zFlip;
    public bool tracePos;
    public bool timeScale;     // true 면 게임 시간, false 면 실제 시간으로 유지 시간을 센다
    public Vector3 basicPosition;
    public Vector3 flipPosition;
    public Vector3 basicAngle;
    public Vector3 flipAngle;
    public float objectTime;   // 0 이면 스스로 사라지지 않는다 (시전자가 정리한다)
    public List<string> soundList = new List<string>();
    public float soundVolume;
    public Vector2 cameraShake;
    public float shakeTime;
}

public class SpawnedObject : MonoBehaviour
{
    [SerializeField] private SpawnObjectInfo info;

    private BoxCollider2D boxCollider;
    private Vector2 defaultBoxOffset;
    private CircleCollider2D circleCollider;
    private Vector2 defaultCircleOffset;
    private Vector3 defaultScale;
    private Vector3 defaultAngle;

    private float dir;
    private float elapsed;

    public float ObjectTime => info?.objectTime ?? 0;
    public bool TracePos => info != null && info.tracePos;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider)
            defaultBoxOffset = boxCollider.offset;

        circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider)
            defaultCircleOffset = circleCollider.offset;

        defaultScale = transform.localScale;
        defaultAngle = transform.eulerAngles;
    }

    private void Update()
    {
        if (info == null || info.objectTime == 0)
            return;

        elapsed += info.timeScale ? Time.deltaTime : Time.unscaledDeltaTime;
        if (elapsed >= info.objectTime)
            gameObject.SetActive(false);
    }

    public void Setup(SpawnedObjectData data, float dirX)
    {
        info = new SpawnObjectInfo
        {
            id = data.id,
            xFlip = data.xFlip,
            yFlip = data.yFlip,
            zFlip = data.zFlip,
            tracePos = data.tracePos,
            timeScale = data.timeScale,
            basicPosition = ParseVector3(data.basicPosition),
            flipPosition = ParseVector3(data.flipPosition),
            basicAngle = ParseVector3(data.basicAngle),
            flipAngle = ParseVector3(data.flipAngle),
            objectTime = data.objectTime,
            soundVolume = data.soundVolume,
            cameraShake = TableParse.Vector2(data.cameraShake),
            shakeTime = data.shakeTime,
        };

        foreach (string sound in (data.sound ?? string.Empty).Split(';'))
        {
            if (!string.IsNullOrWhiteSpace(sound))
                info.soundList.Add(sound);
        }

        dir = dirX;
    }

    // 소환 직후 호출. 방향 뒤집기와 소환 연출을 적용한다.
    public void Activate(ISoundPlayer sound, ICameraShaker shaker)
    {
        elapsed = 0;

        bool flipped = dir < 0;
        float x = info.xFlip && flipped ? -defaultScale.x : defaultScale.x;
        float y = info.yFlip && flipped ? -defaultScale.y : defaultScale.y;
        float z = info.zFlip && flipped ? -defaultScale.z : defaultScale.z;

        // 풀 재사용 시 이전 회전이 남지 않도록 확정한다
        transform.eulerAngles = defaultAngle;
        transform.localScale = new Vector3(x, y, z);

        ApplyChildOffset(flipped);

        // 테이블의 soundVolume 을 쓴다. 0 이면 기본값
        float volume = info.soundVolume > 0 ? info.soundVolume : SoundVolume.Default;
        foreach (string soundId in info.soundList)
            sound.Play(soundId, volume);

        if (info.cameraShake != Vector2.zero)
            shaker.Shake(info.cameraShake.x, info.cameraShake.y, info.shakeTime);
    }

    // 크기 특성
    public void ApplyAttributes(ISkillAttributeQuery attributes)
    {
        foreach (var upgrade in attributes.GetUpgrades(info.id))
        {
            if (upgrade.upgradeId == AttributeIds.SizeUp)
                transform.localScale *= 1 + upgrade.upgradeValue * 0.01f;
        }
    }

    #region 월드 오브젝트 · UI 용 (서비스를 직접 꺼낸다)

    // ignoreRepeatLimit: 짧은 간격으로 같은 소리를 거르지 않는다
    public void Activate(bool ignoreRepeatLimit = false)
    {
        var sound = Services.Get<ISoundPlayer>();
        Activate(ignoreRepeatLimit ? new RepeatSoundPlayer(sound) : sound, Services.Get<ICameraShaker>());
    }

    private sealed class RepeatSoundPlayer : ISoundPlayer
    {
        private readonly ISoundPlayer inner;
        public RepeatSoundPlayer(ISoundPlayer inner) => this.inner = inner;

        public void Play(string soundId, float volumeScale = SoundVolume.Default, bool ignoreRepeatLimit = false)
            => inner.Play(soundId, volumeScale, true);
    }

    #endregion

    // 첫 번째 자식(그래픽)의 위치·각도를 방향에 맞춘다
    private void ApplyChildOffset(bool flipped)
    {
        if (transform.childCount == 0)
            return;

        var child = transform.GetChild(0);

        if (info.flipPosition != Vector3.zero)
        {
            if (!flipped && info.basicPosition != Vector3.zero)
                child.localPosition = info.basicPosition;
            else if (flipped)
                child.localPosition = info.flipPosition;
        }

        if (info.flipAngle != Vector3.zero)
        {
            child.localEulerAngles = flipped ? info.flipAngle : info.basicAngle;

            // 콜라이더 오프셋도 좌우 대칭으로
            float sign = flipped ? -1 : 1;
            if (boxCollider)
                boxCollider.offset = new Vector2(defaultBoxOffset.x * sign, defaultBoxOffset.y);
            if (circleCollider)
                circleCollider.offset = new Vector2(defaultCircleOffset.x * sign, defaultCircleOffset.y);
        }
    }

    private static Vector3 ParseVector3(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Vector3.zero;

        var parts = text.Split(',');
        return new Vector3(
            TableParse.Float(parts[0]),
            parts.Length > 1 ? TableParse.Float(parts[1]) : 0,
            parts.Length > 2 ? TableParse.Float(parts[2]) : 0);
    }
}
