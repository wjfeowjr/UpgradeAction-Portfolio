// 캐릭터의 처음 스킬 (대시 + 시작 스킬)과 유물 슬롯 두 칸.
// 새 게임 · 불러오기 모두 채운다 (진행 기록이 비어 있는 세이브도 처음 스킬 · 슬롯은 갖게 한다). 이미 있으면 건너뛴다.
// 스킬 · 유물 참여자보다 뒤에 등록해야 한다 (그쪽이 먼저 자기 섹션을 읽는다).

public class StartingLoadout : ISaveParticipant
{
    private readonly ISkillProgression skills;
    private readonly IRelicInventory relics;

    public StartingLoadout(ISkillProgression skills, IRelicInventory relics)
    {
        this.skills = skills;
        this.relics = relics;
    }

    public void OnNewGame(SaveData save) => Register();

    public void OnLoaded(SaveData save) => Register();

    public void OnSaving(SaveData save) { }

    // 스킬 슬롯은 배운 순서대로 채워진다
    private void Register()
    {
        skills.RegisterDefaults(ConstValues.Berserker, new[] { ConstValues.BerserkerDash });
        skills.RegisterDefaults(ConstValues.Gunner, new[] { ConstValues.GunnerDash, ConstValues.GunnerGrenade });
        skills.RegisterDefaults(ConstValues.Fighter, new[] { ConstValues.FighterDash, ConstValues.FighterLightningKick, ConstValues.FighterLightningPunch });

        relics.RegisterDefaults(ConstValues.Berserker);
        relics.RegisterDefaults(ConstValues.Gunner);
        relics.RegisterDefaults(ConstValues.Fighter);
    }
}
