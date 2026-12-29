using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>站务窗和走出窗口的替身共用外壳。只复制可见骨架与蒙皮，绝不复制玩家组件。</summary>
internal sealed class MetroEchoRig
{
    internal Transform Body, Head;
    internal SkinnedMeshRenderer Skin;
    internal Transform[] Live, Copy;
    internal Animator Preview;

    static Transform Node(string label, Transform parent)
    {
        var node = new GameObject(label).transform;
        node.SetParent(parent, false);
        node.gameObject.layer = parent.gameObject.layer;
        return node;
    }

    void CloneBones(Transform source, Transform parent, Dictionary<Transform, Transform> map)
    {
        var copy = Node(source.name, parent);
        copy.localPosition = source.localPosition;
        copy.localRotation = source.localRotation;
        copy.localScale = source.localScale;
        map.Add(source, copy);
        if (source.name == "Head") Head = copy;
        foreach (Transform child in source) CloneBones(child, copy, map);
    }

    internal bool Build(Transform parent, GameObject template)
    {
        var shell = PlayerRef.Root.Find("noname_body_rig");
        Dictionary<Transform, Transform> proxy = null;
        // 单独启动表站时开发玩家仍使用旧模型，由正式预制件的不可见骨架提供动作。
        if (!shell && template)
        {
            shell = template.transform.Find("noname_body_rig");
            if (!shell || !template.TryGetComponent(out Animator animator)) return false;
            var skeleton = Node("替身动作", parent);
            proxy = new Dictionary<Transform, Transform>();
            CloneBones(shell, skeleton, proxy);
            Preview = skeleton.gameObject.AddComponent<Animator>();
            Preview.avatar = animator.avatar;
            Preview.runtimeAnimatorController = animator.runtimeAnimatorController;
            Preview.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Preview.fireEvents = false;
            Preview.SetBool("Grounded", true);
            Preview.Update(0);
        }
        if (!shell) return false;
        var source = shell.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (!source || !source.sharedMesh) return false;
        Body = Node("noname · 延迟", parent);
        var map = new Dictionary<Transform, Transform>();
        CloneBones(shell, Body, map);
        var bones = source.bones;
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i] || !map.TryGetValue(bones[i], out var copy)) return false;
            bones[i] = copy;
        }
        Skin = map[source.transform].gameObject.AddComponent<SkinnedMeshRenderer>();
        Skin.sharedMesh = source.sharedMesh;
        Skin.sharedMaterials = source.sharedMaterials;
        Skin.bones = bones;
        if (source.rootBone && map.TryGetValue(source.rootBone, out var root)) Skin.rootBone = root;
        Skin.localBounds = source.localBounds;
        Skin.updateWhenOffscreen = true;
        Skin.shadowCastingMode = ShadowCastingMode.Off;
        Skin.receiveShadows = false;
        Live = new Transform[map.Count];
        Copy = new Transform[map.Count];
        int j = 0;
        foreach (var pair in map)
        {
            Live[j] = proxy == null ? pair.Key : proxy[pair.Key];
            Copy[j++] = pair.Value;
        }
        return true;
    }
}
