// 석탄: 주먹질

using UnityEngine;

public class Monster_Coal : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new StrikePattern("_Attack", attackPos, 0.45f, 0.5f),
    };
}
