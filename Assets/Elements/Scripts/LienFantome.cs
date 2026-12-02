using System;
using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Ce que les éléments et les tuiles ont besoin de savoir du fantôme. Le fantôme (Fantome.cs)
    /// remplit ces valeurs à chaque image et appelle SignalerMort() avant de réapparaître. Tant
    /// qu'aucun fantôme n'est dans la scène, les éléments qui dépendent de lui restent au repos.
    /// </summary>
    public static class LienFantome
    {
        /// <summary>Vrai quand un fantôme est dans le niveau et renseigne les valeurs ci-dessous.</summary>
        public static bool Present;

        /// <summary>Boîte de collision du fantôme, en coordonnées du monde (X/Y).</summary>
        public static Rect Boite;

        /// <summary>Le fantôme brille (dash disponible) : sert aux blocs de lumière et d'ombre.</summary>
        public static bool Brille = true;

        /// <summary>Sens où regarde le fantôme : 1 à droite, -1 à gauche.</summary>
        public static int Regard = 1;

        /// <summary>Le visuel du fantôme (les ombres poursuivantes en prennent une copie).</summary>
        public static Transform Visuel;

        /// <summary>Le fantôme est posé au sol.</summary>
        public static bool AuSol;

        /// <summary>Le fantôme a bougé depuis le début du niveau (ou depuis sa dernière mort).</summary>
        public static bool ABouge;

        /// <summary>Le fantôme est mort et pas encore réapparu.</summary>
        public static bool Mort;

        /// <summary>Position de la dernière bougie (point de réapparition), dans le monde.</summary>
        public static Vector2 Bougie;

        /// <summary>Appelé par une plateforme qui lance le fantôme (vitesse en cases/s).</summary>
        public static Action<Vector2> Propulser;

        /// <summary>Tue le fantôme (pics, ombres poursuivantes…).</summary>
        public static Action Tuer;

        /// <summary>Rend le dash du fantôme (cristaux) ; vrai s'il lui manquait.</summary>
        public static Func<bool> RechargerDash;

        /// <summary>Appelé quand le fantôme touche une bougie : il réapparaîtra là (position de son centre).</summary>
        public static Action<Vector2> AllumerBougie;

        /// <summary>À la mort du fantôme, juste avant qu'il réapparaisse : les tuiles (cristaux,
        /// sabliers…) s'y abonnent pour revenir à leur départ.</summary>
        public static event Action Reinitialisation;

        /// <summary>À appeler quand le fantôme meurt : les éléments reviennent à leur départ.</summary>
        public static void SignalerMort()
        {
            // Les sabliers reprennent l'état mémorisé à la dernière bougie
            BlocCarillon.RevenirALaBougie();
            Reinitialisation?.Invoke();
            foreach (var e in UnityEngine.Object.FindObjectsByType<ElementNiveau>(FindObjectsSortMode.None))
                e.Reinitialiser();
        }
    }
}
