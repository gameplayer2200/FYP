#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Build the YF Generic controller from the current Player state graph.</summary>
internal static class YFControllerFactory
{
    private const string Template = "Assets/Animators/PlayerAnimator.controller";
    private const string Gesture = "Gesture", Slide = "Slide";
    private const string Gesturing = "Gesturing", Sliding = "Sliding";
    private static readonly string[] GroundStates =
    {
        "Idle", "Walk", "Run", "Backward", "CrouchIdle", "CrouchWalk", "JumpLand", "TorchIdle"
    };

    // Keys are state names, not source clip names. Walk and Backward share a source
    // clip in the Humanoid graph but have independent, forward-playing YF takes.
    internal static AnimatorController Build(string outputPath, IReadOnlyDictionary<string, AnimationClip> clips)
    {
        if (clips == null) throw new ArgumentNullException(nameof(clips));
        if (string.IsNullOrEmpty(outputPath) || !outputPath.StartsWith("Assets/", StringComparison.Ordinal)
            || !outputPath.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)
            || outputPath.Contains("\\") || outputPath.Split('/').Any(s => s == "" || s == "." || s == "..")
            || string.Equals(outputPath, Template, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Expected a separate Assets/... .controller destination.", nameof(outputPath));

        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(Template);
        if (!source || source.layers.Length != 1)
            throw new InvalidOperationException("PlayerAnimator must have a single base layer.");
        var original = source.layers[0].stateMachine;
        var names = original.states.Select(s => s.state.name).ToArray();
        if (names.Length != 21 || original.stateMachines.Length != 0 || !original.defaultState
            || original.defaultState.name != "Idle" || names.Contains(Gesture) || names.Contains(Slide)
            || GroundStates.Concat(new[] { "JumpStart", "Charging" }).Except(names).Any())
            throw new InvalidOperationException("Unexpected PlayerAnimator layout. Check the state mapping.");

        foreach (string key in names.Concat(new[] { Gesture, Slide }))
        {
            if (!clips.TryGetValue(key, out var clip) || !clip || clip.legacy || clip.humanMotion)
                throw new ArgumentException("Missing or non-Generic clip for " + key, nameof(clips));
        }
        if (clips["Walk"] == clips["Backward"])
            throw new ArgumentException("Backward requires the separately baked reverse take.", nameof(clips));

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(outputPath);
        bool fresh = !controller;
        if (fresh)
        {
            if (File.Exists(outputPath) || !AssetDatabase.CopyAsset(Template, outputPath))
                throw new InvalidOperationException("Could not clone PlayerAnimator at " + outputPath);
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(outputPath);
        }
        if (!controller || controller == source || controller.layers.Length != 1)
            throw new InvalidOperationException("Invalid YF controller destination " + outputPath);

        var sm = controller.layers[0].stateMachine;
        var states = sm.states.ToDictionary(s => s.state.name, s => s.state);
        if (sm == original || sm.defaultState.name != original.defaultState.name ||
            states.Count != names.Length + (fresh ? 0 : 2) || names.Except(states.Keys).Any()
            || states.Values.Any(s => AssetDatabase.GetAssetPath(s) != outputPath))
            throw new InvalidOperationException("Refusing to change an unrelated controller " + outputPath);

        if (fresh)
        {
            controller.name = Path.GetFileNameWithoutExtension(outputPath);
            controller.AddParameter(Gesturing, AnimatorControllerParameterType.Bool);
            controller.AddParameter(Sliding, AnimatorControllerParameterType.Bool);
            states[Gesture] = sm.AddState(Gesture, new Vector3(-210f, 120f, 0f));
            states[Slide] = sm.AddState(Slide, new Vector3(-210f, 220f, 0f));
            foreach (var key in new[] { Gesture, Slide })
            {
                states[key].tag = key;
                states[key].writeDefaultValues = states["Idle"].writeDefaultValues;
            }
            AddRoutes(states);
        }
        else
        {
            // Updating clips must preserve the .meta GUID and must not append transitions.
            if (!states.TryGetValue(Gesture, out var g) || g.tag != Gesture
                || !states.TryGetValue(Slide, out var s) || s.tag != Slide
                || !new[] { Gesturing, Sliding }.All(k => controller.parameters.Any(p =>
                    p.name == k && p.type == AnimatorControllerParameterType.Bool)))
                throw new InvalidOperationException("Not a generated YF controller " + outputPath);
        }

        foreach (var pair in states)
        {
            pair.Value.motion = clips[pair.Key];
            if (pair.Key == "Backward" || pair.Key == Gesture)
                pair.Value.speed = 1f;
            if (pair.Key == Slide)
                pair.Value.speed = clips[Slide].length / PlayerSlideTrack.Duration;
            // Retiming applies to an existing graph as well as a fresh clone.
            foreach (var link in pair.Value.transitions)
            {
                if (link.destinationState == states[Slide])
                    link.duration = PlayerSlideTrack.EnterBlend;
                else if (pair.Key == Slide && link.destinationState != states["Charging"]
                                          && link.destinationState != states["JumpStart"])
                {
                    link.duration = link.hasExitTime ? PlayerSlideTrack.ExitBlend : PlayerSlideTrack.EnterBlend;
                    if (link.hasExitTime) link.exitTime = PlayerSlideTrack.ExitPhase;
                }
                else continue;
                link.hasFixedDuration = true;
                EditorUtility.SetDirty(link);
            }
            EditorUtility.SetDirty(pair.Value);
        }
        EditorUtility.SetDirty(sm);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssetIfDirty(controller);
        return controller;
    }

    private static void AddRoutes(Dictionary<string, AnimatorState> states)
    {
        // Leave Any State, Dead and GetUp untouched. Existing Hit/Dead/PickUp
        // interrupts still apply, and the proxy clears the two request flags.
        foreach (string name in GroundStates)
        {
            var from = states[name];
            var old = from.transitions;
            var slide = Entry(from, states[Slide], Sliding);
            var gesture = Entry(from, states[Gesture], Gesturing);
            Flag(gesture, Sliding, false);
            from.transitions = new[] { slide, gesture }.Concat(old).ToArray();
        }

        Entry(states[Gesture], states[Slide], Sliding);
        foreach (string name in new[] { Gesture, Slide })
        {
            var from = states[name];
            Flag(Link(from, states["JumpStart"], .06f), "Grounded", false);
            Flag(Link(from, states["Charging"], .10f), "Charging", true);
            // An explicit cancel exits immediately. The time exit is a fallback
            // when the request is still active at the last part of the take.
            AddReturns(from, states, name == Slide ? Sliding : Gesturing);
            AddReturns(from, states, null);
        }
    }

    private static void AddReturns(AnimatorState from, Dictionary<string, AnimatorState> states, string cancel)
    {
        AnimatorStateTransition To(string key)
        {
            var t = Link(from, states[key], .08f);
            // Finish the outgoing blend before evaluating another request in the
            // destination. A held flag must not re-enter during the last 2%.
            t.interruptionSource = TransitionInterruptionSource.None;
            if (cancel == null)
            {
                t.hasExitTime = true;
                t.exitTime = .98f;
            }
            else Flag(t, cancel, false);
            return t;
        }

        // Resolve in the same normalized speed bands as the original locomotion
        // graph. The unconditional Idle fallback covers exact threshold values.
        var low = To("CrouchWalk");
        Flag(low, "Crouch", true);
        low.AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
        Flag(To("CrouchIdle"), "Crouch", true);
        Flag(To("Backward"), "Backward", true);
        To("Run").AddCondition(AnimatorConditionMode.Greater, .6f, "Speed");
        To("Walk").AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
        To("Idle");
    }

    private static AnimatorStateTransition Entry(AnimatorState from, AnimatorState to, string flag)
    {
        var t = Link(from, to, flag == Sliding ? .055f : .10f);
        Flag(t, flag, true);
        Flag(t, "Grounded", true);
        Flag(t, "Charging", false);
        return t;
    }

    private static void Flag(AnimatorStateTransition t, string flag, bool value)
    {
        t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, flag);
    }

    private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float seconds)
    {
        var t = from.AddTransition(to, false);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = seconds;
        t.offset = 0f;
        t.canTransitionToSelf = false;
        t.interruptionSource = TransitionInterruptionSource.Destination;
        t.orderedInterruption = true;
        EditorUtility.SetDirty(t);
        return t;
    }
}
#endif
