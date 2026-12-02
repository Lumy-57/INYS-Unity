using UnityEngine;
using UnityEngine.SceneManagement;

namespace INYS.Elements
{
    /// <summary>
    /// Bloc de sablier : chaque sablier qu'on touche se retourne et inverse tous les blocs de
    /// sablier du niveau. Chaque bougie mémorise leur état : à la mort du fantôme, ils y reviennent.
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

        static bool memorises;

        /// <summary>Appelé par une bougie que le fantôme touche : retient l'état des sabliers.</summary>
        public static void Memoriser() => memorises = Retournes;

        /// <summary>À la mort du fantôme : les sabliers reprennent l'état de la dernière bougie.</summary>
        public static void RevenirALaBougie() => Retournes = memorises;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemiseAZero()
        {
            Retournes = memorises = false;
            SceneManager.sceneLoaded -= NouvelleScene;
            SceneManager.sceneLoaded += NouvelleScene;
        }

        // Chaque niveau commence avec les sabliers au repos
        static void NouvelleScene(Scene s, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Retournes = memorises = false;
        }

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
