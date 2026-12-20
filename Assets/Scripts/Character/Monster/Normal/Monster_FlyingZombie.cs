// 날아다니는 좀비: 폭발 투사체 (조준)

using UnityEngine;

public class Monster_FlyingZombie : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new AimedMissilePattern(attackPos, 0.7f, 0.6f),
    };
}
