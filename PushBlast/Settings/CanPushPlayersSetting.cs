using System.Collections.Generic;
using Zorro.Settings;

namespace PushBlast.Settings;

[ContentWarningSetting]
public sealed class CanPushPlayersSetting : EnumSetting, IExposedSetting
{
    public override void ApplyValue()
    {
    }

    public override int GetDefaultValue()
    {
        return 1;
    }

    public SettingCategory GetSettingCategory()
    {
        return SettingCategory.Mods;
    }

    public string GetDisplayName()
    {
        return "Push Players";
    }

    public override List<string> GetChoices()
    {
        return new List<string> { "Off", "On" };
    }
}
