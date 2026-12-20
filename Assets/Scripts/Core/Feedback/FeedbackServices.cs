// 전투 연출 서비스 - 사운드, 카메라 셰이크, 데미지 숫자
// 전투 코드는 이 인터페이스만 부른다. 실제 구현은 해당 시스템(오디오, 카메라, UI)을 만들 때 교체한다.
// 그 전까지는 아무것도 하지 않는 Null 구현이 등록된다.

using UnityEngine;

public static class SoundVolume
{
    public const float Default = 0.8f;
}

public interface ISoundPlayer
{
    // ignoreRepeatLimit: 짧은 간격으로 같은 소리를 거르지 않는다
    void Play(string soundId, float volumeScale = SoundVolume.Default, bool ignoreRepeatLimit = false);
}

public interface ICameraShaker
{
    void Shake(float amountX, float amountY, float duration);
}

public enum EDamageText
{
    Normal,
    Critical,
    Additional, // 감전 추가 피해
    Dot,        // 화상 등 지속 피해
    Heal,
}

public interface IDamageTextSpawner
{
    // victim: 맞은 쪽 진영. 아군이 맞았을 때와 적이 맞았을 때 색이 다르다.
    void Show(Vector3 position, int value, EDamageText kind, Faction victim);
}

public class NullSoundPlayer : ISoundPlayer
{
    public void Play(string soundId, float volumeScale = SoundVolume.Default, bool ignoreRepeatLimit = false) { }
}

public class NullDamageTextSpawner : IDamageTextSpawner
{
    public void Show(Vector3 position, int value, EDamageText kind, Faction victim) { }
}
