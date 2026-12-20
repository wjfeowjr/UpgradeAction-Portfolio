// 캐릭터가 올라타 함께 움직이는 발판 (움직이는 발판, 엘리베이터 등이 구현한다)

using System;
using UnityEngine;

public interface IMovingPlatform
{
    Vector2 Velocity { get; }
    PlatformObject PlatformObject { get; } // 발판 콜라이더와 높이. 매 프레임 높이가 갱신된다.
}

// 발판 콜라이더와 "이 높이보다 위에 있으면 충돌을 되살린다"는 기준 높이
[Serializable]
public class PlatformObject
{
    public Collider2D collider;
    public float height;
}
