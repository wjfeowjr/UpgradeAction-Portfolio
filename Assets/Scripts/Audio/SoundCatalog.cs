// 효과음 · 배경음 클립 목록과 각각 출력할 믹서 그룹
// 에셋은 Resources/Catalog/SoundCatalog 에 둔다 (GameBootstrap 이 불러온다).
// 인스펙터 우클릭 → Cache Sounds 로 다시 채운다.
//  - 효과음: Assets/Sound 아래 (배경음 폴더 제외)
//  - 배경음: Assets/Sound/BGM 아래
// 클립 이름이 그대로 ID 다 (테이블의 sound 칸, 코드의 상수).
// 클립의 Preload Audio Data 가 꺼져 있으므로 목록에 있어도 재생 전까지는 소리 데이터를 올리지 않는다.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "SoundCatalog", menuName = "UpgradeAction/Sound Catalog")]
public class SoundCatalog : ScriptableObject
{
    public const string ResourcePath = "Catalog/SoundCatalog";
    private const string SoundFolder = "Assets/Sound";
    private const string BgmFolder = "Assets/Sound/BGM";
    private static readonly string[] SfxExcludeFolders = { BgmFolder, "Assets/Sound/TempBgm" };

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private List<AudioClip> clips = new List<AudioClip>();
    [SerializeField] private List<AudioClip> bgmClips = new List<AudioClip>();

    public AudioMixer Mixer => mixer;
    public AudioMixerGroup SfxGroup => sfxGroup;
    public AudioMixerGroup BgmGroup => bgmGroup;
    public IReadOnlyList<AudioClip> Clips => clips;
    public IReadOnlyList<AudioClip> BgmClips => bgmClips;

#if UNITY_EDITOR
    [ContextMenu("Cache Sounds")]
    public void CacheSounds()
    {
        Collect(clips, SoundFolder, SfxExcludeFolders);
        Collect(bgmClips, BgmFolder, System.Array.Empty<string>());

        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssetIfDirty(this);
        Debug.Log($"[SoundCatalog] 효과음 {clips.Count}개, 배경음 {bgmClips.Count}개를 등록했습니다.");
    }

    private static void Collect(List<AudioClip> target, string folder, string[] excludeFolders)
    {
        target.Clear();

        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (IsExcluded(path, excludeFolders))
                continue;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip)
                target.Add(clip);
        }
    }

    private static bool IsExcluded(string path, string[] excludeFolders)
    {
        foreach (string folder in excludeFolders)
        {
            if (path.StartsWith(folder + "/"))
                return true;
        }
        return false;
    }
#endif
}
