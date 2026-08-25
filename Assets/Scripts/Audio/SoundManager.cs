using System.Collections.Generic;
using UnityEngine;

public class SoundManager : Singleton<SoundManager>
{
    private AudioSource myAudioSource;
    private readonly Dictionary<string, AudioClip> soundDic = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayTime = new Dictionary<string, float>();
    private readonly float minInterval = 0.05f; // 최소 0.05초 간격으로 제한

    // 클립 목록은 SoundCatalog 에셋이 들고 있다. 씬에는 이 참조 한 줄만 남는다.
    [SerializeField] private SoundCatalog catalog;

    protected override void Awake()
    {
        base.Awake();
        myAudioSource = GetComponent<AudioSource>();

        if (!catalog)
        {
            Debug.LogError("SoundManager 에 SoundCatalog 가 연결되지 않았습니다.");
            return;
        }

        foreach (var sound in catalog.Clips)
        {
            string soundName = sound.name;
            if (soundDic.ContainsKey(soundName))
            {
                Debug.LogError(soundName);
                continue;
            }
            soundDic.Add(soundName, sound);
        }
    }

    public void PlaySound(string uniqueId, bool ignoreSoundCondition = false, float volumeScale = 0.8f)
    {
        if (!myAudioSource || string.IsNullOrWhiteSpace(uniqueId) || !soundDic.ContainsKey(uniqueId))
            return;
        
        float now = Time.time;

        if (!ignoreSoundCondition)
        {
            if (lastPlayTime.TryGetValue(uniqueId, out float t) && now - t < minInterval)
                return;
            
            lastPlayTime[uniqueId] = now;
        }
        myAudioSource.PlayOneShot(soundDic[uniqueId], volumeScale);
    }
}
