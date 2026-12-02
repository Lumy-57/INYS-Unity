using System.Collections.Generic;
using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Clé : le fantôme la ramasse en passant, elle le suit, et ouvre la première porte de même
    /// numéro qu'il touche. S'il meurt avant, elle retourne à sa place.
    /// Le prefab a un enfant « Visuel » et un BoxCollider en déclencheur.
    /// </summary>
    public class Cle : ElementNiveau
    {
        [Tooltip("Numéro de la clé : elle ouvre les portes qui portent le même numéro.")]
        [Range(1, 4)] public int numero = 1;

        /// <summary>Clés que le fantôme porte en ce moment.</summary>
        public static readonly List<Cle> Portees = new List<Cle>();

        public bool Ramassee { get; private set; }
        public bool Utilisee { get; private set; }

        Transform visuel;
        Vector3 placeVisuel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemiseAZero() => Portees.Clear();

        protected override void Appliquer()
        {
            visuel = Enfant("Visuel");
            if (visuel != null && !Application.isPlaying) placeVisuel = visuel.localPosition;
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, new Rect(0.15f, 0.15f, 0.7f, 0.7f)); }
        }

        void Start()
        {
            if (visuel != null) placeVisuel = visuel.localPosition;
        }

        void OnDisable() => Portees.Remove(this);

        protected override void Jouer(float dt)
        {
            if (Utilisee || visuel == null) return;
            if (!Ramassee)
            {
                visuel.localPosition = placeVisuel + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.08f;
                if (!LienFantome.Mort && FantomeDans(new Rect(0.15f, 0.15f, 0.7f, 0.7f)))
                {
                    Ramassee = true;
                    Portees.Add(this);
                }
                return;
            }
            // Elle suit le fantôme, un peu en retard, au-dessus de lui
            Vector3 cible = LienFantome.Boite.center + new Vector2(0f, LienFantome.Boite.height * 0.5f + 0.6f + Portees.IndexOf(this) * 0.5f);
            cible.z = visuel.position.z;
            visuel.position = Vector3.Lerp(visuel.position, cible, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        /// <summary>Appelé par la porte qu'elle ouvre.</summary>
        public void Utiliser()
        {
            Utilisee = true;
            Portees.Remove(this);
            if (visuel != null) visuel.gameObject.SetActive(false);
        }

        /// <summary>À la mort du fantôme, une clé ramassée mais pas utilisée retourne à sa place.</summary>
        public override void Reinitialiser()
        {
            if (Utilisee || !Ramassee) return;
            Ramassee = false;
            Portees.Remove(this);
            if (visuel != null) visuel.localPosition = placeVisuel;
        }

#if UNITY_EDITOR
        void OnDrawGizmos() => Note(new Vector2(0.1f, 1.3f), $"clé {numero}");
#endif
    }
}
