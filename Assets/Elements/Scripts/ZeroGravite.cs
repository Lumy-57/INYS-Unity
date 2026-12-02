using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Zéro gravité : dedans, le fantôme ne tombe plus et flotte sur son élan, qui s'éteint
    /// doucement. Son dash peut s'y recharger dès qu'il est fini, même en l'air. C'est le
    /// fantôme qui lit ces valeurs en entrant dans la zone (BoxCollider en déclencheur).
    /// </summary>
    public class ZeroGravite : ElementNiveau
    {
        [Tooltip("Taille de la zone, en cases.")]
        public Vector2Int taille = new Vector2Int(4, 4);
        [Tooltip("Freinage de l'élan vertical, en cases/s² (12,5 = normal, soit 200 px/s² ; 0 = il ne s'éteint jamais).")]
        [Range(0f, 1000f / PxParCase)] public float freinage = 200f / PxParCase;
        [Tooltip("Le dash se recharge dès qu'il est fini, même en l'air.")]
        public bool rechargeDash = true;

        protected override void Appliquer()
        {
            Remplir(Enfant("Visuel"), Zone(taille), 0.05f);
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, Zone(taille)); }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Pointilles(Zone(taille), Encre);
            Note(new Vector2(0.1f, taille.y + 0.3f), "zéro gravité" + (rechargeDash ? " · dash" : ""));
        }
#endif
    }
}
