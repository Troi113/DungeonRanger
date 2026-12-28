using UnityEngine;

/// <summary>
/// Presentation only: a trap's activation bounce. The plate squeezes down flat, then puffs up a
/// little bigger than it was, and settles back.
/// </summary>
public sealed class PrototypeTrapPop : MonoBehaviour
{
    [SerializeField] private float seconds = 0.45f;
    [SerializeField] private Vector3 squeezed = new(1.08f, 0.45f, 1.08f);
    [SerializeField] private Vector3 puffed = new(1.15f, 1.35f, 1.15f);

    private Vector3 baseScale;
    private float age = -1f;

    public void Play()
    {
        if (age < 0f) baseScale = transform.localScale;
        age = 0f;
        enabled = true;
    }

    private void Update()
    {
        if (age < 0f) { enabled = false; return; }
        age += Time.deltaTime;
        var t = age / seconds;
        Vector3 shape;
        if (t < 0.3f) shape = Vector3.Lerp(Vector3.one, squeezed, Mathf.SmoothStep(0f, 1f, t / 0.3f));
        else if (t < 0.6f) shape = Vector3.Lerp(squeezed, puffed, Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.3f));
        else shape = Vector3.Lerp(puffed, Vector3.one, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
        transform.localScale = Vector3.Scale(baseScale, shape);
        if (t < 1f) return;
        transform.localScale = baseScale;
        age = -1f;
        enabled = false;
    }
}
