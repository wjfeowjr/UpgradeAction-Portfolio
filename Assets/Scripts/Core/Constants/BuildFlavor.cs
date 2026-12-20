// 빌드 종류 판별
// 데모 빌드는 Player Settings → Scripting Define Symbols 에 DEMO_BUILD 를 추가한다.

public static class BuildFlavor
{
#if DEMO_BUILD
    public const bool IsDemo = true;
#else
    public const bool IsDemo = false;
#endif

#if UNITY_EDITOR
    public const bool IsEditor = true;
#else
    public const bool IsEditor = false;
#endif
}
