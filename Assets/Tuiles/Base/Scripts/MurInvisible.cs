using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Mur invisible : solide mais jamais dessiné en jeu. Un voile bleu pâle le montre
    /// seulement dans la vue Scene de l'éditeur.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MurInvisible : MonoBehaviour
    {
        static readonly Color Voile = new Color(0.55f, 0.75f, 1f, 0.25f);
        static readonly Color Bord = new Color(0.55f, 0.75f, 1f, 0.9f);

        void OnDrawGizmos()
        {
            var boite = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Voile;
            Gizmos.DrawCube(boite.center, boite.size);
            Gizmos.color = Bord;
            Gizmos.DrawWireCube(boite.center, boite.size);
        }
    }
}
