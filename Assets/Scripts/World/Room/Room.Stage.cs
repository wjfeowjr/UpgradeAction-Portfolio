// 연출(IRoomProduction)이 방에 닿는 좁은 문맥
// 방의 private 필드를 연출 클래스에 열지 않으려고 Room 안의 중첩 클래스로 둔다.
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class Room
{
    private Stage stage;
    public Stage ProductionStage => stage ??= new Stage(this);

    public sealed class Stage
    {
        private readonly Room room;

        public Stage(Room room) => this.room = room;

        public Room Room => room;
        public RoomInfo Info => room.roomInfo;
        public RoomsData Data => room.roomsData;
        public IScreenFader Fader => Services.Get<IScreenFader>();
        public IRoomNavigator Navigator => Room.Navigator;

        // 배치된 것들 (방 프리팹)
        public Monster[] Bosses => room.bosses;
        public TileFactory BossTilemap => room.bossTilemap;
        public Transform[] BossPos => room.bossPos;
        public Npc[] Npcs => room.npc;
        public Arena[] Arenas => room.arenas;
        public CustomObject[] CustomObjects => room.customObjects;
        public GameObject[] RoomCustomObjects => room.roomCustomObjects;
        public Transform[] CustomMovePos => room.customMovePos;
        public Transform[] EventCameraPos => room.eventCameraPos;
        public List<Transform> RightPlayerPos => room.rightPlayerPos;
        public ShortcutObject[] ShortcutObjects => room.shortCutObjects;
        public ProductTrigger[] ProductTriggers => room.productTriggers;
        public Room[] LeftRoom => room.leftRoom;

        public string Talk(int idx) => Services.Get<ILocalization>().GetTalk(idx);

        public float DialogDelay1 => room.dialogDelay1;
        public float DialogDelay2 => room.dialogDelay2;

        // 최초 시작 연출 중 (Room 이 입장 처리를 건너뛴다)
        public bool FirstStart
        {
            get => room.firstStart;
            set => room.firstStart = value;
        }

        // 말풍선
        public SpeechFrame SpeechFrame1() => room.SpeechFrame1();
        public SpeechFrame SpeechFrame2() => room.SpeechFrame2();
        public SpeechFrame SpeechFrame3() => room.SpeechFrame3();
        public SpeechFrame StrongFrame() => room.StrongFrame();
        public void SpawnSpeechFrame(SpeechFrame speechFrame, Vector2 speechPos, string dialog) => room.SpawnSpeechFrame(speechFrame, speechPos, dialog);
        public UniTask NextDialog(SpeechFrame speechFrame) => room.NextDialog(speechFrame);

        // 소리 · 화면
        public void PlayBGM(string bgmName, bool immediately = false) => room.PlayBGM(bgmName, immediately);
        public void StopBGM() => room.StopBGM();
        public void SetBgm(bool immediately) => room.SetBgm(immediately).Forget();
        public void PlaySound(string soundName) => room.PlaySound(soundName);
        public void CameraShake(float amountX, float amountY, float time) => room.CameraShake(amountX, amountY, time);
        public void UIOn() => room.UIOn();
        public void UIOff() => room.UIOff();

        // 보스 · 방
        public void SpawnBoss(Monster boss, Vector2 pos, EMonsterType monsterType, bool isAppearAction = true) => room.SpawnBoss(boss, pos, monsterType, isAppearAction);
        public void SpawnBossMessage(string bossName, EMonsterType monsterType) => room.SpawnBossMessage(bossName, monsterType);
        public void BossTileMapActive(bool active) => room.BossTileMapActive(active);
        // 연출의 취소 토큰 (씬을 떠날 때 취소된다)
        public CancellationToken Token => Production.Token;
        public CancellationToken RestartToken() => Production.Restart();

        // 연출 도중 이 방으로 옮겨 온다 (pastRoom: 떠나온 방)
        public async UniTask EventRoomMove(Room pastRoom)
        {
            Production.StopPlayer();
            Services.Get<IObjectPool>().DespawnActive<IProjectile>();

            CurPlayer.RoomMoveState();
            CurPlayer.gameObject.SetActive(false);

            Navigator.SwitchTo(room);

            Production.Restart();
            if (!await Wait.Seconds(0.5f, Production.Token))
                return;

            CurPlayer.ClearLastPlatform();

            RoomNavigator.RefreshPlace(pastRoom, room);
        }
    }
}
