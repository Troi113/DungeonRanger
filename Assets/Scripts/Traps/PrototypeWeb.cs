using UnityEngine;

/// <summary>A cave spinner's web: holds the hero for a few seconds. Fire burns it away.</summary>
public sealed class PrototypeWeb : PrototypeFloorHazard
{
    [SerializeField] private float holdSeconds = 2.5f;

    public static void Create(Transform floor, Vector2Int cell) => Place<PrototypeWeb>(floor, cell, "Spider_Web");

    protected override void Catch(PrototypePlayerStats hero, PrototypeStatusEffects statuses) =>
        statuses?.Apply(PrototypeStatusEffectType.Gripped, holdSeconds);

    protected override void WhileLying()
    {
        if (PrototypeBlobs.Active != null && PrototypeBlobs.Active.Amount(PrototypeBlobs.Kind.Fire, transform.position) > 0) Destroy(gameObject);
    }

    protected override void BuildLook(Transform root)
    {
        var silk = PrototypeModelPaint.Get(new Color(0.88f, 0.9f, 0.92f), new Color(0.25f, 0.26f, 0.28f), 0.4f);
        const int spokes = 8;
        for (var i = 0; i < spokes; i++)
        {
            var turn = Quaternion.Euler(0f, i * 360f / spokes, 0f);
            PrototypeModelPaint.Part(root, PrimitiveType.Cube, turn * new Vector3(0f, 0.14f, 0.75f), new Vector3(0.05f, 0.03f, 1.5f), silk, turn);
            for (var ring = 1; ring <= 3; ring++)
            {
                var distance = ring * 0.45f;
                var between = Quaternion.Euler(0f, (i + 0.5f) * 360f / spokes, 0f);
                PrototypeModelPaint.Part(root, PrimitiveType.Cube, between * new Vector3(0f, 0.14f, distance * 0.92f),
                    new Vector3(distance * 0.78f, 0.03f, 0.04f), silk, between);
            }
        }
    }
}
