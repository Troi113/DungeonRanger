using UnityEngine;

/// <summary>Presentation only: the quest items' models, about one unit tall, resting on y = 0. Original work.</summary>
public static class PrototypeQuestItemModel
{
    public static void Build(string itemId, Transform parent)
    {
        var rig = new PrototypeCreatureRig();
        PrototypeMeshBuilder Paint(Color color, float smoothness = 0.2f, float glow = 0f) =>
            rig.Shape(PrototypeCreatureRig.Root, PrototypeModelPaint.Get(color, color * glow, smoothness));
        var tint = PrototypeQuestItems.ColorOf(itemId);
        switch (itemId)
        {
            case PrototypeQuestItems.Rose:
                Paint(new Color(0.3f, 0.35f, 0.18f)).Tube(new[] { new Vector4(0f, 0.03f, 0f, 0.03f), new Vector4(0.06f, 0.35f, 0f, 0.028f), new Vector4(0f, 0.68f, 0f, 0.035f) }, 8);
                Paint(new Color(0.3f, 0.35f, 0.18f)).Sheet(new[] { new Vector3(0.05f, 0.3f, 0f), new Vector3(0.18f, 0.42f, 0.05f), new Vector3(0.32f, 0.42f, 0f), new Vector3(0.18f, 0.3f, -0.05f) });
                for (var i = 0; i < 7; i++)
                {
                    var turn = Quaternion.Euler(0f, i * 137f, 0f);
                    Paint(tint).Ball(new Vector3(0f, 0.78f + i * 0.02f, 0f) + turn * new Vector3(0f, 0f, 0.13f - i * 0.014f), new Vector3(0.22f, 0.26f, 0.1f), turn * Quaternion.Euler(-18f, 0f, 0f), 12, 7);
                }
                break;
            case PrototypeQuestItems.RatSkull:
                Paint(tint).Ball(new Vector3(0f, 0.42f, -0.12f), new Vector3(0.62f, 0.6f, 0.62f), Quaternion.identity);
                Paint(tint).Tube(new[] { new Vector4(0f, 0.36f, 0.05f, 0.22f), new Vector4(0f, 0.27f, 0.36f, 0.13f), new Vector4(0f, 0.24f, 0.55f, 0.07f) });
                foreach (var side in new[] { -1f, 1f })
                {
                    Paint(Color.black).Ball(new Vector3(0.17f * side, 0.46f, 0.13f), new Vector3(0.17f, 0.19f, 0.12f), Quaternion.identity, 10, 6);
                    Paint(tint).Tube(new[] { new Vector4(0.04f * side, 0.2f, 0.54f, 0.035f), new Vector4(0.04f * side, 0.04f, 0.58f, 0.015f) }, 8);
                }
                break;
            case PrototypeQuestItems.CorpseDust:
                Paint(new Color(0.35f, 0.28f, 0.2f)).Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0.04f), new Vector2(0.38f, 0.28f),
                    new Vector2(0.24f, 0.56f), new Vector2(0.13f, 0.66f), new Vector2(0.24f, 0.8f), new Vector2(0.18f, 0.82f) }, Vector2.one);
                Paint(tint).Ball(new Vector3(0f, 0.78f, 0f), new Vector3(0.4f, 0.16f, 0.4f), Quaternion.identity, 14, 7);
                break;
            case PrototypeQuestItems.RotberrySeed:
                Paint(tint, 0.5f).Ball(new Vector3(0f, 0.34f, 0f), new Vector3(0.52f, 0.66f, 0.46f), Quaternion.identity);
                for (var i = 0; i < 8; i++)
                {
                    var outward = Quaternion.Euler(25f - i % 2 * 50f, i * 45f, 0f) * Vector3.forward;
                    var at = new Vector3(0f, 0.34f, 0f) + outward * 0.24f;
                    Paint(new Color(0.25f, 0.4f, 0.15f)).Tube(new[] { new Vector4(at.x, at.y, at.z, 0.035f), new Vector4(at.x + outward.x * 0.16f, at.y + outward.y * 0.16f, at.z + outward.z * 0.16f, 0.008f) }, 7);
                }
                break;
            case PrototypeQuestItems.PhantomFish:
                Paint(tint, 0.7f, 0.5f).Tube(new[] { new Vector4(0f, 0.35f, 0.48f, 0.04f), new Vector4(0f, 0.36f, 0.25f, 0.17f), new Vector4(0f, 0.34f, -0.05f, 0.18f), new Vector4(0f, 0.34f, -0.4f, 0.05f) });
                Paint(tint, 0.7f, 0.5f).Sheet(new[] { new Vector3(0f, 0.34f, -0.36f), new Vector3(0f, 0.62f, -0.66f), new Vector3(0f, 0.36f, -0.54f), new Vector3(0f, 0.08f, -0.66f) });
                foreach (var side in new[] { -1f, 1f }) Paint(Color.black, 0.8f).Ball(new Vector3(0.12f * side, 0.4f, 0.3f), Vector3.one * 0.07f, Quaternion.identity, 8, 5);
                break;
            case PrototypeQuestItems.DarkGold:
                var random = new System.Random(5);
                for (var i = 0; i < 6; i++)
                {
                    var turn = Quaternion.Euler(random.Next(360), random.Next(360), random.Next(360));
                    var at = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, i == 5 ? 0.42f : 0.2f, i == 5 ? 0f : 0.24f);
                    Paint(tint, 0.75f, 0.3f).Block(at, Vector3.one * (0.3f + 0.03f * i), turn, 0.05f);
                    Paint(new Color(1f, 0.75f, 0.25f), 0.8f, 0.4f).Ball(at + turn * new Vector3(0f, 0.16f, 0f), Vector3.one * 0.1f, turn, 8, 5);
                }
                break;
            default: // a fang
                Paint(tint, 0.6f).Tube(new[] { new Vector4(0f, 0.85f, 0f, 0.14f), new Vector4(0.03f, 0.5f, 0.05f, 0.11f), new Vector4(0f, 0.08f, 0.22f, 0.02f) });
                Paint(new Color(0.6f, 0.08f, 0.1f), 0.7f).Tube(new[] { new Vector4(0f, 0.12f, 0.2f, 0.035f), new Vector4(0f, 0.04f, 0.24f, 0.025f) }, 8);
                break;
        }
        rig.Finish(itemId);
        rig.Instantiate(parent);
    }
}
