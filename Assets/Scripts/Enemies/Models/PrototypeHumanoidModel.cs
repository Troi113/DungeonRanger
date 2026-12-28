using UnityEngine;

/// <summary>
/// Base of the two-legged creatures: legs, a turned torso, arms with hands and an empty head joint,
/// in the proportions a subclass asks for. Subclasses then dress it in Dress.
/// </summary>
public abstract class PrototypeHumanoidModel : PrototypeCreatureModel
{
    /// <summary>Proportions in model units (a person is about 4.4 tall).</summary>
    protected struct Frame
    {
        public float Hip, HipWidth, Torso, Chest, Waist, Depth, Shoulder, Arm, LegRadius, ArmRadius, Hunch;
        public Material Leg, Foot, Body, Sleeve, Hand;

        public static Frame Person(Material leg, Material foot, Material body, Material sleeve, Material hand) => new()
        {
            Hip = 1.7f, HipWidth = 0.32f, Torso = 1.55f, Chest = 0.72f, Waist = 0.5f, Depth = 0.68f, Shoulder = 0.78f, Arm = 1.6f,
            LegRadius = 0.25f, ArmRadius = 0.2f, Leg = leg, Foot = foot, Body = body, Sleeve = sleeve, Hand = hand
        };
    }

    protected int Torso, Head, ArmLeft, ArmRight;
    /// <summary>Where a hand is, in its arm's space.</summary>
    protected Vector3 HandAt;

    protected abstract Frame Shape();
    protected abstract void Dress();
    /// <summary>False for creatures in long robes.</summary>
    protected virtual bool HasLegs => true;

    protected sealed override void Build()
    {
        var f = Shape();
        if (HasLegs)
            foreach (var side in Sides)
            {
                var leg = Joint(side < 0f ? "Leg_L" : "Leg_R", f.HipWidth * side, f.Hip, 0f);
                Tube(leg, f.Leg, P(0f, 0.05f, 0f, f.LegRadius), P(0.03f * side, -f.Hip * 0.45f, 0.07f, f.LegRadius * 0.82f), P(0f, -f.Hip + 0.25f, -0.03f, f.LegRadius * 0.6f));
                Ball(leg, f.Foot, V(0f, -f.Hip + 0.16f, 0.13f), V(f.LegRadius * 1.8f, 0.34f, f.LegRadius * 3.2f));
            }
        Torso = Joint("Torso", 0f, f.Hip, 0f, Root, f.Hunch);
        Lathe(Torso, f.Body, Vector3.zero, new Vector2(1f, f.Depth), V(0f, -0.22f), V(f.Waist * 0.85f, -0.16f), V(f.Waist, 0.08f), V(f.Waist * 1.02f, f.Torso * 0.3f),
            V(f.Chest, f.Torso * 0.7f), V(f.Chest * 0.92f, f.Torso * 0.88f), V(f.Chest * 0.55f, f.Torso * 0.98f), V(0.2f, f.Torso * 1.03f), V(0.19f, f.Torso * 1.15f), V(0f, f.Torso * 1.16f));
        HandAt = V(0f, -f.Arm * 0.92f, f.Arm * 0.24f);
        foreach (var side in Sides)
        {
            var arm = Joint(side < 0f ? "Arm_L" : "Arm_R", f.Shoulder * side, f.Torso * 0.85f, 0f, Torso, -f.Hunch);
            Ball(arm, f.Sleeve, Vector3.zero, f.ArmRadius * 2.4f);
            Tube(arm, f.Sleeve, P(0f, 0f, 0f, f.ArmRadius), P(0.12f * side, -f.Arm * 0.45f, -0.02f, f.ArmRadius * 0.86f), P(0.04f * side, -f.Arm * 0.82f, f.Arm * 0.2f, f.ArmRadius * 0.68f));
            Ball(arm, f.Hand, HandAt, V(f.ArmRadius * 1.6f, f.ArmRadius * 2f, f.ArmRadius * 1.7f), -25f);
            if (side < 0f) ArmLeft = arm; else ArmRight = arm;
        }
        Head = Joint("Head", 0f, f.Torso * 1.1f, 0.03f, Torso, -f.Hunch);
        Dress();
    }

    protected void Belt(float width, float height, float depth, Material leather, Material buckle)
    {
        Lathe(Torso, leather, V(0f, height, 0f), new Vector2(1f, depth), V(width, -0.12f), V(width + 0.05f, -0.09f), V(width + 0.05f, 0.09f), V(width, 0.12f));
        Block(Torso, buckle, V(0f, height, (width + 0.05f) * depth), V(0.26f, 0.22f, 0.1f), 0.04f);
    }

    /// <summary>A long robe from the hips to the floor (for models without legs).</summary>
    protected void Robe(Material cloth, Material hem, float width, float hip)
    {
        Lathe(Root, cloth, Vector3.zero, new Vector2(1f, 0.88f), V(width, 0.1f), V(width * 0.92f, 0.35f), V(width * 0.72f, hip * 0.6f), V(width * 0.6f, hip), V(width * 0.5f, hip + 0.35f));
        Lathe(Root, hem, Vector3.zero, new Vector2(1f, 0.88f), V(0f, 0.05f), V(width * 0.98f, 0.04f), V(width * 1.05f, 0.12f), V(width * 0.97f, 0.28f));
        for (var i = 0; i < 9; i++) // folds
        {
            var angle = i * Mathf.PI * 2f / 9f;
            float x = Mathf.Cos(angle), z = Mathf.Sin(angle) * 0.88f;
            Thin(Root, cloth, P(x * width * 0.95f, 0.2f, z * width * 0.95f, 0.12f), P(x * width * 0.7f, hip * 0.6f, z * width * 0.7f, 0.08f), P(x * width * 0.58f, hip, z * width * 0.58f, 0.03f));
        }
    }

    /// <summary>A hood around the head joint, open to the front.</summary>
    protected void Hood(Material cloth, float size)
    {
        Ball(Head, cloth, V(0f, size * 0.5f, -size * 0.2f), V(size * 1.3f, size * 1.4f, size * 1.15f));
        Tube(Head, cloth, P(-size * 0.45f, size * 0.02f, size * 0.32f, 0.1f), P(-size * 0.56f, size * 0.6f, size * 0.34f, 0.11f), P(0f, size * 1.14f, size * 0.32f, 0.12f),
            P(size * 0.56f, size * 0.6f, size * 0.34f, 0.11f), P(size * 0.45f, size * 0.02f, size * 0.32f, 0.1f));
        Lathe(Head, cloth, V(0f, -size * 0.22f, 0f), new Vector2(1f, 0.85f), V(size * 0.95f, -0.12f), V(size * 0.8f, 0.05f), V(size * 0.5f, 0.24f));
        Spike(Head, cloth, V(0f, size * 0.95f, -size * 0.5f), V(0f, size * 0.75f, -size * 1.25f), size * 0.32f);
    }

    protected void Beard(Material hair, float width, float length, Vector3 chin)
    {
        for (var i = 0; i < 5; i++)
        {
            var x = (i - 2) * width * 0.22f;
            var reach = length * (1f - Mathf.Abs(i - 2) * 0.18f);
            Tube(Head, hair, P(chin + V(x, 0.05f, 0f), width * 0.16f), P(chin + V(x * 0.95f, -reach * 0.5f, 0.12f), width * 0.15f), P(chin + V(x * 0.5f, -reach, 0.05f), 0.03f));
        }
        foreach (var side in Sides) // moustache
            Tube(Head, hair, P(chin + V(0.03f * side, 0.16f, 0.1f), 0.08f), P(chin + V(width * 0.3f * side, 0.1f, 0.12f), 0.08f), P(chin + V(width * 0.52f * side, -0.12f, 0.02f), 0.02f));
    }
}
