using System.Collections.Generic;
using INYS.Elements;
using UnityEngine;

namespace INYS.Tuiles
{
    /// <summary>
    /// Fausse paroi (et sortie secrète, cachée dedans) : dessinée comme un mur, mais on passe au
    /// travers. Quand le fantôme entre dans un pan (cases qui se touchent par un côté), le pan
    /// entier s'efface doucement jusqu'à rester à demi transparent, comme dans Godot.
    /// </summary>
    public class FausseParoi : MonoBehaviour
    {
        const float Decouvert = 0.3f;   // opacité d'un pan découvert
        const float VitesseFondu = 2.5f;

        static Material transparentAuto;

        /// <summary>Sans matériau découvert réglé : une copie transparente du matériau du mur (URP Lit).</summary>
        static Material Transparent(Material source)
        {
            if (transparentAuto != null || source == null) return transparentAuto;
            var m = new Material(source) { name = source.name + " (découvert)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            transparentAuto = m;
            return m;
        }

        static readonly Dictionary<Vector2Int, FausseParoi> ParCase = new Dictionary<Vector2Int, FausseParoi>();

        [Tooltip("Matériau transparent du pan découvert (même couleur que le mur).")]
        public Material materiauDecouvert;
        [Tooltip("Rendu du bloc (enfant « Visuel » par défaut).")]
        public Renderer rendu;

        public bool Trouvee { get; private set; }

        Vector2Int caseGrille;
        float opacite = 1f;
        MaterialPropertyBlock bloc;
        Color couleur = Color.white;

        Vector2Int CaseDe(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        void Awake()
        {
            if (rendu == null)
            {
                Transform v = transform.Find("Visuel");
                if (v != null) rendu = v.GetComponent<Renderer>();
            }
        }

        void OnEnable()
        {
            caseGrille = CaseDe(transform.position);
            ParCase[caseGrille] = this;
        }

        void OnDisable()
        {
            if (ParCase.TryGetValue(caseGrille, out var f) && f == this) ParCase.Remove(caseGrille);
        }

        void Update()
        {
            if (!Trouvee)
            {
                var r = new Rect(transform.position.x - 0.5f, transform.position.y - 0.5f, 1f, 1f);
                if (LienFantome.Present && !LienFantome.Mort && r.Overlaps(LienFantome.Boite)) DecouvrirLePan();
                return;
            }
            if (opacite <= Decouvert || rendu == null || bloc == null) return;
            opacite = Mathf.MoveTowards(opacite, Decouvert, Time.deltaTime * VitesseFondu);
            couleur.a = opacite;
            rendu.GetPropertyBlock(bloc);
            bloc.SetColor("_BaseColor", couleur);
            bloc.SetColor("_Color", couleur);
            rendu.SetPropertyBlock(bloc);
        }

        // Toutes les cases du pan d'un seul tenant sont découvertes ensemble
        void DecouvrirLePan()
        {
            var aFaire = new Stack<FausseParoi>();
            aFaire.Push(this);
            while (aFaire.Count > 0)
            {
                FausseParoi f = aFaire.Pop();
                if (f.Trouvee) continue;
                f.Decouvrir();
                foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                    if (ParCase.TryGetValue(f.caseGrille + d, out var voisine) && !voisine.Trouvee)
                        aFaire.Push(voisine);
            }
        }

        void Decouvrir()
        {
            Trouvee = true;
            if (rendu == null) return;
            Material m = materiauDecouvert != null ? materiauDecouvert : Transparent(rendu.sharedMaterial);
            if (m == null) return;
            bloc = new MaterialPropertyBlock();
            couleur = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            rendu.sharedMaterial = m;
            // L'ombre portée disparaît avec le pan
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
