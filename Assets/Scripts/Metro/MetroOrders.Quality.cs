using UnityEngine;

// 只读 SG-05 的实际档位，保留迟滞，避免解析显示文案。
public sealed partial class CarryMonitor
{
    internal static int CargoStage(string name)
    {
        int i = Index(name);
        return active && i >= 0 && active.Carried(i) ? active.items[i].state.Stage : -1;
    }
}

public sealed partial class MetroOrders
{
    const int Pair = 3, Rain = 1 << 4, Monitored = 5;
    static readonly string[] Items = {
        "空席来电", "复读磁带", "逆走电表", MetroReverse.Ticket, MetroReverse.Rain, MetroClaim00.Specimen
    };
    static readonly string[] Grants = {
        "metro.grant.phone", "metro.grant.tape", "metro.grant.meter", "metro.grant.ticket", "metro.grant.rain"
    };

    // 归途门八米内不能攒时间。临界只有约七秒的反应窗口，允许此前的失稳时间连续计入。
    struct Sample
    {
        public GameObject source;
        public int stage;
        public float stable, risk, critical;
        public int Value => stable >= 6 ? 2 : risk < 6 ? 0 : critical >= 2 ? 10 : 5;
        public void Tick(GameObject item, int level, float dt)
        {
            if (source != item) this = new Sample { source = item };
            stage = level;
            stable = level == 0 ? stable + dt : 0;
            risk = level >= 2 ? risk + dt : 0;
            critical = level == 3 ? critical + dt : 0;
        }
    }

    readonly Sample[] samples = new Sample[Monitored];
    readonly int[] quotes = new int[Monitored];
    int held, highRisk, returned, required, needed, previousStored;
    int awaiting = -1;
    public int PendingReward => awaiting < 0 ? 0 : Board[awaiting].reward;
    public int PendingBonus => Bonus(returned);

    int Bonus(int mask)
    {
        int sum = 0;
        for (int i = 0; i < Monitored; ++i)
            if ((mask & (1 << i)) != 0) sum += quotes[i];
        return sum;
    }

    void SampleCargo(float dt)
    {
        if (!Below && (!exit || (PlayerRef.Root.position - exit.position).sqrMagnitude < 64)) dt = 0;
        held = highRisk = 0;
        for (int slot = 0; slot < bag.SpecimenCount; slot++) {
            if (!bag.TryReadCarried(slot, out var entry, out var item) || !item) continue;
            int i = System.Array.IndexOf(Items, entry.name);
            if (i < 0 || (item.scene.name != "Metro" && item.scene.name != MetroReverse.World)) continue;
            if (i < Monitored) {
                int stage = CarryMonitor.CargoStage(entry.name);
                if (stage < 0) continue;
                samples[i].Tick(item, stage, dt);
                if (samples[i].risk >= 6) highRisk |= 1 << i;
            }
            held |= 1 << i;
        }
    }

    // 穿门时封存估价。任何状态变化都不能在实验室抬价，也不能靠扫描、放入箱内或回家提前领点。
    void SealReturn()
    {
        SampleCargo(0);
        returned |= held;
        for (int i = 0; i < Monitored; ++i) {
            if ((held & (1 << i)) == 0) continue;
            quotes[i] = MetroMemory.Knows(Grants[i]) ? 0 : samples[i].Value;
        }
        if (Ready && held != 0 && awaiting < 0) {
            awaiting = Signed;
            required = Signed == 0 ? Pair : Signed == 8 ? Rain : Signed == 9 ? highRisk : held;
            needed = Signed == 0 ? 2 : Signed == 9 ? 3 : 1;
        }
        if (Signed >= 0 || PendingBonus > 0) {
            notice = awaiting >= 0 || PendingBonus > 0 ?
                $"收容台待核   ·   委托 +{PendingReward}   补贴 +{PendingBonus}" : "本趟委托未交齐   ·   F6 重新接单";
            noticeUntil = Time.time + 5;
        }
        Signed = -1;
    }

    static int BatchMask(System.Collections.Generic.IReadOnlyList<Inventory.SpecimenArch> list, int start)
    {
        int mask = 0;
        for (int i = Mathf.Max(0, start); i < list.Count; i++) {
            int index = System.Array.IndexOf(Items, list[i].name);
            if (index >= 0) mask |= 1 << index;
        }
        return mask;
    }

    void RetainStaged() => Retain(BatchMask(bag.Staged, 0));

    void Retain(int valid)
    {
        returned &= valid;
        if (awaiting >= 0 && CountBits(returned & required) < needed) awaiting = -1;
    }

    void CargoChanged(int carried, int stored)
    {
        // CommitStaged 的顺序是写档案、清空暂存、通知背包，再广播 OnDeposit。
        // 中间一步不能当成丢弃。普通丢弃须撤销这件的估价，重新拾取从零计时。
        bool committed = stored > previousStored;
        previousStored = stored;
        int present = 0;
        for (int i = 0; i < Items.Length; ++i) {
            if (bag.HasSpecimenNamed(Items[i])) present |= 1 << i;
            else if (i < Monitored) samples[i] = default;
        }
        held &= present;
        if (!committed && returned != 0) Retain(present | BatchMask(bag.Staged, 0));
    }

    // 只有写入已收容档案的最后 n 条才属于本批。每份委托、每类品质补贴在同一档只签发一次。
    void Deposit(int n)
    {
        if (!Lab || !Fit || n <= 0 || returned == 0) return;
        int batch = returned & BatchMask(bag.Archive, bag.Archive.Count - n);
        if (batch == 0) return;
        LastReward = LastBonus = 0;
        lastJob = -1;
        if (awaiting >= 0 && CountBits(batch & required) >= needed && Stamp(Board[awaiting].key)) {
            lastJob = awaiting;
            LastReward = Board[lastJob].reward;
        }
        for (int i = 0; i < Monitored; ++i) {
            if ((batch & (1 << i)) == 0 || quotes[i] <= 0 || !Stamp(Grants[i])) continue;
            LastBonus += quotes[i];
        }
        Retain(~batch);
        int total = LastReward + LastBonus;
        if (total == 0) return;
        SalvageLedger.AwardContractPoints(total);
        notice = $"地铁入账   ·   委托 +{LastReward}   补贴 +{LastBonus}   /   F6 查阅";
        noticeUntil = Time.time + 6;
    }

    static bool Stamp(string key)
    {
        if (MetroMemory.Knows(key)) return false;
        MetroMemory.Remember(key);
        return MetroMemory.Knows(key);
    }
}
