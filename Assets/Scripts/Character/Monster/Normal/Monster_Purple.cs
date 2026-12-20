// 보라: 별 발사 (기를 모았다가 발사)

using UnityEngine;

public class Monster_Purple : Monster
{
    [SerializeField] private Transform attackPos;
    [SerializeField] private Transform effectPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new ChargedShotPattern("_ChargeEffect", effectPos, "_Attack", attackPos, 1.0f, 0.5f),
    };
}
