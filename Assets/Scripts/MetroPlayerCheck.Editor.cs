#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Game view captures include IMGUI, which has no back buffer in a hidden Windows player.</summary>
public sealed partial class MetroPlayerCheck
{
    const string Preview = "FYP.Metro.FieldReview";
    static bool SessionStateActive() => SessionState.GetBool(Preview,false);
    [MenuItem("FYP/测试/地铁异常物实机预览")]
    public static void ShowField() => StartView(false);
    [MenuItem("FYP/测试/地铁二期实机预览")]
    public static void ShowIncidents() => StartView(true);
    static bool IsSecond => SessionState.GetBool(Preview+".phase2",false);
    [MenuItem("FYP/测试/地铁三期实机预览")]
    public static void ShowStability() => StartView(false,true);
    static bool IsThird => SessionState.GetBool(Preview+".phase3",false);
    [MenuItem("FYP/测试/地铁四期实机预览")]
    public static void ShowRelay() => StartView(false,false,true);
    static bool IsFourth => SessionState.GetBool(Preview+".phase4",false);
    [MenuItem("FYP/测试/地铁五至七期实机预览")]
    public static void ShowLastService() => StartView(false,false,false,true);
    static bool LastService => SessionState.GetBool(Preview+".last",false);
    static void StartView(bool second,bool third=false,bool fourth=false,bool last=false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            BuildPipeline.isBuildingPlayer || SceneManager.GetActiveScene().name!="Metro" ||
            SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("请单独打开已保存的 Metro。");
        SessionState.SetString(Preview+".start",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Preview,true);
        SessionState.SetBool(Preview+".last",last);
        SessionState.SetBool(Preview+".phase4",fourth);
        SessionState.SetBool(Preview+".phase2",second);
        SessionState.SetBool(Preview+".phase3",third);
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SpecimenLab.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void ReviewCleanup()
    {
        EditorApplication.playModeStateChanged -= OnPreviewChange;
        EditorApplication.playModeStateChanged += OnPreviewChange;
    }
    static void OnPreviewChange(PlayModeStateChange change)
    {
        if (change!=PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Preview,false)) return;
        string scene = SessionState.GetString(Preview+".start","");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(scene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
        SessionState.EraseBool(Preview);
        SessionState.EraseBool(Preview+".last");
        SessionState.EraseBool(Preview+".phase4");
        SessionState.EraseBool(Preview+".phase2");
        SessionState.EraseBool(Preview+".phase3");
        SessionState.EraseString(Preview+".start");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void BeginReview()
    {
        if (!SessionState.GetBool(Preview,false)) return;
        Directory.CreateDirectory("Library/MetroPhase1");
        SaveSystem.BeginIsolatedEditorTest();
        var host = new GameObject("Metro Game view checks");
        DontDestroyOnLoad(host);
        host.AddComponent<MetroPlayerCheck>();
    }
    IEnumerator GameViewReview()
    {
        var view = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        view.Focus();
        yield return Until(()=>PlayerRef.IsReady && !PlayerInputGate.Locked && Field && MetroReverse.Active &&
            WorldStreamer.IsWorldReady("Metro"),"residents",65);
        yield return new WaitForSecondsRealtime(2.5f);
        var hall = Field.hall;
        if (LastService) { yield return LastServiceReview(hall); yield break; }
        if (IsFourth) { yield return RelayReview(hall); yield break; }
        if (IsThird) { yield return StabilityReview(hall); yield break; }
        if (IsSecond) { yield return IncidentReview(hall); yield break; }
        Pose(new Vector3(-21,99.12f,126.23f),90,0);
        WorldStreamer.NotifyCrossed(Station);
        WorldStreamer.ResetAllCrossBaselines();
        yield return new WaitForSecondsRealtime(.85f);
        yield return Take(hall.ticket, new Vector3(-20.52f,99.10f,126.23f));
        yield return Take(hall.telephone,new Vector3(-16.87f,108.91f,117.15f));
        yield return Take(hall.meter,new Vector3(-64.41f,94.12f,104.22f));
        yield return Take(Field.cassette.gameObject,new Vector3(-45.90f,94.15f,140.42f));
        hall.station.RestoreAll();
        station03=MetroReverse.Active;
        yield return new WaitForSecondsRealtime(1.1f);
        yield return ValidateTicket(true);
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"transfer");
        yield return Operate(MetroControl.Kind.Receipt,Here(-1.02f,5.02f));
        yield return ScreenShot("field-05-receipt");
        yield return TryDoor(station03.LockerNumber==20?17:20);
        yield return Frames(42);
        yield return ScreenShot("field-06-echo");
        yield return Until(()=>!station03.Echoing,"drawer");
        yield return Operate(MetroControl.Kind.Record,Here(-7.21f,36.74f,3.53f));
        yield return ScreenShot("field-06-route");
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.58f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"back");
        yield return TryLines();
        yield return Operate(MetroControl.Kind.Inbound,new Vector3(-20.79f,99.14f,124.2f));
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"return");
        yield return TryDoor(station03.LockerNumber);
        yield return Frames(28);
        yield return new WaitForSecondsRealtime(.3f);
        yield return ScreenShot("field-06-locker");
        yield return Take(station03.umbrella,Here(-2.48f,5.01f));
        yield return Until(()=>station03.trolley.Hunting,"pursuit");
        var spot=Here(-1.21f,4.52f);
        yield return Aim(station03.trolley.transform,spot,1.12f);
        yield return ScreenShot("field-08-chase");
        yield return Frames(15);
        yield return Shield();
        yield return Operate(MetroControl.Kind.Shelter,Here(5,1.88f));
        yield return Until(()=>station03.trolley.FoundCover,"shelter");
        yield return ScreenShot("field-09-cover");
        Finish(true,"Unity Game view");
    }
}
#endif
