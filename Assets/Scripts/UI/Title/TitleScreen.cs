// 타이틀 화면
// - 게임 시작 · 설정 · 게임 종료를 위아래로 고른다
// - 게임 시작: 세이브 슬롯을 좌우로 고른다. 삭제 키로 지우고, 복사 키로 다른 슬롯에 복사한다.
//   슬롯을 고르면 불러오거나(없으면 새 게임) 베이스캠프로 넘어간다.
// 슬롯을 고르면 IGameSession.Start 가 세이브를 읽고 플레이어를 만든 뒤 전투 씬으로 넘어간다.

using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;

public class TitleScreen : MonoBehaviour
{
    private const float FadeInTime = 0.5f;
    private const float SaveSelectedScale = 1.05f;

    private const int StartRow = 0;
    private const int SettingRow = 1;
    private const int QuitRow = 2;

    private const int TalkTitle = 10000;
    private static readonly int[] ButtonTalks = { 30025, 30026, 30027 };
    private const int TalkSaveSelect = 30062;
    private const int TalkCopyTarget = 30063;
    private const int TalkSelectKey = 30103;
    private const int TalkBackKey = 30104;
    private const int TalkDeleteKey = 30111;
    private const int TalkCopyKey = 30112;
    private const int TalkSlotName = 30051;
    private const int TalkNewGame = 30052;
    private const int TalkBaseCamp = 130001;
    private const int TalkDeleteConfirm = 41002;
    private const int TalkQuitConfirm = 41003;

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text saveSelectText;
    [SerializeField] private TMP_Text selectText;
    [SerializeField] private TMP_Text backText;
    [SerializeField] private TMP_Text deleteText;
    [SerializeField] private TMP_Text copyText;

    [SerializeField] private GameObject titleObject;
    [SerializeField] private GameObject saveSelectObject;

    [SerializeField] private ExpansionUiObject[] titleButtons;
    [SerializeField] private SaveFrame[] saveFrames;

    [Tooltip("세이브 슬롯의 파티 얼굴을 찾는 아틀라스")]
    [SerializeField] private SpriteAtlas uiAtlas;

    private IMenuInput input;
    private ISoundPlayer sound;
    private ILocalization localization;
    private IKeyBindingService keyBindings;
    private IPopupService popups;
    private IScreenFader fader;
    private ISceneLoader sceneLoader;
    private ISaveService saves;
    private UISpriteSource sprites;

    private MenuCursor titleCursor;
    private int slotCursor;
    private int copySource = -1;   // 복사 중이면 원본 슬롯 (0부터)
    private bool isSaveSelect;
    private bool isStarting;

    private bool IsCopyMode => copySource >= 0;

    private void Awake()
    {
        input = Services.Get<IMenuInput>();
        sound = Services.Get<ISoundPlayer>();
        localization = Services.Get<ILocalization>();
        keyBindings = Services.Get<IKeyBindingService>();
        popups = Services.Get<IPopupService>();
        fader = Services.Get<IScreenFader>();
        sceneLoader = Services.Get<ISceneLoader>();
        saves = Services.Get<ISaveService>();
        sprites = new UISpriteSource(uiAtlas);
        titleCursor = new MenuCursor(titleButtons);
    }

    private void OnEnable()
    {
        localization.LanguageChanged += RefreshTexts;
        keyBindings.BindingsChanged += RefreshTexts;
    }

    private void OnDisable()
    {
        localization.LanguageChanged -= RefreshTexts;
        keyBindings.BindingsChanged -= RefreshTexts;
    }

    private void Start()
    {
        Services.Get<IGameFlow>().BaseTimeScale = 1f;
        Services.Get<IGameSession>().InGame = false;
        titleObject.SetActive(true);
        saveSelectObject.SetActive(false);
        RefreshTexts();
        titleCursor.Set(StartRow);

        FadeIn().Forget();
    }

    private async UniTaskVoid FadeIn()
    {
        // 다른 씬에서 돌아온 경우 SceneLoader 가 밝히는 중이다. 그 페이드를 덮어쓰지 않고 끝나기를 기다린다
        if (sceneLoader.IsLoading)
        {
            if (await UniTask.WaitUntil(() => !sceneLoader.IsLoading, cancellationToken: destroyCancellationToken)
                    .SuppressCancellationThrow())
                return;
        }
        else if (!await fader.FadeAsync(1f, 0f, FadeInTime, destroyCancellationToken))
        {
            return;
        }

        Services.Get<IBgmPlayer>().Play(UISounds.TitleBgm);
        var steam = Services.Get<ISteamStats>();
        steam.SteamCheck();
        steam.GlobalStatCheck();
    }

    private void Update()
    {
        if (isStarting || popups.BlocksInput || sceneLoader.IsLoading)
            return;

        if (isSaveSelect)
            HandleSaveSelect();
        else
            HandleTitle();
    }

    #region 타이틀 메뉴

    private void HandleTitle()
    {
        if (input.Up)
            MoveTitle(-1);
        if (input.Down)
            MoveTitle(1);
        if (input.Submit)
            SubmitTitle();
    }

    private void MoveTitle(int dir)
    {
        titleCursor.Move(dir);
        sound.Play(UISounds.Move);
    }

    private void SubmitTitle()
    {
        switch (titleCursor.Index)
        {
            case StartRow:
                OpenSaveSelect();
                break;
            case SettingRow:
                popups.OpenSetting(timeStop: false, onClosed: null);
                break;
            case QuitRow:
                popups.Select(localization.GetTalk(TalkQuitConfirm), Quit, null, defaultYes: false);
                break;
        }
        sound.Play(UISounds.Select);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region 세이브 슬롯

    private void OpenSaveSelect()
    {
        isSaveSelect = true;
        titleObject.SetActive(false);
        saveSelectObject.SetActive(true);
        slotCursor = 0;
        RefreshSlots();
    }

    private void CloseSaveSelect()
    {
        isSaveSelect = false;
        titleObject.SetActive(true);
        saveSelectObject.SetActive(false);
        sound.Play(UISounds.Cancel);
    }

    private void HandleSaveSelect()
    {
        if (input.Left)
            MoveSlot(-1);
        if (input.Right)
            MoveSlot(1);
        if (input.Delete && !IsCopyMode)
            ConfirmDelete();
        if (input.Copy && !IsCopyMode)
            BeginCopy();
        if (input.Submit)
            SubmitSlot();
        if (input.Cancel)
            CancelSlot();
    }

    // 복사 중에는 원본 슬롯을 건너뛴다
    private void MoveSlot(int dir)
    {
        int count = saveFrames.Length;
        int next = (slotCursor + dir + count) % count;
        if (next == copySource)
            next = (next + dir + count) % count;

        slotCursor = next;
        sound.Play(UISounds.Move);
        RefreshSlotCursor();
    }

    private void SubmitSlot()
    {
        if (IsCopyMode)
        {
            saves.Copy(SlotNumber(copySource), SlotNumber(slotCursor));
            copySource = -1;
            RefreshTexts();
            RefreshSlots();
            sound.Play(UISounds.Select);
            return;
        }

        StartGame(SlotNumber(slotCursor));
    }

    private void CancelSlot()
    {
        if (IsCopyMode)
        {
            slotCursor = copySource;
            copySource = -1;
            RefreshTexts();
            RefreshSlotCursor();
            sound.Play(UISounds.Cancel);
            return;
        }

        CloseSaveSelect();
    }

    private void ConfirmDelete()
    {
        int slot = SlotNumber(slotCursor);
        if (!saves.HasSave(slot))
            return;

        popups.Select(localization.GetTalk(TalkDeleteConfirm), () =>
        {
            saves.Delete(slot);
            RefreshSlots();
            sound.Play(UISounds.Select);
        }, null);
    }

    private void BeginCopy()
    {
        if (!saves.HasSave(SlotNumber(slotCursor)))
            return;

        copySource = slotCursor;
        slotCursor = (copySource + 1) % saveFrames.Length;
        RefreshTexts();
        RefreshSlotCursor();
        sound.Play(UISounds.Select);
    }

    private void StartGame(int slot)
    {
        isStarting = true;
        Services.Get<IGameSession>().Start(slot);
    }

    private static int SlotNumber(int cursor) => SaveConst.FirstSlot + cursor;

    private void RefreshSlots()
    {
        for (int i = 0; i < saveFrames.Length; i++)
        {
            int slot = SlotNumber(i);
            string slotName = string.Format(localization.GetTalk(TalkSlotName), slot);

            if (saves.TryPeek(slot, out var data))
            {
                var profile = data.profile ?? new SaveProfile();
                string place = localization.GetTalk(profile.placeTalk != 0 ? profile.placeTalk : TalkBaseCamp);
                saveFrames[i].SetSave(slotName, place, profile.gold, Faces(profile));
            }
            else
            {
                saveFrames[i].SetEmpty(slotName, localization.GetTalk(TalkNewGame));
            }
        }
        RefreshSlotCursor();
    }

    private Sprite[] Faces(SaveProfile profile)
    {
        var faces = new Sprite[profile.party.Count];
        for (int i = 0; i < faces.Length; i++)
            faces[i] = sprites.Face(profile.party[i]);
        return faces;
    }

    // 고른 슬롯은 키우고, 복사 원본은 선택 표시만 남긴다
    private void RefreshSlotCursor()
    {
        for (int i = 0; i < saveFrames.Length; i++)
        {
            bool selected = i == slotCursor;
            saveFrames[i].SelectObjectActive(selected || i == copySource);
            if (selected)
                saveFrames[i].Expansion(SaveSelectedScale);
            else
                saveFrames[i].Reduction();
        }
    }

    #endregion

    private void RefreshTexts()
    {
        titleText.text = localization.GetTalk(TalkTitle);
        saveSelectText.text = localization.GetTalk(IsCopyMode ? TalkCopyTarget : TalkSaveSelect);
        selectText.text = KeyGuide(TalkSelectKey, InputNames.Submit);
        backText.text = KeyGuide(TalkBackKey, InputNames.Cancel);
        deleteText.text = KeyGuide(TalkDeleteKey, InputNames.Delete);
        copyText.text = KeyGuide(TalkCopyKey, InputNames.Copy);

        for (int i = 0; i < titleButtons.Length && i < ButtonTalks.Length; i++)
            titleButtons[i].SetText(localization.GetTalk(ButtonTalks[i]));

        if (isSaveSelect)
            RefreshSlots();
    }

    // "선택: Enter" 처럼 동작과 키를 함께
    private string KeyGuide(int talk, string action)
    {
        return string.Format(localization.GetTalk(talk), KeyNames.Keyboard(keyBindings, action));
    }
}
