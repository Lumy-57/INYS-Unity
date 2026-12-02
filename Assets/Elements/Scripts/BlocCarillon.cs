using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Bloc de sablier : chaque sablier qu'on touche se retourne et inverse tous les blocs de
    /// sablier du niveau. L'état est mémorisé à chaque bougie (à faire avec les bougies).
    /// </summary>
    public class BlocCarillon : BlocBascule
    {
        public enum Etat { SolideAuRepos, SolideUneFoisRetourne }

        [Tooltip("Solide au repos (avant le premier sablier), ou solide une fois les sabliers retournés.")]
        public Etat etat = Etat.SolideAuRepos;

        /// <summary>Vrai quand les sabliers du niveau sont retournés.</summary>
        public static bool Retournes { get; private set; }

        /// <summary>À appeler par un sablier touché : inverse tous les blocs de sablier.</summary>
        public static void RetournerTous() => Retournes = !Retournes;

        /// <summary>Remet les sabliers à l'état voulu (par exemple celui mémorisé à la bougie).</summary>
        public static void FixerRetournes(bool retournes) => Retournes = retournes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemiseAZero() => Retournes = false;

        protected override bool Variante => etat == Etat.SolideUneFoisRetourne;

        protected override bool SolideVoulu() =>
            (etat == Etat.SolideAuRepos) != (Application.isPlaying && Retournes);

        [ContextMenu("Tester : retourner les sabliers")]
        void Tester() => RetournerTous();

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Pointilles(Zone(taille), Encre);
            Note(new Vector2(0.1f, taille.y + 0.3f), etat == Etat.SolideAuRepos ? "au repos" : "retourné");
        }
#endif
    }
}
