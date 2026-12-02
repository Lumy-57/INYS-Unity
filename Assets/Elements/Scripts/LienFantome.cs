using System;
using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Ce que les éléments ont besoin de savoir du fantôme. Il n'existe pas encore dans Unity :
    /// le futur contrôleur du fantôme remplira ces valeurs à chaque image et appellera
    /// SignalerMort(). Tant que rien n'est branché, les éléments qui dépendent du fantôme
    /// restent au repos.
    /// </summary>
    public static class LienFantome
    {
        /// <summary>Vrai quand un fantôme est dans le niveau et renseigne les valeurs ci-dessous.</summary>
        public static bool Present;

        /// <summary>Boîte de collision du fantôme, en coordonnées du monde (X/Y).</summary>
        public static Rect Boite;

        /// <summary>Le fantôme brille (dash disponible) : sert aux blocs de lumière et d'ombre.</summary>
        public static bool Brille = true;

        /// <summary>Le fantôme a bougé depuis le début du niveau (ou depuis sa dernière mort).</summary>
        public static bool ABouge;

        /// <summary>Le fantôme est mort et pas encore réapparu.</summary>
        public static bool Mort;

        /// <summary>Position de la dernière bougie (point de réapparition), dans le monde.</summary>
        public static Vector2 Bougie;

        /// <summary>Appelé par une plateforme qui lance le fantôme (vitesse en cases/s).</summary>
        public static Action<Vector2> Propulser;

        /// <summary>À appeler quand le fantôme meurt : les éléments reviennent à leur départ.</summary>
        public static void SignalerMort()
        {
            foreach (var e in UnityEngine.Object.FindObjectsByType<ElementNiveau>(FindObjectsSortMode.None))
                e.Reinitialiser();
        }
    }
}
