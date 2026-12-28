using UnityEngine;

/// <summary>A poisoned dart Tengu leaves standing in the floor.</summary>
public sealed class PrototypeDartSnare : PrototypeFloorHazard
{
    [SerializeField] private float poisonSeconds = 6f;

    private static readonly Color Venom = new(0.7f, 0.25f, 0.95f);

    public static void Create(Transform floor, Vector2Int cell) => Place<PrototypeDartSnare>(floor, cell, "Dart_Snare");

    protected override void Catch(PrototypePlayerStats hero, PrototypeStatusEffects statuses)
    {
        PrototypeTrapSounds.Play(PrototypeTrapType.PoisonDart);
        PrototypeFloatingText.Announce(transform.position + Vector3.up * 2.5f, "POISON DART!", Venom, 26, 1.2f);
        statuses?.Poison(poisonSeconds);
    }

    protected override void BuildLook(Transform root)
    {
        var plate = PrototypeModelPaint.Get(new Color(0.2f, 0.18f, 0.24f), 0.4f);
        var glow = PrototypeModelPaint.Get(Venom, Venom * 1.4f, 0.5f);
        PrototypeModelPaint.Part(root, PrimitiveType.Cylinder, Vector3.up * 0.06f, new Vector3(1.9f, 0.05f, 1.9f), plate);
        for (var i = 0; i < 3; i++)
        {
            var turn = Quaternion.Euler(0f, i * 120f, 0f);
            PrototypeModelPaint.Part(root, PrimitiveType.Capsule, turn * new Vector3(0f, 0.4f, 0.42f), new Vector3(0.1f, 0.35f, 0.1f), glow, turn * Quaternion.Euler(18f, 0f, 0f));
        }
    }
}
