using UnityEngine;

/// <summary>
/// Presentation only: a death animation for regular (non-boss) mobs. The enemy object is
/// destroyed the moment it dies, so its model is detached first and left behind: it is knocked
/// back a little and topples away from the ranger (pivoting on its bottom edge; long, low
/// bodies like rats roll onto their side instead of standing up on their tail),
/// bounces, twitches, lies still for a moment, then sinks into the floor and is removed.
/// The animated giant crab plays its own death clip instead (PrototypeCrabAnimator).
/// </summary>
public sealed class PrototypeMobDeath : MonoBehaviour
{
    [SerializeField] private float fallSeconds = 0.4f;
    [SerializeField] private float knockback = 0.5f;
    [SerializeField] private float lieSeconds = 2f;
    [SerializeField] private float sinkSeconds = 1f;
    [SerializeField] private float sinkDepth = 1.5f;

    private PrototypeEnemy enemy;

    private void Awake()
    {
        enemy = GetComponent<PrototypeEnemy>();
        if (enemy != null) enemy.Defeated += OnDefeated;
    }

    private void OnDestroy()
    {
        if (enemy != null) enemy.Defeated -= OnDefeated;
    }

    private void OnDefeated()
    {
        var player = FindAnyObjectByType<PrototypePlayerMovement>();
        var away = player != null ? transform.position - player.transform.position : -transform.forward;
        away.y = 0f;
        away = away.sqrMagnitude > 0.001f ? away.normalized : transform.right;

        for (var i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            if (!child.name.StartsWith("Model_") || child.GetComponent<PrototypeCrabAnimator>() != null) continue;
            // Some gaits lift, pitch and stretch the model; settle it flat on the floor first
            // so a rat killed mid-hop or mid-bite doesn't hang in the air.
            if (child.TryGetComponent<PrototypeMobMotion>(out var motion) && motion.SettlesOnDeath)
            {
                var flat = child.forward;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.001f) child.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                child.position = new Vector3(child.position.x, transform.position.y, child.position.z);
                child.localScale = Vector3.one;
            }
            // The model's own motion scripts follow the enemy; it has none once dead.
            foreach (var behaviour in child.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(behaviour);
            // Drop any hit-flash or sleep tint left on it (an awake mob's tint is plain white).
            foreach (var r in child.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
            child.SetParent(transform.parent, true);
            child.gameObject.AddComponent<Corpse>().Begin(away, fallSeconds, knockback, lieSeconds, sinkSeconds, sinkDepth);
        }
    }

    private sealed class Corpse : MonoBehaviour
    {
        private Vector3 away, axis, pivot;
        private float fall, push, lie, sink, depth, age, angle;

        public void Begin(Vector3 direction, float fallSeconds, float knockback, float lieSeconds, float sinkSeconds, float sinkDepth)
        {
            away = direction;
            fall = Mathf.Max(0.05f, fallSeconds);
            push = knockback;
            lie = lieSeconds;
            sink = Mathf.Max(0.05f, sinkSeconds);
            depth = sinkDepth;

            var bounds = new Bounds(transform.position, Vector3.zero);
            var any = false;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }

            // A long, low body (a rat) tipped along its length would stand up on its tail or nose,
            // so it rolls onto its side instead, toward whichever side faces away from the ranger.
            var roll = away;
            var forward = transform.forward;
            forward.y = 0f;
            var length = forward.sqrMagnitude > 0.001f
                ? Mathf.Abs(forward.normalized.x) * bounds.extents.x + Mathf.Abs(forward.normalized.z) * bounds.extents.z
                : 0f;
            if (length > bounds.extents.y)
            {
                var side = Vector3.Cross(Vector3.up, forward.normalized);
                if (Vector3.Dot(side, away) < 0f) side = -side;
                roll = side;
            }
            axis = Vector3.Cross(Vector3.up, roll).normalized;

            // Pivot on the bottom edge on the far side, so it rolls onto its side on the floor.
            var reach = Mathf.Abs(roll.x) * bounds.extents.x + Mathf.Abs(roll.z) * bounds.extents.z;
            pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) + roll * reach;
        }

        private void Update()
        {
            if (PrototypeGameUI.IsGamePaused) return;
            var dt = Time.deltaTime;
            age += dt;

            // Knocked back while it falls.
            if (age < fall)
            {
                var step = away * (push * dt / fall);
                transform.position += step;
                pivot += step;
            }

            // Topple: speeds up like it is falling, then a small bounce and a twitch.
            float target;
            if (age < fall) { var x = age / fall; target = 90f * x * x; }
            else
            {
                var b = age - fall;
                target = 90f - 10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(b / 0.2f))
                       + (b > 0.35f && b < 0.65f ? 3f * Mathf.Sin(b * 70f) : 0f);
            }
            transform.RotateAround(pivot, axis, target - angle);
            angle = target;

            var sinking = age - fall - lie;
            if (sinking > 0f) transform.position += Vector3.down * (depth * dt / sink);
            if (sinking >= sink) Destroy(gameObject);
        }
    }
}
