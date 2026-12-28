using UnityEngine;

/// <summary>
/// Base of everyone in the dungeon who talks instead of fighting: stands in place with a creature
/// model, turns to the hero when they come near, and does something when spoken to (Space).
/// </summary>
public abstract class PrototypeNpc : PrototypeInteractable
{
    [SerializeField] private float turnDegreesPerSecond = 180f;
    [SerializeField] private float noticeDistance = 14f;

    private Transform hero;

    public abstract string DisplayName { get; }
    /// <summary>Id of its PrototypeCreatureModel.</summary>
    public abstract string ModelName { get; }

    public override bool RequiresFacing => false;
    public override string InteractionPrompt => $"Space: Talk to {DisplayName}";

    protected static T Place<T>(Transform parent, Vector3 position) where T : PrototypeNpc
    {
        var body = new GameObject(typeof(T).Name.Replace("Prototype", ""));
        body.transform.SetParent(parent, false);
        body.transform.position = new Vector3(position.x, 0f, position.z);
        body.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // toward the camera
        var npc = body.AddComponent<T>();
        return npc;
    }

    /// <summary>Builds the model; call once the character knows who it is.</summary>
    protected void ShowModel()
    {
        PrototypeRegionMobModels.Create(ModelName, transform, 0f);
        AddLight();
    }

    /// <summary>A soft light makes a friendly face easy to spot. Override for another colour.</summary>
    protected virtual Color LightColor => new(1f, 0.82f, 0.5f);

    private void AddLight()
    {
        var lamp = new GameObject("Light").AddComponent<Light>();
        lamp.transform.SetParent(transform, false);
        lamp.transform.localPosition = new Vector3(0f, 4f, 0f);
        lamp.type = LightType.Point;
        lamp.color = LightColor;
        lamp.intensity = 2.6f;
        lamp.range = 12f;
        lamp.shadows = LightShadows.None;
    }

    public override bool CanInteract(PrototypePlayerMovement player)
    {
        if (player != null) hero = player.transform;
        return player != null;
    }

    private void Update()
    {
        if (hero == null) return;
        var toHero = hero.position - transform.position;
        toHero.y = 0f;
        var distance = toHero.sqrMagnitude;
        if (distance < 0.1f || distance > noticeDistance * noticeDistance) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toHero), turnDegreesPerSecond * Time.deltaTime);
    }
}
