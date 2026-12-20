using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public class SkillTooltip : MonoBehaviour
{
    [SerializeField] private Image skillImage;
    [SerializeField] private SpriteAtlas uiAtlas;
    private UISpriteSource sprites;
    [SerializeField] private TMP_Text skillName;
    [SerializeField] private TMP_Text skillCoolTime;
    [SerializeField] private TMP_Text skillStack;
    [SerializeField] private TMP_Text skillArmor;
    [SerializeField] private TMP_Text skillExplain;

    public void SetTooltip(PlayerSkillState skill)
    {
        var tables = Services.Get<GameTables>();
        var data = tables.GetSkill(skill.id);
        string explainTalk = data != null ? Services.Get<ILocalization>().GetTalk(data.explainTalk) : string.Empty;

        skillImage.sprite = (sprites ??= new UISpriteSource(uiAtlas)).Get(skill.id);
        skillName.text = data != null ? Services.Get<ILocalization>().GetTalk(data.talk) : skill.id;

        var cooldown = skill.cooldown;
        skillCoolTime.text = string.Format(Services.Get<ILocalization>().GetTalk(30107), cooldown.isStack ? cooldown.stackCoolTime : cooldown.coolTime);

        skillStack.gameObject.SetActive(cooldown.isStack);
        if (cooldown.isStack)
            skillStack.text = string.Format(Services.Get<ILocalization>().GetTalk(30108), cooldown.maxStack);

        if (skill.armor == EBodyType.SuperArmor)
            skillArmor.text = Services.Get<ILocalization>().GetTalk(30109);
        else
            skillArmor.gameObject.SetActive(false);
        
        var attackData = tables.GetAttack(skill.id);
        if (attackData != null)
        {
            if (string.IsNullOrWhiteSpace(attackData.deBuffTime))
            {
                skillExplain.text = explainTalk;
            }
            else
            {
                var deBuffTimeSplit = attackData.deBuffTime.Split(';');
                skillExplain.text = string.Format(explainTalk, deBuffTimeSplit[0]);
            }
            return;
        }
        var skillData = data;
        if (skillData != null)
        {
            if (string.IsNullOrWhiteSpace(skillData.buffName))
            {
                skillExplain.text = explainTalk;
            }
            else
            {
                List<string> valueList = new List<string>();
                valueList.Add(skillData.buffTime.ToString(CultureInfo.InvariantCulture));
                valueList.Add(skillData.buffCount.ToString(CultureInfo.InvariantCulture));
                var buffValueSplit = skillData.buffValue.Split(';');
                foreach (var buffValue in buffValueSplit)
                    valueList.Add(buffValue);

                object[] finalValue = valueList.ToArray();
                skillExplain.text = string.Format(explainTalk, finalValue);
            }
            return;
        }

        skillExplain.text = "Error!";
    }
}
