using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Bloc de lumière ou d'ombre. Lumière : solide seulement quand le fantôme brille (dash
    /// disponible). Ombre : solide seulement quand il est éteint (dash utilisé). Un bloc qui
    /// devrait réapparaître sur le fantôme attend qu'il en sorte.
    /// </summary>
    public class BlocLumiereOmbre : BlocBascule
    {
        public enum Mode { Lumiere, Ombre }

        [Tooltip("Lumière : solide quand le fantôme brille. Ombre : solide quand il est éteint.")]
        public Mode mode = Mode.Lumiere;

        protected override bool Variante => mode == Mode.Ombre;

        protected override bool SolideVoulu()
        {
            // Dans l'éditeur, chaque bloc est montré plein pour bien le voir
            if (!Application.isPlaying) return true;
            return (mode == Mode.Lumiere) == LienFantome.Brille;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Pointilles(Zone(taille), Encre);
            Note(new Vector2(0.1f, taille.y + 0.3f), mode == Mode.Lumiere ? "lumière" : "ombre");
        }
#endif
    }
}
