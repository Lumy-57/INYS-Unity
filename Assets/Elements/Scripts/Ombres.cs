using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Ombres poursuivantes : elles refont exactement le chemin du fantôme, chacune avec son
    /// retard. Elles partent du point d'apparition du fantôme (l'endroit où l'élément est posé ne
    /// compte pas). Les toucher, c'est mourir ; s'arrêter trop longtemps, c'est les laisser vous
    /// rattraper. Les ombres elles-mêmes seront créées avec le fantôme : l'élément ne porte que
    /// les réglages, et n'est visible que dans l'éditeur.
    /// </summary>
    public class Ombres : ElementNiveau
    {
        [Tooltip("Nombre d'ombres.")]
        [Range(1, 8)] public int nombre = 1;
        [Tooltip("Retard de la première ombre sur le fantôme, en secondes (1,1 = normal).")]
        [Range(0.2f, 6f)] public float retard = 1.1f;
        [Tooltip("Retard en plus de chaque ombre sur la précédente, en secondes.")]
        [Range(0.1f, 6f)] public float ecart = 0.6f;
        [Tooltip("Vitesse : 1 = au même pas que le fantôme. Plus vite, elles le rattrapent peu à peu ; moins vite, elles se laissent distancer.")]
        [Range(0.25f, 2f)] public float vitesse = 1f;
        [Tooltip("Compagne (épilogue) : elle marche avec le fantôme sans le toucher, et n'est plus toute noire.")]
        public bool compagne = false;

        protected override void Appliquer() { }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Color teinte = compagne ? new Color(0.22f, 0.17f, 0.3f) : new Color(0.03f, 0.03f, 0.03f);
            for (int i = 0; i < nombre; i++)
            {
                Vector3 c = transform.TransformPoint(new Vector3(0.5f - i * 0.625f, 0.5f));
                Gizmos.color = new Color(0.85f, 0.85f, 0.85f, 0.8f);
                Gizmos.DrawSphere(c, 0.4f);
                Gizmos.color = teinte;
                Gizmos.DrawSphere(c + Vector3.back * 0.05f, 0.35f);
            }
            string quoi = compagne ? "compagne" : $"{nombre} ombre{(nombre > 1 ? "s" : "")}";
            Note(new Vector2(1.1f, 0.6f), $"{quoi} · {retard:0.##} s · ×{vitesse:0.##}");
        }
#endif
    }
}
