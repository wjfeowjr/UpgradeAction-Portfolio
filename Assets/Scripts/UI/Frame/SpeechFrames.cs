// 말풍선을 월드 UI 풀에서 꺼낸다
// SpawnedObject 테이블에 있는 말풍선은 수명 · 따라다니기 설정을 붙인다.

using UnityEngine;

public static class SpeechFrames
{
    public static SpeechFrame Spawn(string frameName)
    {
        var speechFrame = Services.Get<IWorldUIPool>().Spawn(frameName, Vector2.zero).GetComponent<SpeechFrame>();

        var objectData = Services.Get<GameTables>().GetSpawnedObject(frameName);
        if (objectData == null)
            return speechFrame;

        var spawnedObject = speechFrame.GetComponent<SpawnedObject>();
        if (!spawnedObject)
            spawnedObject = speechFrame.gameObject.AddComponent<SpawnedObject>();

        spawnedObject.Setup(objectData, 1f);
        spawnedObject.Activate();

        if (spawnedObject.TracePos && !speechFrame.GetComponent<Trace>())
            speechFrame.gameObject.AddComponent<Trace>();

        return speechFrame;
    }
}
