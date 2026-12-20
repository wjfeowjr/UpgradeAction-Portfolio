// 서비스 레지스트리
// GameBootstrap 이 인터페이스 타입으로 등록하고, 사용하는 쪽은 인터페이스로만 꺼낸다.
// 등록은 부트스트랩 한 곳에서만 한다. 여기에 로직을 두지 않는다.

using System;
using System.Collections.Generic;

public static class Services
{
    private static readonly Dictionary<Type, object> registry = new Dictionary<Type, object>();

    public static void Register<T>(T service) where T : class
    {
        if (service == null)
            throw new ArgumentNullException(nameof(service));

        registry[typeof(T)] = service;
    }

    public static T Get<T>() where T : class
    {
        if (registry.TryGetValue(typeof(T), out object service))
            return (T)service;

        throw new InvalidOperationException($"[Services] {typeof(T).Name} 가 등록되지 않았습니다.");
    }

    public static bool TryGet<T>(out T service) where T : class
    {
        if (registry.TryGetValue(typeof(T), out object found))
        {
            service = (T)found;
            return true;
        }

        service = null;
        return false;
    }

    // 씬에 딸린 서비스(RoomManager 등)가 사라질 때. 그사이 다른 것이 등록됐으면 그대로 둔다
    public static void Unregister<T>(T service) where T : class
    {
        if (registry.TryGetValue(typeof(T), out object found) && ReferenceEquals(found, service))
            registry.Remove(typeof(T));
    }

    public static void Clear()
    {
        registry.Clear();
    }
}
