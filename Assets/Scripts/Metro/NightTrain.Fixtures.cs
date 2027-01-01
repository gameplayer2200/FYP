using UnityEngine;
using K = NightTrainControl.Kind;

public sealed partial class NightTrain
{
    void BuildFixtures()
    {
        var b = new Parts();
        // 蓝灯在玻璃外侧，未读记录时只留下熄灭的站台读卡器。
        var entrance = Node(transform, "东轨读卡器", 4.92f, 1.03f, 23.81f, 90);
        b.Box(0, -592, 14, 144, 884, 113, Steel);
        b.Box(0, -1000, -18, 355, 62, 184, Coal);
        for (int j = 0; j < 5; j++) b.Box(0, -425 - j * 65, -47, 94, 22, 12, Orange);
        b.Box(0, 0, 0, 515, 455, 122, Coal);
        b.Box(0, 0, -54, 483, 419, 32, Aluminium);
        b.Box(0, 0, -74, 454, 398, 17, Paint);
        b.Box(0, 62, -85, 411, 178, 14, Coal);
        b.Number(3, -75, 66, -97, 12, Ice);
        // 车头图案，两灯、分窗、轮轨
        b.Ink(100, 69, -96, 118, 105, Paper);
        b.Ink(100, 77, -99, 97, 51, Coal);
        b.Ink(100, 78, -102, 7, 58, Paper);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Ink(100 + s * 36, 35, -99, 14, 12, Coal);
            b.Ink(100 + s * 41, 11, -99, 22, 9, Paper);
        }
        b.Box(0, -104, -115, 359, 86, 80, Steel);
        b.Box(0, -99, -160, 306, 27, 25, Coal);
        b.Fit(this, entrance);
        Bind(entrance, "board", "东轨 · 查询零点班次", K.Board);
        b.Box(0, -99, -175, 278, 11, 3, Ice);
        b.Box(0, 193, -90, 404, 19, 12, Ice);
        b.Box(0, 240, 0, 390, 29, 80, Ice);
        boardLight = Node(entrance, "零点班次到站", 0, 0, 0).gameObject;
        b.Fit(this, boardLight.transform);
        boardLight.SetActive(false);

        var leave = Node(Cars, "车尾下车钮", 0, 1.31f, .134f, 180);
        b.Box(0, 0, 0, 664, 465, 77, Coal);
        b.Box(0, 0, -35, 640, 441, 31, Aluminium);
        b.Box(0, 0, -55, 615, 412, 28, Paint);
        b.Box(134, 0, -76, 249, 239, 37, Coal);
        b.Box(134, 0, -106, 172, 162, 32, Ice);
        b.Number(3, -152, 57, -74, 15, Paper);
        for (int i = 0; i < 5; i++)
            b.Ink(-76 - i * 26, -96, -73, 24, 28 + (4 - i) * 26, Paper);
        b.Ink(-211, -96, -73, 63, 28, Paper);
        for (int i = 0; i < 7; i++) b.Box(0, -303 - i * 41, 60, 521, 19, 48, Steel);
        b.Fit(this, leave);
        Bind(leave, "exit", "下车 · 返回 03 站台", K.Exit);

        for (int i = 0; i < 2; i++) BuildDoor(b, i);
        float[] seats = { 3.1f, 4.4f, 8.25f };
        int[] numbers = { 2, 4, 6 };
        for (int i = 0; i < 3; i++)
        {
            int n = numbers[i];
            var clip = Node(Cars, "检票夹 " + n, -1.02f, .75f, seats[i], -90);
            b.Box(0, -155, 48, 44, 348, 57, Steel);
            b.Box(0, -255, 19, 95, 75, 121, Coal);
            b.Box(0, 0, 0, 290, 196, 78, Coal);
            b.Box(0, 0, -44, 273, 177, 29, Aluminium);
            b.Box(0, 0, -58, 238, 150, 25, Steel);
            b.Box(-37, 1, -77, 146, 132, 16, Coal);
            b.Number(n, -37, 1, -87, 9, Ice);
            b.Box(75, 0, -86, 46, 118, 44, Brass);
            b.Box(76, 9, -111, 34, 66, 8, Orange);
            b.Box(0, 102, 0, 195, 27, 48, Steel);
            b.Fit(this, clip);
            Bind(clip, "seat" + i, $"为 0{n} 号座检票", K.Seat, i);
            if (i == 1)
            {
                acceptedSeat = Node(clip, "空座回执", 0, 0, 0).gameObject;
                b.Box(0, 175, 0, 152, 132, 13, Paper);
                b.Number(4, 0, 177, -9, 6, Coal);
                for (int s = -1; s <= 1; s += 2) b.Ink(54 * s, 222, -11, 15, 15, Coal);
                b.Box(0, 107, -24, 175, 11, 8, Ice);
                b.Fit(this, acceptedSeat.transform);
                acceptedSeat.SetActive(false);
            }
            BuildCase(b, i, n);
        }
        BuildCab(b);
    }

    void BuildDoor(Parts b, int index)
    {
        float z = index == 0 ? 12 : 24;
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            var leaf = leaves[index, i] = Node(Cars, "气动车门", s * .38f, 0, z);
            b.Box(0, 1174, 0, 752, 2348, 65, Paint);
            b.Box(-351 * s, 1174, 0, 42, 2348, 92, Coal);
            b.Box(352 * s, 1174, 0, 35, 2348, 74, Aluminium);
            b.Box(0, 1629, -34, 527, 874, 33, Aluminium);
            b.Box(0, 1629, -56, 481, 828, 26, Coal);
            b.Box(0, 1629, -72, 438, 787, 14, Glass);
            b.Box(0, 2162, -37, 442, 33, 31, Steel);
            b.Box(0, 2162, -55, 408, 19, 13, Amber);
            b.Box(0, 1000, 0, 687, 99, 71, Orange);
            for (int j = 0; j < 8; j++)
                b.Box(0, 164 + j * 58, -41, 437, 24, 21, Steel);
            b.Box(0, 52, 0, 677, 91, 85, Aluminium);
            b.Fit(this, leaf);
            var blocker = leaf.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(.752f, 2.348f, .092f);
            blocker.center = Vector3.up * 1.174f;
        }
        var notice = Node(Cars, "车门联锁", 0, 1.36f, z - .118f);
        b.Box(0, 0, 0, 406, 251, 61, Coal);
        b.Box(0, 0, -29, 372, 216, 28, Steel);
        b.Box(0, 0, -50, 324, 177, 26, Coal);
        b.Number(index + 2, 0, 0, -67, 12, Amber);
        b.Fit(this, notice);
        Bind(notice, "notice" + index, "查下一节开门条件", K.Notice, index);
    }

    void BuildCase(Parts b, int index, int number)
    {
        var bag = Node(Cars, "失物箱 " + number, -1.22f, .96f, 15 + 3 * index, -90);
        b.Box(0, 0, 0, 725, 456, 520, index == 0 ? Paint : index == 1 ?
            new Color32(134, 79, 50, 0) : Steel);
        b.Box(0, 3, -201, 747, 474, 38, Brass);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Box(243 * s, 0, 0, 62, 467, 540, Coal);
            b.Box(243 * s, 67, -272, 81, 108, 13, Brass);
            b.Box(243 * s, 64, -286, 53, 65, 22, Steel);
            b.Box(243 * s, 62, -301, 36, 38, 14, Aluminium);
            for (int k = -1; k <= 1; k += 2)
                b.Box(328 * s, 196 * k, -225, 72, 74, 91, Steel);
        }
        b.Box(0, 0, -267, 318, 237, 25, Brass);
        b.Box(0, 0, -284, 290, 202, 21, Coal);
        b.Number(number, 0, 0, -297, 15, Paper);
        b.Box(0, -135, -266, 194, 16, 19, Ice);
        b.Box(0, 228, -17, 341, 19, 86, Coal);
        b.Fit(this, bag);
        Bind(bag, "case" + index, $"开启 0{number} 号失物箱", K.Case, index);
        if (index != 1) return;
        claimTag = Node(bag, "行车记录", 0, 0, -.185f);
        b.Box(0, -30, 0, 317, 214, 13, Paper);
        b.Ink(0, 56, -10, 258, 14, Orange);
        b.Timetable(0, 0, -10, 6, Coal);
        for (int i = 0; i < 26; i++) b.Ink(i * 9 - 113, -65, -10, 2 + i * 3 % 5, 55, Coal);
        b.Fit(this, claimTag);
    }

    void BuildCab(Parts b)
    {
        var panel = Node(Cars, "行车复核", 0, 1.28f, 35.452f);
        b.Box(0, -10, 0, 1650, 573, 115, Steel);
        b.Box(0, 53, -51, 1591, 327, 37, Aluminium);
        b.Box(0, 53, -75, 1561, 296, 34, Coal);
        b.Timetable(0, 57, -96, 18, Ice);
        for (int i = 0; i < 7; i++)
        for (int s = -1; s <= 1; s += 2)
            b.Box(s * 623, -34 + i * 29, -94, 199, 13, 9, Steel);
        b.Fit(this, panel);

        int[] numbers = { 2, 3, 17 };
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * .56f;
            var key = Node(Cars, "复核键 " + numbers[i], x, 1.054f, 35.147f);
            key.localRotation = Quaternion.Euler(31, 0, 0);
            b.Box(0, 0, 0, 460, 222, 93, Steel);
            b.Box(0, 0, -47, 401, 191, 44, Coal);
            b.Box(0, 0, -82, 338, 164, 53, Orange);
            b.Number(numbers[i], 0, 0, -112, 12, Paper);
            b.Fit(this, key);
            Bind(key, "cab" + i, $"行车复核 · {numbers[i]:00}", K.Cab, i);
            var lamp = Node(key, "记录灯", 0, 0, 0);
            b.Box(0, 89, -98, 324, 17, 17, Ice);
            b.Box(0, -89, -98, 324, 17, 17, Ice);
            b.Fit(this, lamp);
            cabLit[i] = lamp.gameObject;
            cabLit[i].SetActive(false);
        }
        // 驾驶员钢印。点阵刻在实体屏上，按键全部复核后覆盖原时刻。
        ledger = Node(panel, "司机栏", 0, 0, 0).gameObject;
        b.Box(0, 53, -106, 966, 278, 11, Coal);
        byte[,] glyphs = {
            {17,25,25,21,19,19,17}, {14,17,17,17,17,17,14}, {14,17,17,31,17,17,17},
            {17,27,21,21,17,17,17}, {31,16,16,30,16,16,31}
        };
        int[] driver = { 0, 1, 0, 2, 3, 4 };
        for (int i = 0; i < driver.Length; i++)
        for (int j = 0; j < 7; j++)
        for (int k = 0; k < 5; k++)
            if ((glyphs[driver[i], j] & (16 >> k)) != 0)
                b.Ink(-420 + i * 150 + k * 23, 128 - j * 24, -116, 19, 20, Ice);
        b.Fit(this, ledger.transform);
        ledger.SetActive(false);
    }
}
