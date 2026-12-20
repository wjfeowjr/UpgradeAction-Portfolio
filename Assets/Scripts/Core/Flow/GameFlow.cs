// 시간 배속 관리
// 시간 정지는 "누가 멈춰달라고 했는지"를 집합으로 들고 있어서, 팝업이 겹쳐도 마지막 요청이 풀릴 때만 재개된다.
// 슬로우모션(저스트 카운터 등)은 BaseTimeScale 로 다루며, 정지 중에는 정지가 우선한다.

using System.Collections.Generic;
using UnityEngine;

public interface IGameFlow
{
    float BaseTimeScale { get; set; }
    bool IsTimeStopped { get; }
    void StopTime(object owner);
    void ResumeTime(object owner);
}

public class GameFlow : IGameFlow
{
    private readonly HashSet<object> timeHolders = new HashSet<object>();
    private float baseTimeScale = 1f;

    public bool IsTimeStopped => timeHolders.Count > 0;

    public float BaseTimeScale
    {
        get => baseTimeScale;
        set
        {
            baseTimeScale = Mathf.Max(0.01f, value);
            Apply();
        }
    }

    public void StopTime(object owner)
    {
        if (owner != null && timeHolders.Add(owner))
            Apply();
    }

    public void ResumeTime(object owner)
    {
        if (owner != null && timeHolders.Remove(owner))
            Apply();
    }

    // 씬 전환처럼 상태를 통째로 되돌릴 때 (요청자가 파괴되어 풀지 못한 정지도 여기서 정리된다)
    public void ClearAll()
    {
        timeHolders.Clear();
        baseTimeScale = 1f;
        Apply();
    }

    private void Apply()
    {
        Time.timeScale = timeHolders.Count > 0 ? 0f : baseTimeScale;
    }
}
