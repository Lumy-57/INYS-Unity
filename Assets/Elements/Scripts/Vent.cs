using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Vent : une zone qui pousse le fantôme tant qu'il est dedans. Vers le haut, il le soulève ;
    /// vers le bas, il le plaque plus vite qu'une chute ; de côté, il l'emporte au sol comme en
    /// l'air. Le dash passe à travers sans être dévié. C'est le fantôme qui lit ces valeurs en
    /// entrant dans la zone (BoxCollider en déclencheur).
    /// </summary>
    public class Vent : ElementNiveau
    {
        public enum Sens { Haut, Bas, Gauche, Droite }

        // Valeurs de Godot pour une force de 1, en cases/s
        public const float MonteeNormale = 170f / PxParCase;
        public const float DescenteNormale = 300f / PxParCase;
        public const float CoteNormal = 110f / PxParCase;

        [Tooltip("Taille de la zone, en cases.")]
        public Vector2Int taille = new Vector2Int(2, 4);
        [Tooltip("Sens du vent.")]
        public Sens direction = Sens.Haut;
        [Tooltip("Force du vent : 1 = normal (vers le haut, il monte à 10,6 cases/s ; vers le bas, 18,75 ; de côté, il ajoute 6,9). 2 = deux fois plus fort, 0,5 = moitié moins.")]
        [Range(0.1f, 3f)] public float force = 1f;

        public Vector2 Direction => direction switch
        {
            Sens.Haut => Vector2.up,
            Sens.Bas => Vector2.down,
            Sens.Gauche => Vector2.left,
            _ => Vector2.right,
        };

        protected override void Appliquer()
        {
            Remplir(Enfant("Visuel"), Zone(taille), 0.05f);
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, Zone(taille)); }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Rect r = Zone(taille);
            Pointilles(r, Doux);
            // Une flèche par case, plus longue quand le vent est fort
            float l = Mathf.Clamp(4f + 4f * force, 5f, 14f) / PxParCase;
            Vector2 d = Direction;
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++)
                {
                    var c = new Vector2(x + 0.5f, y + 0.5f);
                    Fleche(c - d * l * 0.5f, c + d * l * 0.5f, Encre);
                }
            Note(new Vector2(0.1f, r.height + 0.3f), $"vent ×{force:0.##}");
        }
#endif
    }
}
