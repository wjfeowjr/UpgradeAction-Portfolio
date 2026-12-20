// 월드 UI 오브젝트 풀. ObjectPool 과 같고, 인스턴스를 UI 캔버스 아래에 만든다.

using System.Collections.Generic;
using UnityEngine;

public class WorldUIPool : ObjectPool, IWorldUIPool
{
    public WorldUIPool(IEnumerable<GameObject> prefabs, Transform canvasRoot) : base(prefabs, canvasRoot) { }
}
