using UnityEngine;

/// <summary>Someone with a request: the conversation itself is the quest's (PrototypeQuest.Talk).</summary>
public sealed class PrototypeQuestGiver : PrototypeNpc
{
    private PrototypeQuest quest;

    public override string DisplayName => quest.GiverName;
    public override string ModelName => quest.GiverModel;
    protected override Color LightColor => quest.GiverLight;

    public override void Interact(PrototypePlayerMovement player) => quest.Talk(player, this);

    public static void Create(Transform floor, Vector2Int cell, PrototypeQuest quest)
    {
        var giver = Place<PrototypeQuestGiver>(floor, PrototypeLevelGenerator.GridToWorld(cell, 0f));
        giver.quest = quest;
        giver.ShowModel();
    }

    /// <summary>Their business here is done.</summary>
    public void Leave()
    {
        PrototypeGameFeel.Sparks(transform.position + Vector3.up * 1.5f, LightColor, 40);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
