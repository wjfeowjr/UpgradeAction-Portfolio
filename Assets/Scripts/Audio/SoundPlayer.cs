// 효과음 재생기
// AudioSource 여러 개를 돌려 쓰며, 모두 믹서의 SFX 그룹으로 출력한다.
//
// 기존과 같은 점: 클립 이름으로 찾는다. 같은 소리는 0.05초 안에 다시 울리지 않는다.
// 기존보다 나아진 점:
//  - 같은 클립은 동시에 MaxVoicesPerClip 개까지만 울린다. 넘치면 가장 오래된 것을 끊는다 (몰려 맞을 때 소리가 뭉개지지 않게).
//  - 재생 간격을 실제 시간으로 잰다 (슬로우 모션 중에도 간격이 늘어나지 않는다).
//  - 없는 ID 는 한 번만 경고한다 (오타를 찾기 쉽게).

using System.Collections.Generic;
using UnityEngine;

public class SoundPlayer : ISoundPlayer
{
    private const float RepeatInterval = 0.05f;
    private const int VoiceCount = 24;
    private const int MaxVoicesPerClip = 4;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayTime = new Dictionary<string, float>();
    private readonly HashSet<string> reportedMissing = new HashSet<string>();
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly float[] voiceStartTime = new float[VoiceCount];

    public SoundPlayer(SoundCatalog catalog, GameObject host)
    {
        foreach (var clip in catalog.Clips)
        {
            if (!clip)
                continue;

            if (!clips.TryAdd(clip.name, clip))
                Debug.LogWarning($"[SoundPlayer] 같은 이름의 클립이 있습니다: {clip.name}");
        }

        for (int i = 0; i < VoiceCount; i++)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = catalog.SfxGroup;
            voices[i] = source;
        }
    }

    public void Play(string soundId, float volumeScale = SoundVolume.Default, bool ignoreRepeatLimit = false)
    {
        if (string.IsNullOrWhiteSpace(soundId))
            return;

        if (!clips.TryGetValue(soundId, out var clip))
        {
            if (reportedMissing.Add(soundId))
                Debug.LogWarning($"[SoundPlayer] 사운드를 찾을 수 없습니다: {soundId}");
            return;
        }

        float now = Time.unscaledTime;
        if (!ignoreRepeatLimit)
        {
            if (lastPlayTime.TryGetValue(soundId, out float last) && now - last < RepeatInterval)
                return;

            lastPlayTime[soundId] = now;
        }

        int index = PickVoice(clip);
        var voice = voices[index];
        voice.Stop();
        voice.clip = clip;
        voice.volume = volumeScale;
        voice.Play();
        voiceStartTime[index] = now;
    }

    // 같은 클립이 이미 꽉 찼으면 그중 가장 오래된 것, 아니면 빈 것, 빈 것도 없으면 전체에서 가장 오래된 것
    private int PickVoice(AudioClip clip)
    {
        int sameCount = 0;
        int oldestSame = -1;
        int idle = -1;
        int oldest = 0;

        for (int i = 0; i < VoiceCount; i++)
        {
            var voice = voices[i];
            if (!voice.isPlaying)
            {
                if (idle < 0)
                    idle = i;
                continue;
            }

            if (voice.clip == clip)
            {
                sameCount++;
                if (oldestSame < 0 || voiceStartTime[i] < voiceStartTime[oldestSame])
                    oldestSame = i;
            }

            if (voiceStartTime[i] < voiceStartTime[oldest])
                oldest = i;
        }

        if (sameCount >= MaxVoicesPerClip)
            return oldestSame;

        return idle >= 0 ? idle : oldest;
    }
}
