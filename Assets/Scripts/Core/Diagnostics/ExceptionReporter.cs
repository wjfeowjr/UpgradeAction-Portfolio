// 조용히 죽는 예외를 드러내는 진단기
//
// 이 코드베이스는 async void 가 161 곳이고 try/catch 는 6 곳뿐이다.
// async void 안에서 예외가 나면 그 메서드는 거기서 멈추지만 게임은 계속 돌아간다.
// 몬스터가 안 나오거나 문이 안 열리는 식으로 나타나고, 재현이 어렵다.
//
// 기존 코드를 바꾸지 않고 관찰만 한다. 무엇이 실제로 실패하는지 알아야
// 어디를 UniTask + try/catch 로 바꿀지 정할 수 있다.
//
// 씬에 배치할 필요 없이 게임 시작 시 자동 등록된다(WindowFrameWatcher 와 같은 방식).

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using IngameDebugConsole;
using UnityEngine;

public static class ExceptionReporter
{
    public class Record
    {
        public string message;
        public string stackTrace;
        public int count;
        public float lastTime;
        public string scene;
    }

    // 같은 예외가 매 프레임 반복되는 경우가 많아 메시지 단위로 합친다
    private static readonly Dictionary<string, Record> records = new Dictionary<string, Record>();
    private static readonly List<Record> order = new List<Record>();

    private static bool installed;

    // 수집이 실제로 돌았는지 판단하는 근거.
    // 스크립트가 재컴파일되면 도메인 리로드로 정적 필드가 전부 초기화되므로,
    // "예외 없음" 이 "정말 없었다" 인지 "아직 수집을 안 했다" 인지 구분이 필요하다.
    private static bool playedSinceInstall;

    public static IReadOnlyList<Record> Records => order;
    public static int TotalCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        // 플레이 모드에 실제로 들어왔다는 뜻이다. Dump 에서 이 값을 근거로 쓴다.
        playedSinceInstall = true;

        if (installed)
            return;
        installed = true;

        // 1) UniTask 가 관측하지 못한 예외
        //    await 하지 않은 UniTask 에서 난 예외가 여기로 온다.
        UniTaskScheduler.UnobservedTaskException += OnUnobserved;

        // 2) 유니티가 로그로 남기는 모든 예외
        //    plain async void 의 예외는 SynchronizationContext 를 타고 여기로 온다.
        //    UniTaskScheduler 로는 안 잡히므로 이쪽이 실질적인 그물이다.
        Application.logMessageReceived += OnLogMessage;

        // 인게임 디버그 콘솔(` 키)에서 조회할 수 있게 명령을 붙인다
        DebugLogConsole.AddCommand("exceptions", "수집된 예외 목록", () => Debug.Log(Dump()));
        DebugLogConsole.AddCommand("exceptions.clear", "수집된 예외 비우기", Clear);

        Debug.Log("[ExceptionReporter] 예외 수집 시작 (` 콘솔에서 exceptions 입력)");
    }

    private static void OnUnobserved(Exception ex)
    {
        // 취소는 정상 흐름이다. 방 이동/캐릭터 교체 때 대량으로 발생한다.
        if (ex is OperationCanceledException)
            return;

        Add("[Unobserved UniTask] " + ex.Message, ex.StackTrace);
        Debug.LogError($"[Unobserved UniTask] {ex}");
    }

    private static void OnLogMessage(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception)
            return;

        // 자기 자신이 남긴 로그를 다시 집계하지 않는다
        if (message.StartsWith("[Unobserved UniTask]"))
            return;

        if (IsEditorOnly(stackTrace))
            return;

        Add(message, stackTrace);
    }

    /// <summary>
    /// 에디터 자체의 예외인지. logMessageReceived 는 게임뿐 아니라
    /// 인스펙터 리페인트 같은 에디터 내부 예외도 전달한다.
    /// UnityEditor 어셈블리는 빌드에 포함되지 않으므로 런타임에는 날 수 없는 것들이다.
    /// </summary>
    private static bool IsEditorOnly(string stackTrace)
    {
        if (string.IsNullOrEmpty(stackTrace))
            return false;

        // 우리 코드가 한 프레임이라도 끼어 있으면 게임 예외로 본다
        if (stackTrace.Contains("Assets/"))
            return false;

        return stackTrace.Contains("UnityEditor.");
    }

    private static void Add(string message, string stackTrace)
    {
        TotalCount++;

        if (records.TryGetValue(message, out var record))
        {
            record.count++;
            record.lastTime = Time.realtimeSinceStartup;
            return;
        }

        record = new Record
        {
            message = message,
            stackTrace = stackTrace,
            count = 1,
            lastTime = Time.realtimeSinceStartup,
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
        };

        records.Add(message, record);
        order.Add(record);

        // 처음 보는 예외만 눈에 띄게 남긴다. 반복은 count 로만 센다.
        //
        // 원본 스택을 반드시 함께 남긴다.
        // Debug.LogError 가 찍는 스택은 이 파일(ExceptionReporter)의 것이라
        // 예외가 실제로 어디서 났는지는 stackTrace 인자에만 들어 있다.
        Debug.LogError(
            $"[예외 최초 발생] {record.scene} / {message}"
            + Environment.NewLine + "---- 원본 스택 ----" + Environment.NewLine
            + stackTrace);
    }

    /// <summary>수집된 예외를 한 번에 본다. 인게임 디버그 콘솔이나 에디터에서 호출한다.</summary>
    public static string Dump()
    {
        if (order.Count == 0)
        {
            if (!playedSinceInstall)
                return "[ExceptionReporter] 아직 수집한 적 없음 — 재컴파일 이후 플레이 모드에 들어가지 않았다. "
                     + "플레이한 뒤 다시 확인할 것";

            return "[ExceptionReporter] 수집된 예외 없음 (수집은 정상 동작함)";
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"[ExceptionReporter] 총 {TotalCount}건 / 고유 {order.Count}종");

        foreach (var r in order)
        {
            sb.AppendLine($"  x{r.count}  ({r.scene})  {r.message}");
            if (!string.IsNullOrEmpty(r.stackTrace))
                sb.AppendLine(r.stackTrace.TrimEnd());
        }

        return sb.ToString();
    }

    public static void Clear()
    {
        records.Clear();
        order.Clear();
        TotalCount = 0;
    }
}
