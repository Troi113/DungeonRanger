using UnityEngine;

/// <summary>
/// Presentation only: sets the classes apart. All share the KayKit Ranger model; classes with
/// their own headgear (PrototypeHeroKind.CreateHeadgear) wear it on the head bone.
/// </summary>
[RequireComponent(typeof(PrototypeHero))]
public sealed class PrototypeHeroLook : MonoBehaviour
{
    [Tooltip("Size of the headgear relative to the hero (world units per model part).")]
    [SerializeField] private float gearScale = 0.72f;
    [SerializeField] private float headLift = 0.85f;

    private PrototypeHero hero;
    private Transform head;
    private Transform gear;
    private bool built;
    private Transform model;

    private void Awake() => hero = GetComponent<PrototypeHero>();

    private void LateUpdate()
    {
        if (!built) TryBuild();
        if (gear == null || head == null) return;
        // Follows the head bone; upright scale is kept free of the skeleton's own scale.
        gear.SetPositionAndRotation(head.position + head.up * headLift, Quaternion.LookRotation(model.forward, head.up));
    }

    private void TryBuild()
    {
        model = transform.Find("Hero_Model");
        if (model == null) return;
        built = true;
        var headgear = hero.Info.CreateHeadgear();
        if (headgear == null) return;
        foreach (var child in model.GetComponentsInChildren<Transform>(true))
            if (child.name == "head") { head = child; break; }
        if (head == null) return;
        gear = new GameObject("Hero_Headgear").transform;
        gear.SetParent(model, false);
        var rootScale = model.lossyScale.x;
        gear.localScale = Vector3.one * (gearScale / Mathf.Max(0.0001f, rootScale));
        headgear.Build(gear);
    }
}
