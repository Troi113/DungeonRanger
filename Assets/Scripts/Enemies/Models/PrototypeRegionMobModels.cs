using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds a code-built model (PrototypeCreatureModel) by its name: creatures, bosses and townsfolk.</summary>
public static class PrototypeRegionMobModels
{
    private static readonly PrototypeCreatureModel[] Models =
    {
        new PrototypeSwarmModel(), new PrototypeFetidRatModel(),
        new PrototypeSkeletonModel(), new PrototypeThiefModel(), new PrototypeBanditModel(), new PrototypeShamanModel(),
        new PrototypeBatModel(), new PrototypeBruteModel(), new PrototypeShieldedBruteModel(), new PrototypeSpinnerModel(),
        new PrototypeElementalModel(), new PrototypeWarlockModel(), new PrototypeMonkModel(), new PrototypeSeniorMonkModel(),
        new PrototypeGolemModel(), new PrototypeUndeadDwarfModel(),
        new PrototypeSuccubusModel(), new PrototypeEyeModel(), new PrototypeScorpioModel(), new PrototypeAcidicScorpioModel(),
        new PrototypeLarvaModel(), new PrototypeRottingFistModel(), new PrototypeBurningFistModel(),
        new PrototypeStatueModel(), new PrototypePiranhaModel(), new PrototypeWraithModel(), new PrototypeCurseModel(),
        new PrototypeTenguModel(), new PrototypeDm300Model(), new PrototypeDwarfKingModel(), new PrototypeYogModel(),
        new PrototypeMerchantModel(), new PrototypeGhostModel(), new PrototypeWandmakerModel(), new PrototypeBlacksmithModel()
    };

    public static IReadOnlyList<PrototypeCreatureModel> All => Models;

    /// <summary>Builds the model, or returns null if this is not one of ours.</summary>
    public static GameObject Create(string id, Transform parent, float floorY)
    {
        foreach (var model in Models)
            if (model.Id == id) return model.Create(parent, floorY);
        return null;
    }
}
