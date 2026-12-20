// 캐릭터 교체 요청: Idle · Move 면 바로, Jump 면 누른 지 잠시 뒤에, 그 밖의 상태(공격 · 스킬 등)면 그 상태가 끝날 때까지 기다린다
// 조건이 갖춰지면 Requested 를 알린다. 실제 교체(활성화 · 위치)는 PlayerParty 가 한다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;

public class CharacterSwap
{
    private const float AirChangeDelay = 0.1f; // 점프 중 교체까지

    private readonly Countdown airDelay = new Countdown(AirChangeDelay);
    private readonly Func<ENormalState> currentState;
    private bool isChanging;

    public event Action<bool> WaitingChanged; // 바로 교체하지 못해 기다리는 중인지 (UI)
    public event Action Requested;            // 교체 조건이 갖춰졌을 때

    public CharacterSwap(Func<ENormalState> currentState)
    {
        this.currentState = currentState;
    }

    public void Tick(float deltaTime) => airDelay.Tick(deltaTime);

    // change: 교체 스킬의 상태 (쿨타임)
    public async UniTaskVoid Request(PlayerSkillState change, CancellationToken ct)
    {
        if (change == null || !change.cooldown.IsReady || isChanging)
            return;

        airDelay.Restart();
        isChanging = true;

        if (!CanChangeNow())
            WaitingChanged?.Invoke(true);

        if (!await Wait.Until(CanChangeNow, ct))
        {
            isChanging = false;
            return;
        }

        WaitingChanged?.Invoke(false);
        isChanging = false;
        change.cooldown.Use();
        Requested?.Invoke();
    }

    private bool CanChangeNow()
    {
        var state = currentState();
        return state is ENormalState.Idle or ENormalState.Move
               || (state == ENormalState.Jump && airDelay.Ready);
    }
}
