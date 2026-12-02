using System.Collections.Generic;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Pont traversable par le bas : tout corps dont le bas passe sous le dessus de la planche
    /// traverse la planche ; dès qu'il est au-dessus, elle redevient solide (on peut s'y poser).
    /// La zone (trigger) couvre la case et la case du dessous pour prévenir le corps à temps.
    /// Les messages de trigger demandent un Rigidbody ou un CharacterController sur le corps.
    /// </summary>
    public class PontSensUnique : MonoBehaviour
    {
        [Tooltip("Collider solide de la planche")]
        public BoxCollider planche;

        [Tooltip("Tolérance (en unités) sous le dessus de la planche avant de la laisser traverser")]
        public float marge = 0.05f;

        readonly HashSet<Collider> traversants = new HashSet<Collider>();

        void OnTriggerEnter(Collider autre) => Verifier(autre);

        void OnTriggerStay(Collider autre) => Verifier(autre);

        void OnTriggerExit(Collider autre)
        {
            if (traversants.Remove(autre) && planche != null && autre != null)
                Physics.IgnoreCollision(planche, autre, false);
        }

        void OnDisable()
        {
            foreach (var autre in traversants)
                if (autre != null && planche != null)
                    Physics.IgnoreCollision(planche, autre, false);
            traversants.Clear();
        }

        void Verifier(Collider autre)
        {
            if (planche == null || autre == planche || autre.isTrigger)
                return;
            bool dessous = autre.bounds.min.y < planche.bounds.max.y - marge;
            if (dessous)
            {
                if (traversants.Add(autre))
                    Physics.IgnoreCollision(planche, autre, true);
            }
            else if (traversants.Remove(autre))
            {
                Physics.IgnoreCollision(planche, autre, false);
            }
        }
    }
}
