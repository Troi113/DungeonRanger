using System.Collections;
using UnityEngine;

/// <summary>
/// A shooter that visibly gathers its power first (Gnoll Shaman, Evil Eye), which leaves the hero
/// a moment to step aside, tumble or break the line of sight.
/// </summary>
public abstract class PrototypeCasterEnemy : PrototypeRangedEnemy
{
    [SerializeField] private float windupSeconds = 0.6f;
    [SerializeField] private float sparkInterval = 0.12f;

    private bool casting;

    protected float WindupSeconds => windupSeconds;
    protected override bool IsBusy => casting;

    /// <summary>The spell goes off; `aim` is where the hero stood when the cast began.</summary>
    protected abstract void Release(Vector3 aim);
    protected virtual void OnWindup(Vector3 aim) { }

    protected sealed override void Shoot(Vector3 planarOffset) => StartCoroutine(Cast(planarOffset));

    private IEnumerator Cast(Vector3 aim)
    {
        casting = true;
        OnWindup(aim);
        for (var time = 0f; time < windupSeconds; time += sparkInterval)
        {
            PrototypeGameFeel.Sparks(transform.position + Vector3.up * 1.2f, Mob.BoltColor, 3);
            yield return new WaitForSeconds(sparkInterval);
        }
        casting = false;
        if (IsAlive && !IsParalyzed && Player != null) Release(aim);
    }

    // A floor that is switched off stops the cast halfway.
    private void OnDisable() => casting = false;
}
