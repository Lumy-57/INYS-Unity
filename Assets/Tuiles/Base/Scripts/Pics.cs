using INYS.Elements;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Pics : le fantôme qui touche leur zone meurt. La zone est celle de Godot (10 × 7 px au pied
    /// des pics), reprise du BoxCollider en déclencheur du prefab, déjà tourné dans le bon sens.
    /// </summary>
    public class Pics : MonoBehaviour
    {
        Rect zone;

        void Start()
        {
            var c = GetComponentInChildren<BoxCollider>();
            Bounds b = c != null ? c.bounds : new Bounds(transform.position, new Vector3(10f / 16f, 7f / 16f, 1f));
            zone = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        void Update()
        {
            if (LienFantome.Present && !LienFantome.Mort && zone.Overlaps(LienFantome.Boite))
                LienFantome.Tuer?.Invoke();
        }
    }
}
