using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Ressort : posé sur le sol (dans la case juste au-dessus), il propulse le fantôme vers le
    /// haut et lui rend son dash. C'est le fantôme qui lit « Force » en touchant sa zone
    /// (BoxCollider en déclencheur sur le plateau).
    /// </summary>
    public class Ressort : ElementNiveau
    {
        /// <summary>Gravité du fantôme dans Godot (950 px/s²), en cases/s², pour l'aperçu.</summary>
        public const float GraviteGodot = 950f / PxParCase;

        [Tooltip("Vitesse de la propulsion, en cases/s (26,875 = normal, soit 430 px/s).")]
        [Range(100f / PxParCase, 1000f / PxParCase)] public float force = 430f / PxParCase;

        protected override void Appliquer()
        {
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, new Rect(1f / 16f, 0f, 14f / 16f, 10f / 16f)); }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            // La hauteur atteinte, à peu près (sans tenir la touche de saut)
            float h = force * force / (2f * GraviteGodot);
            Gizmos.color = Doux;
            Gizmos.DrawLine(transform.TransformPoint(new Vector3(0.5f, 0.5f)), transform.TransformPoint(new Vector3(0.5f, 0.5f + h)));
            Note(new Vector2(0.6f, 0.5f + h), $"{force:0.##}");
        }
#endif
    }
}
