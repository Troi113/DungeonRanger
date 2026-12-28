using UnityEngine;

/// <summary>
/// Presentation only: plays the giant crab's clips (Legacy Animation). Idle at rest; walkRight
/// while moving, with the crab turned so it scuttles sideways in the direction of travel and the
/// clip sped up to match its speed; a left or right claw attack (alternating) whenever the enemy
/// strikes, facing the ranger; and the death clip on a body left behind when it dies.
/// Clips that drift the root sideways are held in place.
/// </summary>
public sealed class PrototypeCrabAnimator : PrototypeCrabMotionBase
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

    private Transform turn, rootBone;
    private Animation clips;
    private Vector3 rootBoneRest;
    private float sideways, attackUntil;
    private int nextAttack;
    private string playing;
    private bool dead;

    protected override float TurnSpeed => turnSpeed;
    protected override float StrideLength => walkClipSpeed; // the clip has its own stride
    protected override bool IsReady => !dead;

    public void Setup(Transform turnPivot, Animation animation)
    {
        turn = turnPivot;
        clips = animation;
        foreach (var bone in animation.GetComponentsInChildren<Transform>(true))
            if (bone.name.StartsWith("GIANT_CRAB_ROOT")) { rootBone = bone; break; }
        if (rootBone != null) rootBoneRest = rootBone.localPosition;
        Play(idleClip, WrapMode.Loop, 0f);
    }

    protected override void OnAttacked()
    {
        if (clips == null || attackClips.Length == 0) return;
        var name = attackClips[nextAttack++ % attackClips.Length];
        if (clips.GetClip(name) == null) return;
        playing = null; // restart even if the same clip
        Play(name, WrapMode.Once, 0.08f);
        attackUntil = Time.time + clips[name].length;
    }

    /// <summary>The enemy is destroyed right away, so the model stays behind to play its death.</summary>
    protected override void OnDefeated()
    {
        if (dead || clips == null || clips.GetClip(deathClip) == null) return;
        dead = true;
        transform.SetParent(Root != null ? Root.parent : null, true);
        Play(deathClip, WrapMode.ClampForever, 0.1f);
        Destroy(gameObject, clips[deathClip].length + corpseSeconds);
    }

    protected override void LateUpdate()
    {
        if (rootBone != null)
        {
            // Keep the walk from carrying the body away from the enemy's position.
            var p = rootBone.localPosition;
            rootBone.localPosition = new Vector3(rootBoneRest.x, p.y, rootBoneRest.z);
        }
        base.LateUpdate();
    }

    protected override void Animate(float speed, float deltaTime)
    {
        var attacking = Time.time < attackUntil;
        var walking = speed > 0.3f && !attacking;
        // Sideways while scuttling: the crab's right side leads.
        sideways = Mathf.MoveTowards(sideways, walking ? 1f : 0f, sidewaysTurnSpeed * deltaTime);
        transform.SetPositionAndRotation(Root.position + JinkOffset, Facing);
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
