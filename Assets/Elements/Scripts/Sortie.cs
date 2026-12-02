using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Sortie : la faille de lumière qui finit le niveau. Debout, elle se pose sur le sol (dans la
    /// case juste au-dessus), monte sur « Largeur » cases et on y entre par le côté ; couchée,
    /// elle s'étend à l'horizontale sur « Largeur » cases vers la droite, par exemple dans un trou
    /// du plafond pour une sortie vers le haut (ou dans le sol, pour une sortie vers le bas).
    /// Le prefab a un enfant « Lueur » (cube lumineux), une lumière et un BoxCollider en
    /// déclencheur.
    /// </summary>
    public class Sortie : ElementNiveau
    {
        public enum Orientation { Debout, Couchee }

        [Tooltip("Debout (on y entre par le côté) ou couchée (on y entre par en haut ou par en bas).")]
        public Orientation orientation = Orientation.Couchee;
        [Tooltip("Taille de la faille, en cases : couchée, elle part de la case de l'élément vers la droite ; debout, elle monte depuis le sol de cette case.")]
        [Range(1, 8)] public int largeur = 2;

        /// <summary>La faille, en cases, relative au point de l'élément.</summary>
        public Rect Faille => orientation == Orientation.Couchee
            ? new Rect(1f / 16f, 4f / 16f, largeur - 2f / 16f, 8f / 16f)
            : new Rect(4f / 16f, 0f, 8f / 16f, largeur - 2f / 16f);

        protected override void Appliquer()
        {
            Rect f = Faille;
            Transform lueur = Enfant("Lueur");
            Remplir(lueur, orientation == Orientation.Couchee
                ? new Rect(f.x, f.center.y - 1f / 16f, f.width, 2f / 16f)
                : new Rect(f.center.x - 1f / 16f, f.y, 2f / 16f, f.height), 0.2f);
            Transform halo = Enfant("Halo");
            Remplir(halo, f, 0.1f);
            Transform lumiere = Enfant("Lumiere");
            if (lumiere != null) lumiere.localPosition = new Vector3(f.center.x, f.center.y, -0.6f);
            var zone = GetComponent<BoxCollider>();
            if (zone != null) { zone.isTrigger = true; Collision(zone, f); }
        }

#if UNITY_EDITOR
        void OnDrawGizmos() => Note(new Vector2(0.1f, Faille.yMax + 0.3f), "sortie");
#endif
    }
}
