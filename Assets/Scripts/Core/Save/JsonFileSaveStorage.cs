// JSON 파일 저장소
// 원자적 쓰기: .tmp 에 먼저 쓰고 File.Replace 로 교체하며, 직전 파일은 .bak 으로 남긴다.
// 쓰기 도중 크래시가 나도 원본이 깨지지 않고, 원본이 깨졌으면 .bak 으로 복구한다.

using System;
using System.IO;
using System.Text;
using UnityEngine;

public class JsonFileSaveStorage : ISaveStorage
{
    private const string TempExtension = ".tmp";
    private const string BackupExtension = ".bak";

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly string directory;

    public JsonFileSaveStorage(string directory)
    {
        this.directory = directory;
    }

    public bool Exists(string name)
    {
        return File.Exists(GetPath(name));
    }

    public void Write<T>(string name, T data)
    {
        try
        {
            Directory.CreateDirectory(directory);

            // JsonUtility 는 public 필드와 [SerializeField] 필드만 직렬화한다
            string json = JsonUtility.ToJson(data, prettyPrint: true);

            string path = GetPath(name);
            string tempPath = path + TempExtension;

            File.WriteAllText(tempPath, json, Utf8NoBom);

            if (File.Exists(path))
                File.Replace(tempPath, path, path + BackupExtension);
            else
                File.Move(tempPath, path); // 최초 저장은 원본이 없어서 Replace 불가
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileSaveStorage] 저장 실패 ({name}): {e}");
        }
    }

    public bool TryRead<T>(string name, out T data)
    {
        string path = GetPath(name);

        if (TryReadFile(path, out data))
            return true;

        // 원본이 없거나 깨졌으면 직전 저장본으로 복구
        if (TryReadFile(path + BackupExtension, out data))
        {
            Debug.LogWarning($"[JsonFileSaveStorage] 원본 로드 실패, 백업으로 복구 ({name})");
            return true;
        }

        return false;
    }

    public void Delete(string name)
    {
        try
        {
            string path = GetPath(name);

            // 백업/임시 파일도 지운다. 남겨두면 TryRead 의 백업 복구로 지운 세이브가 되살아난다.
            DeleteIfExists(path);
            DeleteIfExists(path + BackupExtension);
            DeleteIfExists(path + TempExtension);
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileSaveStorage] 삭제 실패 ({name}): {e}");
        }
    }

    public void Copy(string srcName, string dstName)
    {
        try
        {
            string srcPath = GetPath(srcName);
            if (!File.Exists(srcPath))
                return;

            string dstPath = GetPath(dstName);

            // 대상 슬롯의 이전 백업이 남아 있으면 복사본이 깨졌을 때 엉뚱한 데이터로 복구되므로 지운다
            DeleteIfExists(dstPath + BackupExtension);
            File.Copy(srcPath, dstPath, overwrite: true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileSaveStorage] 복사 실패 ({srcName} → {dstName}): {e}");
        }
    }

    private string GetPath(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("세이브 이름이 비어 있습니다.", nameof(name));

        if (!name.EndsWith(SaveConst.Extension, StringComparison.OrdinalIgnoreCase))
            name += SaveConst.Extension;

        return Path.Combine(directory, name);
    }

    private static bool TryReadFile<T>(string path, out T data)
    {
        data = default;

        try
        {
            if (!File.Exists(path))
                return false;

            string json = File.ReadAllText(path, Encoding.UTF8);
            data = JsonUtility.FromJson<T>(json);
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogError($"[JsonFileSaveStorage] 로드 실패 ({path}): {e}");
            return false;
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
