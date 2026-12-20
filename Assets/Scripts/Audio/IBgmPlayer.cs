// 배경음 재생
// 방 · 아레나 · 타이틀 같은 쪽은 이 인터페이스만 부른다.

public interface IBgmPlayer
{
    // 재생 중인 곡 ID. 없으면 null
    string Current { get; }
    bool IsPlaying { get; }

    // 다른 곡으로 바꾼다. immediately 가 false 면 앞 곡을 줄이고 잠시 쉰 뒤 시작한다.
    // 빈 ID 를 넘기면 앞 곡만 줄이고 멈춘다.
    void Play(string bgmId, bool immediately = false);

    // 멈춘 곡을 다시 튼다 (기존 Play)
    void Resume();

    // 같은 곡을 처음부터 (기존 ReplayBgm)
    void Restart();

    // 바로 멈춘다
    void Stop();

    // duration 초에 걸쳐 줄이고 멈춘다 (기존 DelayStop)
    void FadeOut(float duration = BgmConst.DefaultFadeOut);
}

public static class BgmConst
{
    // 기존 DelayStop(0.1f): 볼륨 0.4 를 0.1초마다 0.1씩 줄였다 → 0.4초
    public const float DefaultFadeOut = 0.4f;
}

public class NullBgmPlayer : IBgmPlayer
{
    public string Current => null;
    public bool IsPlaying => false;
    public void Play(string bgmId, bool immediately = false) { }
    public void Resume() { }
    public void Restart() { }
    public void Stop() { }
    public void FadeOut(float duration = BgmConst.DefaultFadeOut) { }
}
