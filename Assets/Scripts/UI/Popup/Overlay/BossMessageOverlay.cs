// 보스 등장 메시지 (PopupCanvas 안, 입력은 막지 않는다)
// 보스가 나타나면(Monster.Appear 콜백) IPopupService.ShowBossMessage 로 띄운다. 보여 주는 동안 시간을 멈춘다.
using UnityEngine;

public class BossMessageOverlay : MonoBehaviour
{
    [SerializeField] private UIBossMessageView bossMessageView;

    public void Show(string bossName, EMonsterType monsterType)
    {
        gameObject.SetActive(true);
        bossMessageView.gameObject.SetActive(true);
        bossMessageView.SetBossMessage(new UIBossMessageModel
        {
            bossName = bossName,
            monsterType = monsterType,
        });
        bossMessageView.BossMessageProduct(() => Services.Get<ISoundPlayer>().Play(ConstValues.WarningSound)).Forget();
    }
}
