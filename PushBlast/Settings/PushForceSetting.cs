using Unity.Mathematics;
using UnityEngine;
using Zorro.Settings;

namespace PushBlast.Settings;

[ContentWarningSetting]
public sealed class PushForceSetting : FloatSetting, IExposedSetting
{
    public override void ApplyValue()
    {
        if (Value < 0f)
        {
            Value = 0f;
            return;
        }

        if (Value > 500f)
        {
            Value = 500f;
        }
    }

    protected override float GetDefaultValue()
    {
        return 250f;
    }

    protected override float2 GetMinMaxValue()
    {
        return new float2(0f, 500f);
    }

    public SettingCategory GetSettingCategory()
    {
        return SettingCategory.Mods;
    }

    public string GetDisplayName()
    {
        return "Push Force";
    }

    public override float Clamp(float value)
    {
        return Mathf.Round(base.Clamp(value));
    }

    public override string Expose(float value)
    {
        return Mathf.RoundToInt(value).ToString();
    }
}
