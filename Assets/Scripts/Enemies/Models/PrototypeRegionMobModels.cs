using UnityEngine;

/// <summary>Finds the model (PrototypeCreatureModel) of a creature below the sewers by its name.</summary>
public static class PrototypeRegionMobModels
{
    private static readonly PrototypeCreatureModel[] Models =
    {
        new PrototypeBoneGuardModel(),
        new PrototypeCutpurseModel(),
        new PrototypeCellKeeperModel(),
        new PrototypeCaveBatModel(),
        new PrototypeStoneBruteModel(),
        new PrototypeWebSpinnerModel(),
        new PrototypeEmberWispModel(),
        new PrototypeClaySentryModel(),
        new PrototypeHexerModel(),
        new PrototypeGloomHoundModel(),
        new PrototypeHollowEyeModel(),
        new PrototypeCinderFiendModel(),
        new PrototypeTurnkeyModel(),
        new PrototypeOldRumbleModel(),
        new PrototypeBrassMagistrateModel(),
        new PrototypeUnlitModel()
    };

    /// <summary>Builds the model, or returns null if this is not one of ours.</summary>
    public static GameObject Create(string id, Transform parent, float floorY)
    {
        foreach (var model in Models)
            if (model.Id == id) return model.Create(parent, floorY);
        return null;
    }
}
