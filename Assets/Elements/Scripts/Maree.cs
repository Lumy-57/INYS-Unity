using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace INYS.Elements
{
    /// <summary>
    /// Marée de ténèbres : elle part de la rangée où l'élément est posé et monte dès que le
    /// fantôme bouge. Y plonger, c'est mourir (le fantôme compare sa position à Niveau). Trop loin
    /// derrière le fantôme, elle accélère pour revenir à portée. Après une mort, elle repart sous
    /// la bougie.
    /// Le prefab a un enfant « Tenebres » (grand bloc noir) dont le haut est la surface.
    /// Dans Godot elle couvrait toute la largeur de la salle : ici le bloc fait 64 cases de large,
    /// centré sur l'élément, en attendant les salles.
    /// </summary>
    public class Maree : ElementNiveau
    {
        [Tooltip("Vitesse de montée, en cases/s (1,625 = normal, soit 26 px/s).")]
        [Range(1f / PxParCase, 200f / PxParCase)] public float vitesse = 26f / PxParCase;
        [Tooltip("Écart sous le fantôme au-delà duquel elle accélère, en cases (9,375 = normal, soit 150 px).")]
        [Range(1f, 600f / PxParCase)] public float portee = 150f / PxParCase;
        [Tooltip("Accélération quand elle est trop loin : cases/s de plus par case d'écart en trop (1,6 = normal).")]
        [Range(0f, 10f)] public float rattrapage = 1.6f;
        [Tooltip("Après une mort, elle repart à cet écart sous la bougie, en cases (6 = normal, soit 96 px).")]
        [Range(0f, 400f / PxParCase)] public float sousBougie = 96f / PxParCase;

        /// <summary>Hauteur de la surface, dans le monde.</summary>
        public float Niveau { get; private set; }

        Transform tenebres;
        float depart;

        protected override void Appliquer()
        {
            tenebres = Enfant("Tenebres");
            if (tenebres != null && !Application.isPlaying)
                Remplir(tenebres, new Rect(-32f, -40f, 64f, 40f), 2f);
        }

        void Start()
        {
            depart = transform.position.y;
            Niveau = depart;
        }

        protected override void Jouer(float dt)
        {
            if (!LienFantome.ABouge || LienFantome.Mort) return;
            float v = vitesse;
            float ecart = LienFantome.Boite.yMin - Niveau;
            if (ecart > portee) v += (ecart - portee) * rattrapage;
            Niveau += v * dt;
            Placer();
        }

        public override void Reinitialiser()
        {
            Niveau = LienFantome.Present ? Mathf.Min(depart, LienFantome.Bougie.y - sousBougie) : depart;
            Placer();
        }

        void Placer()
        {
            if (tenebres == null) return;
            Vector3 p = tenebres.position;
            p.y = Niveau - tenebres.lossyScale.y * 0.5f;
            tenebres.position = p;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Fleche(new Vector2(0.5f, 0f), new Vector2(0.5f, 1.2f), Encre);
            Note(new Vector2(0.9f, 0.8f), $"marée · {vitesse:0.##} cases/s");
        }
#endif
    }
}
