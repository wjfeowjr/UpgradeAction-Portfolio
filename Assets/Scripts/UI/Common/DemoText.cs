using System;
using TMPro;
using UnityEngine;

public class DemoText : MonoBehaviour
{
    [SerializeField] private TextMeshPro textMesh;

    private void OnEnable()
    {
        // 방을 떠났다 돌아오면 Start는 다시 불리지 않으므로 여기서 텍스트까지 갱신한다
        Services.Get<IPlayRecord>().RefreshBossCount();
        RefreshTalkText();
    }

    private void Start()
    {
        Services.Get<IPlayRecord>().RefreshBossCount();
        RefreshTalkText();
    }

    public void RefreshTalkText()
    {
        var record = Services.Get<IPlayRecord>();
        textMesh.text = string.Format(Services.Get<ILocalization>().GetTalk(30215), record.DefeatedBossCount, record.BossCount);
    }
}
