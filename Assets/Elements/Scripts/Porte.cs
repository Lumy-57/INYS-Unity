using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Porte : un bloc plein que seule une clé de même numéro ouvre. Une fois ouverte, elle le
    /// reste jusqu'à la fin du niveau, même si le fantôme meurt ensuite.
    /// Le prefab a un enfant « Visuel » (un cube) et un BoxCollider.
    /// </summary>
    public class Porte : ElementNiveau
    {
        [Tooltip("Taille de la porte, en cases.")]
        public Vector2Int taille = new Vector2Int(1, 3);
        [Tooltip("Numéro de la porte : la clé du même numéro l'ouvre.")]
        [Range(1, 4)] public int numero = 1;

        public bool Ouverte { get; private set; }

        protected override void Appliquer()
        {
            Remplir(Enfant("Visuel"), Zone(taille));
            Collision(GetComponent<BoxCollider>(), Zone(taille));
        }

        protected override void Jouer(float dt)
        {
            if (Ouverte || LienFantome.Mort || !FantomeDans(Zone(taille), 1f / PxParCase)) return;
            // La première clé portée qui a le même numéro
            foreach (Cle cle in Cle.Portees)
                if (cle.numero == numero)
                {
                    cle.Utiliser();
                    Ouvrir();
                    return;
                }
        }

        [ContextMenu("Tester : ouvrir la porte")]
        public void Ouvrir()
        {
            if (!Application.isPlaying) return; // seulement en jeu
            Ouverte = true;
            var corps = GetComponent<BoxCollider>();
            if (corps != null) corps.enabled = false;
            var visuel = Enfant("Visuel");
            if (visuel != null) visuel.gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        void OnDrawGizmos() => Note(new Vector2(0.1f, taille.y + 0.3f), $"porte {numero}");
#endif
    }
}
