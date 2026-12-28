using UnityEngine;

/// <summary>
/// Presentation only: base of every code-driven creature motion. It follows the enemy root, turns
/// smoothly toward where the root faces, measures how fast it moves (Blend, Phase) and listens to
/// the enemy's events. Subclasses pose the model in Animate.
/// </summary>
public abstract class PrototypeMobMotion : MonoBehaviour
{
    private Vector3 lastPosition;
    private PrototypeEnemy enemy;

    protected Transform Root { get; private set; }
    /// <summary>The smoothed facing; Animate places the model with it.</summary>
    protected Quaternion Facing { get; private set; }
    /// <summary>0 at rest, 1 while walking.</summary>
    protected float Blend { get; private set; }
    /// <summary>Radians through the stride, driven by the distance covered.</summary>
    protected float Phase { get; set; }

    protected abstract float TurnSpeed { get; }
    protected abstract float StrideLength { get; }
    protected virtual float StrideRadians => Mathf.PI * 2f;
    protected virtual float BlendSpeed => 8f;
    protected virtual float MovingSpeed => 0.2f;
    /// <summary>False until the model's parts are set up.</summary>
    protected virtual bool IsReady => true;

    /// <summary>True when the model must be laid flat on the floor before its death fall (it lifts or stretches while alive).</summary>
    public virtual bool SettlesOnDeath => false;

    /// <summary>Poses and places the model; `speed` is in world units per second. Not called while paused.</summary>
    protected abstract void Animate(float speed, float deltaTime);
    protected virtual void OnBegin() { }
    protected virtual void OnAttacked() { }
    protected virtual void OnEvaded() { }
    protected virtual void OnDefeated() { }

    private void Start()
    {
        Root = transform.parent;
        if (Root == null) return;
        lastPosition = Root.position;
        Facing = Root.rotation;
        enemy = Root.GetComponent<PrototypeEnemy>();
        if (enemy != null)
        {
            enemy.Attacked += OnAttacked;
            enemy.Evaded += OnEvaded;
            enemy.Defeated += OnDefeated;
        }
        OnBegin();
    }

    protected virtual void OnDestroy()
    {
        if (enemy == null) return;
        enemy.Attacked -= OnAttacked;
        enemy.Evaded -= OnEvaded;
        enemy.Defeated -= OnDefeated;
    }

    protected virtual void LateUpdate()
    {
        if (Root == null || !IsReady) return;
        var deltaTime = Time.deltaTime;
        var moved = Root.position - lastPosition;
        moved.y = 0f;
        lastPosition = Root.position;
        // Paused games have no elapsed time; hold the current pose.
        if (deltaTime <= 0f) return;
        var distance = moved.magnitude;
        Blend = Mathf.MoveTowards(Blend, distance / deltaTime > MovingSpeed ? 1f : 0f, BlendSpeed * deltaTime);
        Phase += distance / StrideLength * StrideRadians;
        Facing = Quaternion.Slerp(Facing, Root.rotation, 1f - Mathf.Exp(-TurnSpeed * deltaTime));
        Animate(distance / deltaTime, deltaTime);
    }
}
