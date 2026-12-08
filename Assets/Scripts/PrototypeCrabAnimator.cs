using UnityEngine;

/// <summary>
/// Presentation only: plays the giant crab's clips (Legacy Animation). Idle at rest; walkRight
/// while moving, with the crab turned so it scuttles sideways in the direction of travel and the
/// clip sped up to match its speed; a left or right claw attack (alternating) whenever the enemy
/// strikes, facing the ranger; and the death clip on a body left behind when it dies.
/// Clips that drift the root sideways are held in place.
/// </summary>
public sealed class PrototypeCrabAnimator : MonoBehaviour
{
    [SerializeField] private string idleClip = "idle";
    [SerializeField] private string walkClip = "walkRight";
    [SerializeField] private string[] attackClips = { "ClawAttackLeft", "clawAttackRight" };
    [SerializeField] private string deathClip = "death";
    [Tooltip("World speed at which the walk clip plays at normal speed.")]
    [SerializeField] private float walkClipSpeed = 7f;
    [SerializeField] private float turnSpeed = 14f;
    [SerializeField] private float sidewaysTurnSpeed = 8f;
    [SerializeField] private float corpseSeconds = 2.5f;
    [SerializeField] private float jinkDistance = 0.9f;
    [SerializeField] private float jinkSeconds = 0.25f;

    private Transform root, turn, rootBone;
    private Animation clips;
    private PrototypeEnemy enemy;
    private Vector3 lastPosition, rootBoneRest;
    private Quaternion facing;
    private float sideways, attackUntil;
    private int nextAttack;
    private float jinkStart = -1f, jinkSide = 1f;
    private string playing;
    private bool dead;

    public void Setup(Transform turnPivot, Animation animation)
    {
        turn = turnPivot;
        clips = animation;
        foreach (var bone in animation.GetComponentsInChildren<Transform>(true))
            if (bone.name.StartsWith("GIANT_CRAB_ROOT")) { rootBone = bone; break; }
        if (rootBone != null) rootBoneRest = rootBone.localPosition;
        Play(idleClip, WrapMode.Loop, 0f);
    }

    private void Start()
    {
        root = transform.parent;
        if (root == null) return;
        lastPosition = root.position;
        facing = root.rotation;
        enemy = root.GetComponent<PrototypeEnemy>();
        if (enemy == null) return;
        enemy.Attacked += OnAttacked;
        enemy.Defeated += OnDefeated;
        enemy.Evaded += OnEvaded;
    }

    private void OnDestroy()
    {
        if (enemy == null) return;
        enemy.Attacked -= OnAttacked;
        enemy.Defeated -= OnDefeated;
        enemy.Evaded -= OnEvaded;
    }

    /// <summary>A quick sideways skitter out of the way, alternating sides.</summary>
    private void OnEvaded()
    {
        jinkStart = Time.time;
        jinkSide = -jinkSide;
    }

    private void OnAttacked()
    {
        if (clips == null || attackClips.Length == 0) return;
        var name = attackClips[nextAttack++ % attackClips.Length];
        if (clips.GetClip(name) == null) return;
        playing = null; // restart even if the same clip
        Play(name, WrapMode.Once, 0.08f);
        attackUntil = Time.time + clips[name].length;
    }

    /// <summary>The enemy is destroyed right away, so the model stays behind to play its death.</summary>
    private void OnDefeated()
    {
        if (dead || clips == null || clips.GetClip(deathClip) == null) return;
        dead = true;
        transform.SetParent(root != null ? root.parent : null, true);
        Play(deathClip, WrapMode.ClampForever, 0.1f);
        Destroy(gameObject, clips[deathClip].length + corpseSeconds);
    }

    private void LateUpdate()
    {
        if (rootBone != null)
        {
            // Keep the walk from carrying the body away from the enemy's position.
            var p = rootBone.localPosition;
            rootBone.localPosition = new Vector3(rootBoneRest.x, p.y, rootBoneRest.z);
        }
        if (dead || root == null) return;
        var deltaTime = Time.deltaTime;
        var moved = root.position - lastPosition;
        moved.y = 0f;
        lastPosition = root.position;
        if (deltaTime <= 0f) return;

        var speed = moved.magnitude / deltaTime;
        var attacking = Time.time < attackUntil;
        var walking = speed > 0.3f && !attacking;
        // Sideways while scuttling: the crab's right side leads.
        sideways = Mathf.MoveTowards(sideways, walking ? 1f : 0f, sidewaysTurnSpeed * deltaTime);
        facing = Quaternion.Slerp(facing, root.rotation, 1f - Mathf.Exp(-turnSpeed * deltaTime));
        var jink = jinkStart >= 0f ? Mathf.Clamp01((Time.time - jinkStart) / jinkSeconds) : 1f;
        var jinkOffset = root.right * (jinkSide * jinkDistance * Mathf.Sin(Mathf.PI * jink));
        transform.SetPositionAndRotation(root.position + jinkOffset, facing);
        turn.localRotation = Quaternion.Euler(0f, -90f * sideways, 0f);

        if (attacking) return;
        if (walking)
        {
            Play(walkClip, WrapMode.Loop, 0.12f);
            if (clips != null && clips.GetClip(walkClip) != null) clips[walkClip].speed = Mathf.Clamp(speed / walkClipSpeed, 0.6f, 3f);
        }
        else Play(idleClip, WrapMode.Loop, 0.2f);
    }

    private void Play(string clipName, WrapMode wrap, float fade)
    {
        if (clips == null || playing == clipName || clips.GetClip(clipName) == null) return;
        playing = clipName;
        clips[clipName].wrapMode = wrap;
        if (fade <= 0f) clips.Play(clipName);
        else clips.CrossFade(clipName, fade);
    }
}
