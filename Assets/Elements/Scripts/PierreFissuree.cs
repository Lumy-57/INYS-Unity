using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Pierre fissurée : elle tremble dès que le fantôme la touche, s'effondre, puis revient.
    /// Le prefab a un enfant « Visuel » (un cube) et un BoxCollider.
    /// </summary>
    public class PierreFissuree : ElementNiveau
    {
        enum Etat { Repos, Tremble, Tombee }

        [Tooltip("Taille de la pierre, en cases.")]
        public Vector2Int taille = new Vector2Int(2, 1);
        [Tooltip("Secondes de tremblement avant qu'elle tombe (0,45 = normal).")]
        [Range(0.05f, 3f)] public float tremble = 0.45f;
        [Tooltip("Secondes avant qu'elle revienne (2 = normal).")]
        [Range(0.2f, 10f)] public float retour = 2f;

        [Header("Matériaux")]
        public Material materiauPlein;
        [Tooltip("Matériau quand elle est tombée (presque transparent).")]
        public Material materiauAbsent;

        Etat etat = Etat.Repos;
        float minuteur;
        BoxCollider corps;
        Transform visuel;
        Renderer rendu;

        protected override void Appliquer()
        {
            corps = GetComponent<BoxCollider>();
            visuel = Enfant("Visuel");
            rendu = visuel != null ? visuel.GetComponent<Renderer>() : null;
            Remplir(visuel, Zone(taille));
            Collision(corps, Zone(taille));
        }

        /// <summary>Fait trembler la pierre comme si le fantôme la touchait.</summary>
        [ContextMenu("Tester : toucher la pierre")]
        public void Toucher()
        {
            if (etat != Etat.Repos) return;
            etat = Etat.Tremble;
            minuteur = tremble;
        }

        protected override void Jouer(float dt)
        {
            Rect zone = Zone(taille);
            switch (etat)
            {
                case Etat.Repos:
                    // Un contact par le dessus ou par le côté suffit
                    if (!LienFantome.Mort && FantomeDans(zone, 1.5f / PxParCase)) Toucher();
                    break;
                case Etat.Tremble:
                    minuteur -= dt;
                    if (visuel != null)
                        visuel.localPosition = new Vector3(zone.center.x + Random.Range(-1f, 1f) / PxParCase, zone.center.y, 0f);
                    if (minuteur <= 0f)
                    {
                        etat = Etat.Tombee;
                        minuteur = retour;
                        MettreSolide(false);
                    }
                    break;
                case Etat.Tombee:
                    minuteur -= dt;
                    // Elle ne revient pas sur le fantôme
                    if (minuteur <= 0f && !FantomeDans(zone, 1f / PxParCase)) Reinitialiser();
                    break;
            }
        }

        public override void Reinitialiser()
        {
            etat = Etat.Repos;
            minuteur = 0f;
            Remplir(visuel, Zone(taille));
            MettreSolide(true);
        }

        void MettreSolide(bool solide)
        {
            if (corps != null) corps.enabled = solide;
            if (rendu != null)
            {
                Material m = solide ? materiauPlein : materiauAbsent;
                if (m != null) rendu.sharedMaterial = m;
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos() => Note(new Vector2(0.1f, taille.y + 0.3f), $"{tremble:0.##} s · {retour:0.#} s");
#endif
    }
}
