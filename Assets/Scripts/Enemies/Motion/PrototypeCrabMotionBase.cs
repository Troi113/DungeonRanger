using UnityEngine;

/// <summary>Both crab motions skitter sideways when the crab dodges, alternating sides.</summary>
public abstract class PrototypeCrabMotionBase : PrototypeMobMotion
{
    [SerializeField] private float jinkDistance = 0.9f;
    [SerializeField] private float jinkSeconds = 0.25f;

    private float jinkStart = -1f, jinkSide = 1f;

    protected sealed override void OnEvaded()
    {
        jinkStart = Time.time;
        jinkSide = -jinkSide;
    }

    /// <summary>World offset of the sideways skitter right now.</summary>
    protected Vector3 JinkOffset
    {
        get
        {
            var jink = jinkStart >= 0f ? Mathf.Clamp01((Time.time - jinkStart) / jinkSeconds) : 1f;
            return Root.right * (jinkSide * jinkDistance * Mathf.Sin(Mathf.PI * jink));
        }
    }
}
