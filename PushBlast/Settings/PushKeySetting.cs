using UnityEngine;
using Zorro.Settings;

namespace PushBlast.Settings;

[ContentWarningSetting]
public sealed class PushKeySetting : KeyCodeSetting, IExposedSetting
{
    protected override KeyCode GetDefaultKey()
    {
        return KeyCode.F;
    }

    public SettingCategory GetSettingCategory()
    {
        return SettingCategory.Mods;
    }

    public string GetDisplayName()
    {
        return "Push Key";
    }
}
