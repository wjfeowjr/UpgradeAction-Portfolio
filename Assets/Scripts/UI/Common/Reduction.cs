using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Reduction : MonoBehaviour
{
    [SerializeField] private float delay;
    [SerializeField] private float speed;
    [SerializeField] private Vector3 startScale;
    [SerializeField] private Vector3 endScale;
    private CancellationTokenSource reductionCancellation;

    public async UniTaskVoid PlayReduction()
    {
        // 오브젝트가 파괴되면 함께 취소된다 (씬 전환 중에 돌던 축소가 파괴된 transform 을 건드리지 않게)
        reductionCancellation?.Cancel();
        reductionCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        transform.localScale = startScale;

        float scaleX = startScale.x;
        float scaleY = startScale.y;
        float scaleZ = startScale.z;

        if (!await Wait.Seconds(delay, reductionCancellation.Token))
            return;

        while(scaleX > endScale.x || scaleY > endScale.y || scaleZ > endScale.z)
        {
            if (scaleX > endScale.x)
                scaleX -= speed * Time.deltaTime;
            if (scaleY > endScale.y)
                scaleY -= speed * Time.deltaTime;
            if (scaleZ > endScale.z)
                scaleZ -= speed * Time.deltaTime;

            transform.localScale = new Vector3(scaleX, scaleY, scaleZ);

            if (!await Wait.NextFrame(reductionCancellation.Token))
                return;
        }        
    }

    public void Stop()
    {
        reductionCancellation?.Cancel();
    }
    
    public void StopAndReset()
    {
        reductionCancellation?.Cancel();
        transform.localScale = startScale;
    }
}
