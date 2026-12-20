// 박쥐: 음파 (조준 투사체)

using UnityEngine;

public class Monster_Bat : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new AimedMissilePattern(attackPos, 0.7f, 0.6f),
    };
}
