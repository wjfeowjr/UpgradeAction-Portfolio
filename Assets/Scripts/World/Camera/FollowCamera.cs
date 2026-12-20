// 메인 카메라 추적 (Main Camera 에 붙인다)
// 현재 캐릭터를 따라간다. 캐릭터가 교체되면 새 캐릭터로 대상을 바꾼다.
// 대상이 여유 범위(margin)를 벗어나면 부드럽게(smooth) 따라가고, 이동 제한 안에 머문다.
// 이동 제한은 두 가지다.
//  - 구역 제한: 이 구역 밖이 화면에 보이지 않게 한다. 매 프레임 화면 크기를 반영하므로 줌해도 맞다. (CameraBounds)
//  - 중심 제한: 카메라 중심 좌표의 범위를 직접 준다.
// 화면 흔들림은 ICameraShakeSource 에서 받아 더한다. 위치는 0.01 단위로 반올림한다 (미세한 떨림 방지).

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    private const float PixelRound = 100f;

    [SerializeField] private Transform target;

    [Header("배경 (카메라 자식)")]
    [SerializeField] private SpriteRenderer bgSprite;
    [SerializeField] private GameObject bgDeco;

    [Header("따라가기")]
    [SerializeField] private float xMargin;          // 이만큼 벗어나야 따라가기 시작한다
    [SerializeField] private float yMargin;
    [SerializeField] private float xSmooth = 8f;     // 클수록 빨리 따라잡는다
    [SerializeField] private float ySmooth = 3f;

    [Header("중심 제한 (카메라 중심의 월드 좌표)")]
    [SerializeField] private bool useLimits;
    [SerializeField] private Vector2 minXAndY;
    [SerializeField] private Vector2 maxXAndY;

    [Header("구역 제한 (이 구역 밖이 화면에 보이지 않음)")]
    [SerializeField] private bool useArea;
    [SerializeField] private Rect area;

    [Header("줌 (orthographicSize)")]
    [SerializeField] private float minZoom = 1f;
    [SerializeField] private float maxZoom = 5f;

    private Camera myCamera;
    private Vector2 trackedPos;   // 흔들림을 빼고 추적한 위치. 다음 프레임 추적의 기준이 된다.
    private IPlayerParty party;
    private ICameraShakeSource shake;
    private bool followParty = true;
    private CancellationTokenSource zoomCancellation;

    public Camera MyCamera => myCamera;

    private void Awake()
    {
        myCamera = GetComponent<Camera>();
        trackedPos = transform.position;
        party = Services.Get<IPlayerParty>();
        shake = Services.Get<ICameraShakeSource>();
    }

    private void OnEnable()
    {
        party.CurrentChanged += OnCurrentChanged;
        if (party.Current)
            FollowPlayer(party.Current, snap: true);
    }

    private void OnDisable()
    {
        party.CurrentChanged -= OnCurrentChanged;
        CancelZoom();
    }

    private void LateUpdate()
    {
        TrackTarget();
    }

    // 연출용: 다른 대상을 따라간다. ResetTarget 으로 현재 캐릭터에게 돌아온다.
    public void SetTarget(Transform targetTransform)
    {
        target = targetTransform;
        followParty = false;
    }

    public void ResetTarget()
    {
        followParty = true;
        target = party.Current ? party.Current.transform : null;
    }

    // 따라가는 대상 위치로 바로 옮긴다 (제한 안으로). 방을 넘어갔을 때 등
    public void SnapToTarget()
    {
        if (target)
            SetPos(Clamp(target.position));
    }

    // 즉시 이동 (스테이지 시작 등)
    public void SetPos(Vector2 position)
    {
        trackedPos = position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    // 중심 제한: 카메라 중심이 이 범위를 벗어나지 않는다. 구역 제한은 해제된다.
    public void SetLimits(Vector2 min, Vector2 max)
    {
        minXAndY = min;
        maxXAndY = max;
        useLimits = true;
        useArea = false;
    }

    // 구역 제한: 구역 밖이 화면에 보이지 않는다. 구역이 화면보다 좁은 축은 구역 가운데에 고정한다.
    // 중심 제한은 해제된다.
    public void SetLimits(Rect worldArea)
    {
        area = worldArea;
        useArea = true;
        useLimits = false;
    }

    public void SetLimits(Bounds worldBounds)
    {
        SetLimits(new Rect(worldBounds.min, worldBounds.size));
    }

    public void ClearLimits()
    {
        useLimits = false;
        useArea = false;
    }

    public void SetBackground(Sprite sprite)
    {
        if (!bgSprite)
            return;

        bgSprite.gameObject.SetActive(sprite);
        if (sprite)
            bgSprite.sprite = sprite;
    }

    public void SetBackgroundDeco(bool visible)
    {
        if (bgDeco)
            bgDeco.SetActive(visible);
    }

    // duration 초에 걸쳐 줌. 다른 줌이 시작되면 끊긴다.
    public async UniTask ZoomTo(float size, float duration)
    {
        CancelZoom();
        zoomCancellation = new CancellationTokenSource();
        var ct = zoomCancellation.Token;

        float start = myCamera.orthographicSize;
        float end = Mathf.Clamp(size, minZoom, maxZoom);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            myCamera.orthographicSize = Mathf.Lerp(start, end, elapsed / duration);
            if (await UniTask.Yield(ct).SuppressCancellationThrow())
                return;
        }
        myCamera.orthographicSize = end;
    }

    private void OnCurrentChanged(Player previous, Player current)
    {
        // 처음 꾸려질 때는 바로 그 자리로, 교체 때는 위치가 같으므로 대상만 바꾼다
        if (followParty)
            FollowPlayer(current, snap: !previous);
    }

    private void FollowPlayer(Player player, bool snap)
    {
        if (!player)
            return;

        target = player.transform;
        if (snap)
            SetPos(Clamp(target.position));
    }

    private void TrackTarget()
    {
        if (!target)
            return;

        Vector2 current = trackedPos;
        Vector3 targetPos = target.position;

        float x = current.x;
        float y = current.y;

        if (Mathf.Abs(current.x - targetPos.x) > xMargin)
            x = Mathf.Lerp(current.x, targetPos.x, xSmooth * Time.deltaTime);
        if (Mathf.Abs(current.y - targetPos.y) > yMargin)
            y = Mathf.Lerp(current.y, targetPos.y, ySmooth * Time.deltaTime);

        trackedPos = Clamp(new Vector2(x, y));

        // 흔들림은 보이는 위치에만 더한다. 추적 기준(trackedPos)에는 섞지 않아 흔들림이 끝나면 제자리로 돌아온다.
        Vector2 offset = shake.Sample();
        transform.position = new Vector3(Round(trackedPos.x + offset.x), Round(trackedPos.y + offset.y), transform.position.z);
    }

    private Vector2 Clamp(Vector2 position)
    {
        if (useArea)
            return ClampToArea(position);

        if (useLimits)
            return new Vector2(
                Mathf.Clamp(position.x, minXAndY.x, maxXAndY.x),
                Mathf.Clamp(position.y, minXAndY.y, maxXAndY.y));

        return position;
    }

    // 지금 화면 크기(orthographicSize, 화면 비율)만큼 구역 안쪽으로 줄인 범위로 자른다
    private Vector2 ClampToArea(Vector2 position)
    {
        float halfHeight = myCamera.orthographicSize;
        float halfWidth = halfHeight * myCamera.aspect;

        return new Vector2(
            ClampAxis(position.x, area.xMin + halfWidth, area.xMax - halfWidth),
            ClampAxis(position.y, area.yMin + halfHeight, area.yMax - halfHeight));
    }

    private static float ClampAxis(float value, float min, float max)
    {
        return min > max ? (min + max) * 0.5f : Mathf.Clamp(value, min, max);
    }

    private static float Round(float value) => Mathf.Round(value * PixelRound) / PixelRound;

    private void CancelZoom()
    {
        zoomCancellation?.Cancel();
        zoomCancellation?.Dispose();
        zoomCancellation = null;
    }
}
