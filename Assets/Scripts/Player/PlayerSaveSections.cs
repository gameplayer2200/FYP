using System;
using UnityEngine;

/// <summary>
/// Player 程序集的存档分节：电量，外加给快照挂一个镜头俯仰的读取器。
/// 装备与点数在 Core、收容档案在 Content，各归各的程序集登记（ADR-0004 单向依赖）。
/// 进 Play 时登记一次；SaveSystem 的登记表不依赖各程序集的初始化先后。
/// </summary>
public static class PlayerSaveSections
{
    [Serializable]
    private class PlayerState
    {
        public float battery;
    }

    private class Section : SaveSystem.ISaveSection
    {
        public string Key { get { return "player"; } }

        public string Capture()
        {
            var b = BatterySystem.Instance;
            if (b == null) return null;
            return JsonUtility.ToJson(new PlayerState { battery = b.Battery });
        }

        public void Restore(string json)
        {
            var b = BatterySystem.Instance;
            if (b == null) return;
            if (string.IsNullOrEmpty(json)) { Reset(); return; }
            var p = new PlayerState();
            JsonUtility.FromJsonOverwrite(json, p);
            b.Restore(p.battery);
        }

        public void Reset()
        {
            var b = BatterySystem.Instance;
            if (b != null) b.Restore(b.MaxBattery);
        }
    }

    private static float ReadPitch()
    {
        var root = PlayerRef.Root;
        var pm = root != null ? root.GetComponent<PlayerMovement>() : null;
        return pm != null ? pm.LookPitch : 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        SaveSystem.Register(new Section());
        SaveSystem.PitchProvider = ReadPitch;
    }
}
