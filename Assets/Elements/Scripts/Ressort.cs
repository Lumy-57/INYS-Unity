using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Ressort : posé sur le sol (dans la case juste au-dessus), il propulse le fantôme vers le
    /// haut et lui rend son dash. C'est le fantôme qui lit « Force » quand il touche Detection
    /// (12 × 6 px au pied de la case, comme dans Godot) sans monter vite.
    /// </summary>
    public class Ressort : ElementNiveau
    {
        /// <summary>Gravité du fantôme dans Godot (950 px/s²), en cases/s², pour l'aperçu.</summary>
        public const float GraviteGodot = 950f / PxParCase;

        [Tooltip("Vitesse de la propulsion, en cases/s (26,875 = normal, soit 430 px/s).")]
        [Range(100f / PxParCase, 1000f / PxParCase)] public float force = 430f / PxParCase;

        /// <summary>Zone qui déclenche le ressort, relative au point de l'élément (12 × 6 px de Godot).</summary>
        public static readonly Rect Detection = new Rect(2f / 16f, 0f, 12f / 16f, 6f / 16f);

        Transform plateau, spirale;
        Vector3 placePlateau, echelleSpirale;
        float tasse;

        protected override void Appliquer()
        {
            plateau = Enfant("Plateau");
            spirale = Enfant("Spirale");
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, new Rect(1f / 16f, 0f, 14f / 16f, 10f / 16f)); }
        }

        void Start()
        {
            if (plateau != null) placePlateau = plateau.localPosition;
            if (spirale != null) echelleSpirale = spirale.localScale;
        }

        /// <summary>Appelé par le fantôme qu'il lance : le plateau s'enfonce puis remonte.</summary>
        public void Detendre() => tasse = 1f;

        protected override void Jouer(float dt)
        {
            if (tasse <= 0f) return;
            tasse = Mathf.MoveTowards(tasse, 0f, dt * 4f);
            // Comme dans Godot : le plateau descend de 3 px au plus fort
            if (plateau != null) plateau.localPosition = placePlateau + Vector3.down * (3f / 16f) * tasse;
            if (spirale != null)
            {
                float h = echelleSpirale.y * (1f - 0.75f * tasse);
                spirale.localScale = new Vector3(echelleSpirale.x, h, echelleSpirale.z);
                spirale.localPosition = new Vector3(spirale.localPosition.x, 2f / 16f + h * 0.5f, spirale.localPosition.z);
            }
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
