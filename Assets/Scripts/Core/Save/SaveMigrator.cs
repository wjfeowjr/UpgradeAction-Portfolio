// 로드한 세이브를 현재 버전까지 순서대로 올린다
// 버전 사이에 마이그레이션이 없으면 구조 변경이 없었던 것으로 보고 버전만 올린다.

using System.Collections.Generic;
using UnityEngine;

public class SaveMigrator
{
    private readonly Dictionary<int, ISaveMigration> migrations = new Dictionary<int, ISaveMigration>();
    private readonly int currentVersion;

    public SaveMigrator(int currentVersion, IEnumerable<ISaveMigration> migrations)
    {
        this.currentVersion = currentVersion;

        foreach (var migration in migrations)
            this.migrations.Add(migration.FromVersion, migration);
    }

    public void Migrate(SaveData data)
    {
        if (data.version > currentVersion)
        {
            // 더 새로운 빌드에서 만든 세이브. 내리지 않고 그대로 쓴다.
            Debug.LogWarning($"[SaveMigrator] 세이브 버전({data.version})이 현재 버전({currentVersion})보다 높습니다.");
            return;
        }

        while (data.version < currentVersion)
        {
            if (migrations.TryGetValue(data.version, out ISaveMigration migration))
                migration.Apply(data);

            data.version++;
        }
    }
}
