using UnityEngine;

/// <summary>
/// Evil Eye: stares down a line, then burns everything along it. The line is fixed the moment it
/// starts to stare, so a hero who leaves it is safe.
/// </summary>
public sealed class PrototypeEyeEnemy : PrototypeCasterEnemy
{
    [SerializeField] private float rayHalfWidth = 1.1f;
    [SerializeField] private float rayCells = 10f;

    private Vector3 Origin => new(transform.position.x, 1.5f, transform.position.z);

    protected override void OnWindup(Vector3 aim) => PrototypeDeathRay.Aim(transform.parent, Origin, End(aim), Mob.BoltColor, WindupSeconds);

    protected override void Release(Vector3 aim)
    {
        var end = End(aim);
        PrototypeDeathRay.Fire(transform.parent, Origin, end, Mob.BoltColor);
        if (Player.IsTumbling) return;
        var direction = aim.normalized;
        var offset = Player.transform.position - transform.position;
        offset.y = 0f;
        var along = Vector3.Dot(offset, direction);
        if (along < 0f || along > (end - Origin).magnitude + 0.5f || (offset - direction * along).magnitude > rayHalfWidth) return;
        ResolveHit(RollAttackDamage());
    }

    private Vector3 End(Vector3 aim)
    {
        var direction = aim.normalized;
        return Origin + direction * PrototypeSolids.FreeDistance(Origin, direction, rayCells * PrototypeLevelGenerator.TileSize);
    }
}
