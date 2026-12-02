using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Base des blocs qui apparaissent et disparaissent (carillon, lumière/ombre, rythme).
    /// Un bloc qui devrait réapparaître sur le fantôme attend qu'il en sorte.
    /// Le prefab a un enfant « Visuel » (un cube) et un BoxCollider.
    /// </summary>
    public abstract class BlocBascule : ElementNiveau
    {
        [Tooltip("Taille du bloc, en cases.")]
        public Vector2Int taille = new Vector2Int(3, 1);

        [Header("Matériaux")]
        [Tooltip("Matériau du bloc solide (Lumière, Premier temps, Solide au repos).")]
        public Material materiauPlein;
        [Tooltip("Matériau du bloc solide dans l'autre réglage (Ombre, Second temps, Solide une fois retourné).")]
        public Material materiauPleinVariante;
        [Tooltip("Matériau du bloc quand il est absent (presque transparent).")]
        public Material materiauAbsent;

        public bool Solide { get; private set; } = true;

        protected BoxCollider Corps;
        protected Renderer Rendu;

        protected override void Appliquer()
        {
            Corps = GetComponent<BoxCollider>();
            Transform v = Enfant("Visuel");
            Rendu = v != null ? v.GetComponent<Renderer>() : null;
            Remplir(v, Zone(taille));
            Collision(Corps, Zone(taille));
            MettreSolide(SolideVoulu(), true);
        }

        /// <summary>Vrai pour le second réglage du bloc (Ombre, Second temps, Solide une fois retourné).</summary>
        protected abstract bool Variante { get; }

        /// <summary>Ce que le bloc devrait être en ce moment.</summary>
        protected abstract bool SolideVoulu();

        protected override void Jouer(float dt)
        {
            bool voulu = SolideVoulu();
            // Ne pas réapparaître sur le fantôme
            if (voulu && !Solide && !LienFantome.Mort && FantomeDans(Zone(taille), -0.03f))
                voulu = false;
            MettreSolide(voulu, false);
        }

        public override void Reinitialiser() => MettreSolide(SolideVoulu(), true);

        protected void MettreSolide(bool solide, bool force)
        {
            if (solide == Solide && !force) return;
            Solide = solide;
            if (Corps != null) Corps.enabled = solide;
            if (Rendu != null)
            {
                Material m = !solide ? materiauAbsent : Variante ? materiauPleinVariante : materiauPlein;
                if (m != null) Rendu.sharedMaterial = m;
            }
        }
    }
}
