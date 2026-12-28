using UnityEngine;

/// <summary>
/// Base of everything that flies straight: each frame it looks for something to hit on the next
/// step, moves, then ends at the end of its range. Subclasses say what counts as a hit and what
/// happens. Flight stops while the game is paused.
/// </summary>
public abstract class PrototypeProjectileBase : MonoBehaviour
{
    private float speed;
    private float remaining;

    protected Vector3 Direction { get; private set; }

    protected void Launch(Vector3 direction, float flightSpeed, float range)
    {
        Direction = direction.normalized;
        speed = flightSpeed;
        remaining = range;
    }

    /// <summary>Checks the next `step` units and deals with a hit; true when the flight is over.</summary>
    protected abstract bool HitOnStep(float step);
    /// <summary>Just moved; true when the flight is over (hits checked where it is, not on the way).</summary>
    protected virtual bool HitAfterStep() => false;
    /// <summary>Reached the end of its range.</summary>
    protected virtual void OnRangeEnd() => Destroy(gameObject);

    private void Update()
    {
        if (PrototypeGameUI.IsGamePaused) return;
        var step = Mathf.Min(speed * Time.deltaTime, remaining);
        if (HitOnStep(step)) return;
        transform.position += Direction * step;
        remaining -= step;
        if (HitAfterStep()) return;
        if (remaining <= 0f) OnRangeEnd();
    }
}
