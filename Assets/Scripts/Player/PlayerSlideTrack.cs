// Authored in-place Slide, sampled by the movement controller in real seconds.
// The player's regular speed and load multiplier are applied once by the caller.
public static class PlayerSlideTrack
{
    // Times and speeds in seconds and metres per second. The .8 s timeline
    // matches 24 frames at 30 Hz, 48 at 60 Hz, and 96 at 120 Hz.
    private const double Peak = 1d / 15d, Recovery = .65d, End = .8d;
    private const double Low = 2.5d;
    public const float RunSpeed = 6f, PeakSpeed = 12f;
    public const float PeakTime = (float)Peak, RecoveryTime = (float)Recovery;
    public const float Duration = (float)End, StopTime = Duration;
    public const float EnterBlend = .030f, ExitBlend = .040f;
    public const float ExitPhase = 1f - ExitBlend / Duration;

    // Each segment eases between endpoint velocities. Its area is the
    // product of its duration and the average of those two velocities.
    private const double ToPeak = Peak * (RunSpeed + PeakSpeed) * .5d;
    private const double ToRecovery = ToPeak + (Recovery - Peak) * (PeakSpeed + Low) * .5d;
    public const float Travel = (float)(ToRecovery + (End - Recovery) * Low * .5d);
    public const float SprintTravel = (float)(ToRecovery + (End - Recovery) * (Low + RunSpeed) * .5d);
    public const float StandingHeight = 2f, StandingEyeHeight = 1.68f, MinHeight = 1.10f;

    // Avoid an extra frame when repeated float addition ends just below Duration.
    public static float Advance(float elapsedSeconds, float deltaTime)
    {
        float t = (elapsedSeconds > 0f ? elapsedSeconds : 0f) + (deltaTime > 0f ? deltaTime : 0f);
        return t >= Duration - .000002f ? Duration : t;
    }

    public static float NormalizedTime(float elapsedSeconds)
    {
        if (!(elapsedSeconds > 0f)) return 0f;
        return elapsedSeconds >= Duration ? 1f : elapsedSeconds / Duration;
    }

    // Choose the terminal speed for the last .15 seconds: 0 to stop, 3 to walk,
    // 6 to sprint. A change of input only affects the remaining intervals.
    public static float DistanceAt(float elapsedSeconds, float exitSpeed = 0f) =>
        (float)Motion(elapsedSeconds, exitSpeed, false);

    public static float SpeedAt(float elapsedSeconds, float exitSpeed = 0f) =>
        (float)Motion(elapsedSeconds, exitSpeed, true);

    // Metres to move during this interval. Do not multiply again by deltaTime.
    public static float DeltaDistance(float fromSeconds, float toSeconds, float exitSpeed = 0f)
    {
        if (!(toSeconds > fromSeconds)) return 0f;
        return (float)(Motion(toSeconds, exitSpeed, false) - Motion(fromSeconds, exitSpeed, false));
    }

    private static double Motion(float seconds, float exitSpeed, bool velocity)
    {
        if (!(seconds >= 0f)) return 0d;
        double t = seconds;
        double exit = !(exitSpeed > 0f) ? 0d : exitSpeed < RunSpeed ? exitSpeed : RunSpeed;
        if (t >= End) return velocity ? exit : ToRecovery + (End - Recovery) * (Low + exit) * .5d;
        if (t < Peak) return Segment(t, Peak, 0d, RunSpeed, PeakSpeed, velocity);
        if (t < Recovery) return Segment(t - Peak, Recovery - Peak, ToPeak, PeakSpeed, Low, velocity);
        return Segment(t - Recovery, End - Recovery, ToRecovery, Low, exit, velocity);
    }

    // Cubic smoothstep in velocity, integrated exactly for displacement.
    private static double Segment(double t, double length, double start, double a, double b, bool velocity)
    {
        double u = t / length;
        double change = (b - a) * u * u;
        if (velocity) return a + change * (3d - 2d * u);
        return start + t * (a + change * (1d - .5d * u));
    }

    // The original 241 height samples cover the entire retimed animation.


    // All heights are metres above the sole plane. The controller still
    // checks available headroom before expanding the capsule.
    public static float HipHeightAt(float elapsedSeconds) => Read(Hips, elapsedSeconds);
    public static float EyeDropAt(float elapsedSeconds) => Read(EyeDrop, elapsedSeconds);
    public static float EyeHeightAt(float elapsedSeconds) => StandingEyeHeight - EyeDropAt(elapsedSeconds);
    public static float HeightAt(float elapsedSeconds) => StandingHeight - EyeDropAt(elapsedSeconds);

    private static float Read(float[] values, float seconds)
    {
        if (!(seconds > 0f)) return values[0];
        if (seconds >= Duration) return values[values.Length - 1];
        double position = (double)seconds * (values.Length - 1) / Duration;
        int i = (int)position;
        return values[i] + (values[i + 1] - values[i]) * (float)(position - i);
    }

    // CSV hips_z_m at source 120 Hz, retimed to 300 Hz. Linear sampling matches the baked keys.
    private static readonly float[] Hips =
    {
        0.960583163f, 0.952878931f, 0.944987075f, 0.937020170f, 0.929090790f, 0.921311509f,
        0.913794900f, 0.906653539f, 0.900000000f, 0.894085428f, 0.888766580f, 0.883564441f,
        0.878000000f, 0.871956182f, 0.865680877f, 0.859242517f, 0.852709533f, 0.846150357f,
        0.839633422f, 0.833227159f, 0.827000000f, 0.821039819f, 0.815317645f, 0.809726643f,
        0.804159979f, 0.798510817f, 0.792672323f, 0.786537662f, 0.780000000f, 0.773121705f,
        0.766008008f, 0.758616366f, 0.750904238f, 0.742792062f, 0.734276558f, 0.725377102f,
        0.716000000f, 0.705971665f, 0.695406895f, 0.684359069f, 0.672656866f, 0.660173989f,
        0.646935733f, 0.632893827f, 0.618000000f, 0.600583598f, 0.580058805f, 0.558004610f,
        0.536000000f, 0.514352335f, 0.492226381f, 0.469487237f, 0.446000000f, 0.420758984f,
        0.394096875f, 0.367886328f, 0.344000000f, 0.321900683f, 0.300668487f, 0.281602048f,
        0.266000000f, 0.252848553f, 0.240949782f, 0.231326120f, 0.225000000f, 0.220841947f,
        0.217331731f, 0.214905649f, 0.214000000f, 0.214531250f, 0.216000000f, 0.218218750f,
        0.221000000f, 0.224156250f, 0.227500000f, 0.230843750f, 0.234000000f, 0.236781250f,
        0.239000000f, 0.240468750f, 0.241000000f, 0.240786621f, 0.240183594f, 0.239246582f,
        0.238031250f, 0.236593262f, 0.234988281f, 0.233271973f, 0.231500000f, 0.229728027f,
        0.228011719f, 0.226406738f, 0.224968750f, 0.223753418f, 0.222816406f, 0.222213379f,
        0.222000000f, 0.222788660f, 0.224989691f, 0.228355670f, 0.232639175f, 0.237592784f,
        0.242969072f, 0.248520619f, 0.254000000f, 0.259922280f, 0.266844079f, 0.274580312f,
        0.282945894f, 0.291755739f, 0.300824762f, 0.309967878f, 0.319000000f, 0.328106816f,
        0.337556329f, 0.347286932f, 0.357237016f, 0.367344974f, 0.377549196f, 0.387788074f,
        0.398000000f, 0.408357806f, 0.418995608f, 0.429793720f, 0.440632460f, 0.451392141f,
        0.461953081f, 0.472195596f, 0.482000000f, 0.491277704f, 0.500116087f, 0.508659425f,
        0.517051990f, 0.525396789f, 0.533879039f, 0.542716810f, 0.552000000f, 0.561757531f,
        0.571955266f, 0.582461313f, 0.593143781f, 0.603870775f, 0.614510405f, 0.624930777f,
        0.635000000f, 0.644745311f, 0.654307614f, 0.663725510f, 0.673037603f, 0.682282496f,
        0.691498791f, 0.700725091f, 0.710000000f, 0.719386800f, 0.728875907f, 0.738396625f,
        0.747878257f, 0.757250107f, 0.766441479f, 0.775381675f, 0.784000000f, 0.792364373f,
        0.800580685f, 0.808635201f, 0.816514181f, 0.824203888f, 0.831690586f, 0.838960535f,
        0.846000000f, 0.852919586f, 0.859791258f, 0.866543319f, 0.873104069f, 0.879401811f,
        0.885364846f, 0.890921475f, 0.896000000f, 0.900711650f, 0.905226003f, 0.909558886f,
        0.913726125f, 0.917743546f, 0.921626975f, 0.925392239f, 0.929055164f, 0.932631577f,
        0.936137302f, 0.939588168f, 0.943000000f, 0.946421825f, 0.949879031f, 0.953351983f,
        0.956821049f, 0.960266594f, 0.963668985f, 0.967008588f, 0.970265769f, 0.973420895f,
        0.976454332f, 0.979346446f, 0.982077605f, 0.984628173f, 0.986978517f, 0.989109004f,
        0.991000000f, 0.992777982f, 0.994562092f, 0.996321691f, 0.998026144f, 0.999644812f,
        1.001147059f, 1.002502247f, 1.003679739f, 1.004648897f, 1.005379085f, 1.005839665f,
        1.006000000f, 1.005944300f, 1.005783565f, 1.005527344f, 1.005185185f, 1.004766638f,
        1.004281250f, 1.003738571f, 1.003148148f, 1.002519531f, 1.001862269f, 1.001185909f,
        1.000500000f, 0.999814091f, 0.999137731f, 0.998480469f, 0.997851852f, 0.997261429f,
        0.996718750f, 0.996233362f, 0.995814815f, 0.995472656f, 0.995216435f, 0.995055700f,
        0.995000000f,
    };

    // The CSV has no camera column. Derive the view drop from slide_low's
    // optical centre at head offset (-.026, -.129, .075) m. The reference
    // blends from run to standing after frame offset 24, ending at the
    // recovery peak. Scale the maximum drop to 0.90 m for player.prefab.
    // This is the camera fallback, not an offset to add to a moving head.
    private static readonly float[] EyeDrop =
    {
        0.000000000f, 0.009163987f, 0.018540681f, 0.028009371f, 0.037449216f, 0.046739245f,
        0.055758355f, 0.064385313f, 0.072498757f, 0.079642225f, 0.085834972f, 0.091673924f,
        0.097759457f, 0.104107639f, 0.110343169f, 0.116483231f, 0.122544858f, 0.128540797f,
        0.134476594f, 0.140348977f, 0.146145585f, 0.151659230f, 0.156761824f, 0.161554680f,
        0.166140987f, 0.170631991f, 0.175191987f, 0.180001264f, 0.185233424f, 0.190809735f,
        0.196600141f, 0.202733199f, 0.209354401f, 0.216638718f, 0.224634722f, 0.233310430f,
        0.242707868f, 0.252730625f, 0.263133674f, 0.274044933f, 0.285854970f, 0.298861885f,
        0.313169286f, 0.328940176f, 0.346304675f, 0.367265828f, 0.392739289f, 0.421101176f,
        0.450565083f, 0.481297592f, 0.511378598f, 0.541522625f, 0.573714890f, 0.608924901f,
        0.646785458f, 0.684432069f, 0.718763652f, 0.750445774f, 0.781008083f, 0.808473022f,
        0.830806099f, 0.849462088f, 0.866201085f, 0.879403879f, 0.887445731f, 0.892178079f,
        0.896185986f, 0.898962193f, 0.900000000f, 0.899118181f, 0.896682556f, 0.893009759f,
        0.888417002f, 0.883220123f, 0.877732147f, 0.872262406f, 0.867116198f, 0.862595024f,
        0.858997423f, 0.856620408f, 0.855761521f, 0.856137106f, 0.857199218f, 0.858851684f,
        0.860998880f, 0.863545183f, 0.866394522f, 0.869450030f, 0.872613794f, 0.875786709f,
        0.878868422f, 0.881757382f, 0.884350972f, 0.886545745f, 0.888237747f, 0.889322927f,
        0.889697649f, 0.888068727f, 0.883596643f, 0.876875162f, 0.868502733f, 0.859065264f,
        0.849123630f, 0.839206029f, 0.829805419f, 0.820232833f, 0.809614291f, 0.798142830f,
        0.786015695f, 0.773434756f, 0.760606987f, 0.747744997f, 0.735067616f, 0.722328089f,
        0.709267719f, 0.696083555f, 0.682957275f, 0.670051459f, 0.657217882f, 0.641593346f,
        0.626369160f, 0.611168995f, 0.595863497f, 0.580854753f, 0.566458013f, 0.552899424f,
        0.540322576f, 0.528804255f, 0.518379535f, 0.508917258f, 0.500125726f, 0.491803207f,
        0.483765277f, 0.475892602f, 0.467991778f, 0.459841210f, 0.451362991f, 0.442527613f,
        0.433354424f, 0.423967852f, 0.414488872f, 0.405037337f, 0.395733919f, 0.386701232f,
        0.378063793f, 0.369772143f, 0.361670617f, 0.353714465f, 0.345844211f, 0.337998761f,
        0.330125115f, 0.322163938f, 0.314054439f, 0.305724344f, 0.297203686f, 0.288586241f,
        0.279968089f, 0.271447306f, 0.263123791f, 0.255099226f, 0.247477164f, 0.240156139f,
        0.232961604f, 0.225887901f, 0.218928002f, 0.212073707f, 0.205315907f, 0.198644922f,
        0.192050905f, 0.185448573f, 0.178807729f, 0.172201399f, 0.165702776f, 0.159385250f,
        0.153322460f, 0.147588332f, 0.142257132f, 0.137300105f, 0.132608660f, 0.128137843f,
        0.123842911f, 0.119579609f, 0.115217836f, 0.110735678f, 0.106113544f, 0.101334633f,
        0.096385463f, 0.091256464f, 0.085942632f, 0.080536410f, 0.075157987f, 0.069846023f,
        0.064636752f, 0.059564016f, 0.054659347f, 0.049952107f, 0.045469678f, 0.041237709f,
        0.037280418f, 0.033620939f, 0.030281743f, 0.027204255f, 0.024333129f, 0.021694915f,
        0.019315447f, 0.017063994f, 0.014816933f, 0.012609692f, 0.010477034f, 0.008453096f,
        0.006571446f, 0.004865155f, 0.003366876f, 0.002108943f, 0.001123475f, 0.000442501f,
        0.000098088f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f,
        0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f,
        0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f,
        0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f, 0.000000000f,
        0.000000000f,
    };
}
