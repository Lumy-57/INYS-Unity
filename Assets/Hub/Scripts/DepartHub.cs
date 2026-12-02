using INYS.Joueur;
using UnityEngine;

namespace INYS.Hub
{
    /// <summary>
    /// Point d'arrivée du fantôme dans le hub (centre de sa boîte). En revenant d'un chapitre, le
    /// fantôme ressort plutôt du tableau de ce chapitre.
    /// </summary>
    public class DepartHub : MonoBehaviour
    {
        public Fantome fantome;

        void Start()
        {
            if (fantome == null) fantome = Fantome.Courant;
            if (fantome == null) return;

            string id = Transition.TableauRetour;
            Transition.TableauRetour = null;
            Tableau t = string.IsNullOrEmpty(id) ? null : Tableau.Tous.Find(x => x.chapitre == id);
            if (t != null) t.Sortir(fantome);
            else fantome.Placer(transform.position);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.85f, 1f, 0.8f);
            Gizmos.DrawWireCube(transform.position, new Vector3(10f / 16f, 14f / 16f, 0.5f));
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.8f);
        }
#endif
    }
}
