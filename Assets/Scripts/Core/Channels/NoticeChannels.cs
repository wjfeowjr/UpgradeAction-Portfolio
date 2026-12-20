// 재화 · 획득 · 지역 알림 채널
// 게임 쪽(재화 · 아이템 · 스테이지 시스템)이 Raise 를 부르고, HUD 는 I*Events 만 구독한다.
// 부트스트랩이 등록한다. 해당 시스템을 만들 때 그쪽에서 부르게 연결한다.

using System;

// 보유 골드
public interface IGoldEvents
{
    event Action<int> GoldChanged; // 바뀐 뒤의 총액
}

public class GoldChannel : IGoldEvents
{
    public event Action<int> GoldChanged;

    public void RaiseGoldChanged(int totalGold) => GoldChanged?.Invoke(totalGold);
}

// 아이템 · 유물 획득
public interface IPickupEvents
{
    event Action<string, string, int> Acquired; // id (아이콘 이름), 표시할 이름, 개수
}

public class PickupChannel : IPickupEvents
{
    public event Action<string, string, int> Acquired;

    public void RaiseAcquired(string id, string displayName, int count) => Acquired?.Invoke(id, displayName, count);
}

// 지역 진입
public interface IPlaceEvents
{
    event Action<string> Entered; // 표시할 지역명
}

public class PlaceChannel : IPlaceEvents
{
    public event Action<string> Entered;

    public void RaiseEntered(string placeName) => Entered?.Invoke(placeName);
}
