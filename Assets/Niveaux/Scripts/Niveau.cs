using INYS.Elements;
using INYS.Hub;
using INYS.Joueur;
using UnityEngine;

namespace INYS.Niveaux
{
    /// <summary>
    /// Racine d'une scène de niveau. Quand le fantôme entre dans une sortie du niveau, on passe à
    /// la scène « Suivant » ; s'il n'y en a pas, le chapitre est terminé et on revient au hub.
    /// </summary>
    [DisallowMultipleComponent]
    public class Niveau : MonoBehaviour
    {
        [Tooltip("Nom affiché du niveau (repris de Godot).")]
        public string nom = "Niveau";
        [Tooltip("Scène du niveau suivant. Vide = dernier niveau du chapitre : sa sortie termine le chapitre."), ChampScene]
        public string suivant;

        Sortie[] sorties;
        bool fini;

        void Start() => sorties = FindObjectsByType<Sortie>(FindObjectsSortMode.None);

        void Update()
        {
            if (fini || Transition.EnCours) return;
            Fantome f = Fantome.Courant;
            if (f == null || !f.Controle) return;
            Rect boite = f.Boite;
            foreach (Sortie s in sorties)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                Rect faille = s.Faille;
                faille.position += (Vector2)s.transform.position;
                if (!faille.Overlaps(boite)) continue;
                Finir(f);
                return;
            }
        }

        void Finir(Fantome f)
        {
            fini = true;
            f.Controle = false;
            f.Vitesse = Vector2.zero;
            if (string.IsNullOrEmpty(suivant))
                Transition.TerminerChapitre();
            else
                Transition.Charger(suivant);
        }
    }
}
