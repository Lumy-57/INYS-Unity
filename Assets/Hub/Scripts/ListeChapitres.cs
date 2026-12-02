using System;
using System.Collections.Generic;
using UnityEngine;

namespace INYS.Hub
{
    /// <summary>Un chapitre du jeu, tel qu'un tableau du hub le présente.</summary>
    [Serializable]
    public class Chapitre
    {
        [Tooltip("Identifiant unique, gardé dans la sauvegarde : ne plus le changer une fois des parties jouées.")]
        public string id = "chapitre";
        public string titre = "Chapitre";
        [Tooltip("Scène chargée en entrant dans le tableau."), ChampScene]
        public string scene;
        [Tooltip("Image peinte sur la toile (vide = la teinte seule).")]
        public Texture2D image;
        public Color teinte = new Color(0.55f, 0.6f, 0.75f);

        [Header("Déblocage (toutes les conditions doivent être remplies)")]
        [Tooltip("Il faut avoir terminé le chapitre placé juste avant dans la liste.")]
        public bool apresLePrecedent = true;
        [Tooltip("Chapitres à avoir terminés (identifiants), en plus du précédent."), ChoixChapitre]
        public List<string> chapitresRequis = new List<string>();
        [Tooltip("Nombre d'étincelles à avoir trouvées.")]
        [Min(0)] public int etincellesRequises;
        [Tooltip("Le tableau n'apparaît pas du tout tant que le chapitre est verrouillé.")]
        public bool cacheTantQueVerrouille;
    }

    /// <summary>
    /// La liste des chapitres : leur ordre (celui de la liste) et ce qu'il faut pour les débloquer.
    /// Les tableaux du hub y renvoient par l'identifiant du chapitre.
    /// </summary>
    [CreateAssetMenu(fileName = "Chapitres", menuName = "INYS/Liste des chapitres")]
    public class ListeChapitres : ScriptableObject
    {
        public List<Chapitre> chapitres = new List<Chapitre>();

        public Chapitre Trouver(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Chapitre c in chapitres)
                if (c != null && c.id == id) return c;
            return null;
        }

        public bool EstDebloque(Chapitre c) => c != null && RaisonDuVerrou(c) == null;

        /// <summary>Ce qui manque pour débloquer le chapitre (null s'il est débloqué).</summary>
        public string RaisonDuVerrou(Chapitre c)
        {
            if (c == null) return "Chapitre introuvable";
            int i = chapitres.IndexOf(c);
            if (c.apresLePrecedent && i > 0 && chapitres[i - 1] != null && !Progression.EstTermine(chapitres[i - 1].id))
                return $"Termine « {chapitres[i - 1].titre} »";
            foreach (string id in c.chapitresRequis)
            {
                if (string.IsNullOrEmpty(id) || Progression.EstTermine(id)) continue;
                Chapitre r = Trouver(id);
                return $"Termine « {(r != null ? r.titre : id)} »";
            }
            int manque = c.etincellesRequises - Progression.Etincelles;
            if (manque > 0) return manque == 1 ? "Encore 1 étincelle" : $"Encore {manque} étincelles";
            return null;
        }
    }

    /// <summary>Affiche un champ texte de chemin de scène comme un sélecteur de scène.</summary>
    public class ChampSceneAttribute : PropertyAttribute { }

    /// <summary>Affiche un champ texte d'identifiant comme une liste des chapitres.</summary>
    public class ChoixChapitreAttribute : PropertyAttribute { }
}
