using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace INYS.Elements
{
    /// <summary>
    /// Œil qui regarde : il s'ouvre et se ferme sur un cycle commun à tout le niveau (3,9 s, que
    /// la musique suit). Ouvert, son regard balaie la salle jusqu'aux murs ; y rester trop
    /// longtemps tue (le fantôme compte son exposition : voir Voit()).
    /// Le prefab a un enfant « Globe » (sphère sombre) et un enfant « Pupille ».
    /// </summary>
    public class Oeil : ElementNiveau
    {
        // Mêmes valeurs que Godot (watchers.gd)
        public const float Ferme = 1.8f;      // secondes paupière fermée
        public const float Eveil = 0.5f;      // la paupière s'entrouvre : avertissement
        public const float Ouvert = 1.6f;     // regard actif
        public const float Periode = Ferme + Eveil + Ouvert;
        public const float TempsExposition = 0.55f; // secondes de regard continu avant de mourir
        public const float Recuperation = 1.5f;     // l'exposition retombe 1,5 fois plus vite

        [Tooltip("Moment où il s'ouvre dans le cycle : 0 = en même temps que les autres yeux à 0, 0,5 = une demi-période plus tard.")]
        [Range(0f, 1f)] public float decalage = 0f;
        [Tooltip("Portée du regard, en cases (9,375 = normal, soit 150 px ; un écran Godot faisait 30 × 17 cases).")]
        [Range(1f, 600f / PxParCase)] public float portee = 150f / PxParCase;

        /// <summary>Temps écoulé dans le cycle de cet œil.</summary>
        public float TempsLocal => Mathf.Repeat(Time.timeSinceLevelLoad + decalage * Periode, Periode);
        public bool EstOuvert => TempsLocal >= Ferme + Eveil;
        public bool SEveille => TempsLocal >= Ferme && !EstOuvert;

        /// <summary>Centre de l'œil dans le monde (au milieu de sa case).</summary>
        public Vector2 Centre => transform.TransformPoint(new Vector3(0.5f, 0.5f));

        Transform pupille;
        Vector3 echellePupille;

        protected override void Appliquer()
        {
            pupille = Enfant("Pupille");
            if (pupille != null && !Application.isPlaying) echellePupille = pupille.localScale;
        }

        void Start()
        {
            if (pupille != null) echellePupille = pupille.localScale;
        }

        protected override void Jouer(float dt)
        {
            if (pupille == null) return;
            float ouverture = EstOuvert ? 1f : SEveille ? 0.3f : 0f;
            pupille.localScale = new Vector3(echellePupille.x, echellePupille.y * ouverture, echellePupille.z);
        }

        /// <summary>
        /// Vrai si l'œil, ouvert, voit ce point : à portée et sans bloc solide entre les deux.
        /// Les zones en déclencheur et les murs invisibles ne cachent pas ; « ignorer » est une
        /// collision à ne pas compter.
        /// </summary>
        public bool Voit(Vector2 point, Collider ignorer = null)
        {
            if (!EstOuvert) return false;
            Vector2 c = Centre;
            if ((point - c).sqrMagnitude > portee * portee) return false;
            Vector3 de = new Vector3(c.x, c.y, transform.position.z);
            Vector3 vers = new Vector3(point.x, point.y, transform.position.z) - de;
            foreach (var h in Physics.RaycastAll(de, vers.normalized, vers.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider != ignorer && h.collider.GetComponent<INYS.Tuiles.MurInvisible>() == null) return false;
            return true;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Handles.color = new Color(1f, 1f, 1f, 0.15f);
            Handles.DrawWireDisc(transform.TransformPoint(new Vector3(0.5f, 0.5f)), Vector3.forward, portee);
            Note(new Vector2(1.1f, 0.6f), $"décalage {decalage:0.##}");
        }
#endif
    }
}
