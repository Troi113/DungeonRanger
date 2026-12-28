using UnityEngine;

/// <summary>
/// The hero's class (PrototypeHeroKind) and mastery (PrototypeMastery), and every rule they change. Other systems ask here (attack
/// damage, dodging, speed, recharge...) instead of checking the class themselves. The class is
/// chosen in the main menu; the mastery after the prison's boss, in the talents panel (O).
/// </summary>
public sealed class PrototypeHero : MonoBehaviour
{
    /// <summary>Bosses from this region on (0 = sewers) unlock the mastery.</summary>
    public const int SubclassRegion = 1;

    /// <summary>The class the next created hero gets (kept when a run is restarted).</summary>
    public static PrototypeHeroClass Selected { get; set; } = PrototypeHeroClass.Hunter;

    [SerializeReference] private PrototypeHeroKind kind;
    [SerializeReference] private PrototypeMastery mastery = new PrototypeNoMastery();

    private PrototypePlayerStats stats;
    private PrototypeInventory inventory;
    private PrototypeSpecialAttack specialAttack;

    public PrototypeHeroKind Info => kind;
    public PrototypeHeroClass Class => kind.Class;
    public PrototypeSubclass Subclass => mastery.Kind;
    public PrototypeSpecialAttack SpecialAttack => specialAttack;
    public PrototypePlayerStats Stats => stats;
    public PrototypeInventory Inventory => inventory;
    public bool SubclassUnlocked { get; private set; }
    public bool CanChooseSubclass => SubclassUnlocked && Subclass == PrototypeSubclass.None;
    public string Title => Subclass == PrototypeSubclass.None ? Info.Name : $"{Info.Name} - {Subclass}";

    private void Awake()
    {
        stats = GetComponent<PrototypePlayerStats>();
        inventory = GetComponent<PrototypeInventory>();
        Become(Selected);
    }

    private void Become(PrototypeHeroClass heroClass)
    {
        kind = PrototypeHeroClasses.Create(heroClass);
        specialAttack = kind.CreateSpecialAttack();
    }

    // ---------------- Start, save, load ----------------

    /// <summary>A new hero's health, strength and equipment (a continued run replaces all of it).</summary>
    public void GiveStartingKit()
    {
        stats.SetStartingStats(Info.Health, Info.Strength);
        kind.GiveStartingKit(this);
    }

    public void Wear(PrototypeInventoryItem item) => inventory.SetSlot((int)PrototypeInventory.SlotFor(item) - 1, item);

    /// <summary>Call once the run's item names are shuffled: a hero knows their own starting ring.</summary>
    public void LearnStartingItems() => kind.LearnStartingItems();

    public void Save(PrototypeSaveData data)
    {
        data.HeroClass = (int)Class;
        data.Subclass = (int)Subclass;
        data.SubclassUnlocked = SubclassUnlocked;
    }

    public void Restore(PrototypeSaveData data)
    {
        Become(Selected = PrototypeHeroClasses.Of(data.HeroClass).Class);
        var saved = (PrototypeSubclass)data.Subclass;
        mastery = PrototypeHeroClasses.Create(saved == Info.First || saved == Info.Second ? saved : PrototypeSubclass.None);
        SubclassUnlocked = data.SubclassUnlocked;
    }

    // ---------------- Mastery ----------------

    /// <summary>True when this opens the choice (false if it was open or made already).</summary>
    public bool UnlockSubclass()
    {
        if (SubclassUnlocked) return false;
        SubclassUnlocked = true;
        return true;
    }

    public void ChooseSubclass(PrototypeSubclass subclass)
    {
        if (!CanChooseSubclass || (subclass != Info.First && subclass != Info.Second)) return;
        mastery = PrototypeHeroClasses.Create(subclass);
        PrototypeGameUI.ShowNotice($"You are now a {subclass}!");
        PrototypeGameFeel.Sparks(transform.position + Vector3.up * 1.5f, Info.Color, 30);
    }

    // ---------------- Attacks ----------------

    /// <summary>Extra damage of the J attack from levels.</summary>
    public int SpecialBonus => kind.SpecialBonus(stats.Level);
    public bool IgnoresArmor => mastery.IgnoresArmor;
    public bool NeverMissesUpClose => kind.NeverMissesUpClose || mastery.NeverMissesUpClose;

    /// <summary>Sneak attacks: some heroes hit enemies that have not noticed them much harder.</summary>
    public int SneakMultiplier(PrototypeEnemy enemy)
    {
        if (enemy == null || !enemy.IsUnaware) return 1;
        var multiplier = mastery.SneakMultiplier(kind.SneakMultiplier);
        if (multiplier > 1) PrototypeFloatingText.Say(enemy.transform.position + Vector3.up * 2.6f, "sneak attack!", Info.Color);
        return multiplier;
    }

    /// <summary>A melee hit's final damage against this enemy.</summary>
    public int MeleeDamage(int damage, PrototypeEnemy enemy)
    {
        damage += kind.MeleeBonus(stats.Level);
        var multiplier = mastery.ModifyMelee(this, ref damage);
        return Mathf.RoundToInt(damage * multiplier) * SneakMultiplier(enemy);
    }

    /// <summary>The wand in the wand slot, or null.</summary>
    public PrototypeInventoryItem EquippedWand
    {
        get
        {
            var item = inventory.GetSlot((int)PrototypeInventory.WandSlot - 1);
            return item != null && PrototypeWands.IsWand(item.ItemId) ? item : null;
        }
    }

    public void OnKill()
    {
        if (!stats.IsDead) mastery.OnKill(this);
    }

    // ---------------- Everything else ----------------

    public bool RollDodge() => mastery.RollDodge();
    public float SpeedMultiplier => mastery.SpeedMultiplier;
    public float WandRechargeMultiplier => kind.WandRechargeMultiplier;
    public float HungerMultiplier => kind.HungerMultiplier;
    public int BarkskinBonus => mastery.BarkskinBonus(stats.Level);
    public bool HasKeenEyes => kind.HasKeenEyes;
    public int SenseCells => kind.SenseCells;
    /// <summary>A proper meal.</summary>
    public void OnMeal() => kind.OnMeal(this);
}
