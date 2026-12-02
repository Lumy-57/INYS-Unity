using System;
using System.Collections.Generic;
using UnityEngine;

namespace INYS.Hub
{
    /// <summary>
    /// Sauvegarde de la progression : chapitres terminés et étincelles trouvées (PlayerPrefs).
    /// Un chapitre appelle Transition.TerminerChapitre() quand on le finit.
    /// </summary>
    public static class Progression
    {
        const string CleChapitres = "inys.chapitres.termines";
        const string CleEtincelles = "inys.etincelles";

        static HashSet<string> termines, etincelles;

        static HashSet<string> Termines => termines ??= Lire(CleChapitres);
        static HashSet<string> EtincellesTrouvees => etincelles ??= Lire(CleEtincelles);

        public static bool EstTermine(string id) => !string.IsNullOrEmpty(id) && Termines.Contains(id);

        public static void Terminer(string id)
        {
            if (!string.IsNullOrEmpty(id) && Termines.Add(id)) Ecrire(CleChapitres, Termines);
        }

        public static int Etincelles => EtincellesTrouvees.Count;

        /// <summary>Compte une étincelle, une seule fois par clé (par ex. « chapitre-1/niveau-2 »).</summary>
        public static bool DonnerEtincelle(string cle)
        {
            if (string.IsNullOrEmpty(cle) || !EtincellesTrouvees.Add(cle)) return false;
            Ecrire(CleEtincelles, EtincellesTrouvees);
            return true;
        }

        /// <summary>Vrai s'il y a déjà une progression sauvegardée.</summary>
        public static bool ExisteUnePartie => Termines.Count > 0 || EtincellesTrouvees.Count > 0;

        /// <summary>Efface la progression (nouvelle partie). Les réglages ne sont pas touchés.</summary>
        public static void Reinitialiser()
        {
            PlayerPrefs.DeleteKey(CleChapitres);
            PlayerPrefs.DeleteKey(CleEtincelles);
            PlayerPrefs.Save();
            termines = null;
            etincelles = null;
        }

        /// <summary>Relit la sauvegarde (après une modification depuis l'éditeur).</summary>
        public static void Recharger()
        {
            termines = null;
            etincelles = null;
        }

        static HashSet<string> Lire(string cle) =>
            new HashSet<string>(PlayerPrefs.GetString(cle, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));

        static void Ecrire(string cle, HashSet<string> valeurs)
        {
            PlayerPrefs.SetString(cle, string.Join("|", valeurs));
            PlayerPrefs.Save();
        }
    }
}
