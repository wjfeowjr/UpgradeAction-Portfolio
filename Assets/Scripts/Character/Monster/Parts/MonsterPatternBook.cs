// 몬스터 패턴의 런타임 상태와 고르는 규칙
// - 패턴마다 쿨타임이 차야 쓸 수 있고, 플레이어가 그 패턴의 범위 안에 있어야 한다.
// - 지금 페이지(체력 구간)에 들어 있는 패턴만 후보다. 우선순위가 -1 이면 쓰지 않는다.
// - 후보가 여럿이면 우선순위가 가장 높은 것, 모두 같으면 그중 무작위.
// - 패턴 사이에는 공통 쿨타임(globalCoolTime)이 있다.

using System.Collections.Generic;
using UnityEngine;

public class MonsterPatternBook
{
    private class PatternState
    {
        public bool inRange;   // 플레이어가 공격 범위 안
        public bool ready;     // 쿨타임이 다 찼다
        public float timer;    // 쿨타임 경과
    }

    private readonly List<PatternState> states = new List<PatternState>();
    private readonly List<int> candidates = new List<int>();
    private MonsterProfile profile;
    private float globalTimer;

    public int Page { get; private set; }
    public int Count => states.Count;
    public bool GlobalReady => globalTimer >= profile.GlobalCoolTime;

    public void Init(MonsterProfile monsterProfile)
    {
        profile = monsterProfile;
        states.Clear();
        for (int i = 0; i < profile.PatternCount; i++)
            states.Add(new PatternState());

        Page = 0;
        globalTimer = 0;
    }

    public bool InRange(int index) => index >= 0 && index < states.Count && states[index].inRange;
    public void SetInRange(int index, bool inRange) => states[index].inRange = inRange;

    public void ClearRanges()
    {
        foreach (var state in states)
            state.inRange = false;
    }

    public void Tick(float deltaTime)
    {
        if (globalTimer < profile.GlobalCoolTime)
            globalTimer = Mathf.Min(profile.GlobalCoolTime, globalTimer + deltaTime);

        for (int i = 0; i < states.Count; i++)
        {
            var state = states[i];
            float coolTime = profile.CoolTimes[i];
            if (state.timer < coolTime)
            {
                state.timer += deltaTime;
                continue;
            }

            state.timer = coolTime;
            state.ready = true;
        }
    }

    // 등장 · 깨어날 때: 첫 패턴은 firstCoolTime 만큼 빨리, 나머지는 쿨타임 절반부터
    public void ResetForAppear()
    {
        for (int i = 0; i < states.Count; i++)
        {
            float coolTime = profile.CoolTimes[i];
            states[i].timer = i == 0 ? coolTime - profile.FirstCoolTime : coolTime * 0.5f;
            states[i].ready = false;
        }
    }

    // 호버링 도약이 끝났을 때: 도약 직후 바로 공격하지 않도록 잠깐 비운다
    public void ResetAfterLeap(float delay)
    {
        for (int i = 0; i < states.Count; i++)
        {
            states[i].timer = profile.CoolTimes[i] - delay;
            states[i].ready = false;
        }
    }

    // 다시 생성될 때
    public void ResetForSpawn()
    {
        foreach (var state in states)
        {
            state.inRange = false;
            state.ready = false;
            state.timer = 0;
        }
        globalTimer = 0;
        Page = 0;
    }

    // 무력화 회복 등에서 공통 쿨타임만 비운다
    public void ResetGlobal()
    {
        globalTimer = 0;
    }

    // 패턴을 끝까지 썼을 때: 그 패턴과 공통 쿨타임이 다시 돈다
    public void Finish(int index)
    {
        states[index].ready = false;
        states[index].timer = 0;
        globalTimer = 0;
    }

    // 남은 체력 % 로 페이지를 정한다 (기준 이하인 마지막 페이지)
    public void UpdatePage(int hpPercent)
    {
        if (profile.Pages.Count <= 1)
            return;

        for (int i = 0; i < profile.Pages.Count; i++)
        {
            if (hpPercent <= profile.Pages[i].hpPercent)
                Page = i;
        }
    }

    // 지금 쓸 패턴. 없으면 -1.
    public int Select()
    {
        if (!GlobalReady || profile.Pages.Count == 0)
            return -1;

        candidates.Clear();
        var pagePatterns = profile.Pages[Mathf.Min(Page, profile.Pages.Count - 1)].patterns;
        for (int i = 0; i < states.Count; i++)
        {
            if (!Contains(pagePatterns, i))
                continue;

            if (profile.Priorities[i] > -1 && states[i].ready && states[i].inRange)
                candidates.Add(i);
        }

        if (candidates.Count == 0)
            return -1;
        if (candidates.Count == 1)
            return candidates[0];

        // 우선순위가 하나라도 다르면 가장 높은 것(같으면 앞의 것), 모두 같으면 무작위
        int best = candidates[0];
        int bestPriority = profile.Priorities[best];
        bool allSame = true;
        foreach (int index in candidates)
        {
            int priority = profile.Priorities[index];
            if (priority == bestPriority)
                continue;

            allSame = false;
            if (priority > bestPriority)
            {
                bestPriority = priority;
                best = index;
            }
        }

        return allSame ? candidates[Random.Range(0, candidates.Count)] : best;
    }

    private static bool Contains(IReadOnlyList<int> list, int value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
                return true;
        }
        return false;
    }
}
