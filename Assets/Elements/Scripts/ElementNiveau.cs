using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace INYS.Elements
{
    /// <summary>
    /// Base des éléments réglables d'un niveau (vent, plateforme mobile, marée…), sur le modèle
    /// de LevelElement dans Godot. Une case = 1 unité Unity, le niveau est dans le plan X/Y.
    /// Le point de l'élément est le coin en bas à gauche de sa case (la même case que dans le
    /// Tilemap) ; sa taille s'étend vers la droite et vers le haut. Dans l'éditeur, il se cale
    /// tout seul sur la grille quand on le déplace.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public abstract class ElementNiveau : MonoBehaviour
    {
        /// <summary>Pixels Godot par case, pour retrouver les anciennes valeurs.</summary>
        public const float PxParCase = 16f;

        // Couleurs de l'aperçu dans la vue Scène (mêmes que dans Godot)
        protected static readonly Color Encre = new Color(1f, 1f, 1f, 0.9f);
        protected static readonly Color Doux = new Color(1f, 1f, 1f, 0.35f);
        protected static readonly Color CouleurNote = new Color(1f, 1f, 0.8f);

        /// <summary>Profondeur des blocs, en unités (axe Z).</summary>
        protected const float Profondeur = 1f;

        protected virtual void OnEnable() => Appliquer();

        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            // Unity n'aime pas qu'on touche aux autres composants pendant OnValidate
            EditorApplication.delayCall += () => { if (this != null) Appliquer(); };
#endif
        }

        protected virtual void Update()
        {
            if (!Application.isPlaying)
            {
                CalerSurLaGrille();
                return;
            }
            Jouer(Time.deltaTime);
        }

        /// <summary>Remet le visuel et les collisions d'accord avec les réglages.</summary>
        public void Rafraichir() => Appliquer();

        /// <summary>Met le visuel et les collisions à jour d'après les réglages.</summary>
        protected abstract void Appliquer();

        /// <summary>Comportement en jeu, à chaque image.</summary>
        protected virtual void Jouer(float dt) { }

        /// <summary>Remet l'élément comme au lancement du niveau (appelé à la mort du fantôme).</summary>
        public virtual void Reinitialiser() { }

        void CalerSurLaGrille()
        {
            if (!transform.hasChanged) return;
            transform.hasChanged = false;
            Vector3 p = transform.localPosition;
            var cale = new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), p.z);
            if (cale != p) transform.localPosition = cale;
        }

        // ------------------------------------------------------------ outils

        /// <summary>Une zone de cases, relative au point de l'élément.</summary>
        protected static Rect Zone(Vector2Int cases) =>
            new Rect(Vector2.zero, new Vector2(Mathf.Max(1, cases.x), Mathf.Max(1, cases.y)));

        protected Transform Enfant(string nom) => transform.Find(nom);

        /// <summary>Place un cube (enfant) pour qu'il remplisse la zone, centré en Z.</summary>
        protected static void Remplir(Transform cube, Rect r, float profondeur = Profondeur)
        {
            if (cube == null) return;
            cube.localPosition = new Vector3(r.center.x, r.center.y, 0f);
            cube.localRotation = Quaternion.identity;
            cube.localScale = new Vector3(r.width, r.height, profondeur);
        }

        /// <summary>Règle une collision 3D sur la zone, sur toute la profondeur du bloc.</summary>
        protected static void Collision(BoxCollider c, Rect r, float profondeur = Profondeur)
        {
            if (c == null) return;
            c.center = new Vector3(r.center.x, r.center.y, 0f);
            c.size = new Vector3(r.width, r.height, profondeur);
        }

        /// <summary>Vrai si le fantôme (branché via LienFantome) touche cette zone du monde.</summary>
        protected bool FantomeDans(Rect zoneLocale, float marge = 0f)
        {
            if (!LienFantome.Present) return false;
            Vector2 o = transform.position;
            var r = new Rect(zoneLocale.position + o - Vector2.one * marge, zoneLocale.size + Vector2.one * marge * 2f);
            return r.Overlaps(LienFantome.Boite);
        }

        // ------------------------------------------------------------ aperçu

#if UNITY_EDITOR
        protected void Note(Vector2 local, string texte)
        {
            var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = CouleurNote } };
            Handles.Label(transform.TransformPoint(local), texte, style);
        }

        protected void Pointilles(Rect r, Color c)
        {
            Handles.color = c;
            Vector3 a = transform.TransformPoint(new Vector3(r.xMin, r.yMin)), b = transform.TransformPoint(new Vector3(r.xMax, r.yMin));
            Vector3 d = transform.TransformPoint(new Vector3(r.xMin, r.yMax)), e = transform.TransformPoint(new Vector3(r.xMax, r.yMax));
            Handles.DrawDottedLines(new[] { a, b, b, e, e, d, d, a }, 4f);
        }

        protected void Fleche(Vector2 de, Vector2 vers, Color c)
        {
            Gizmos.color = c;
            Vector3 a = transform.TransformPoint(de), b = transform.TransformPoint(vers);
            Gizmos.DrawLine(a, b);
            Vector3 dir = (b - a).normalized;
            if (dir == Vector3.zero) return;
            float l = Mathf.Min(0.25f, (b - a).magnitude * 0.4f);
            Gizmos.DrawLine(b, b - Quaternion.Euler(0, 0, 30) * dir * l);
            Gizmos.DrawLine(b, b - Quaternion.Euler(0, 0, -30) * dir * l);
        }
#endif
    }
}
