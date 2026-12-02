using UnityEngine;

namespace INYS.Elements
{
    /// <summary>
    /// Bloc rythmé, sur le métronome commun à tout le niveau (un cycle de 2,4 s, que la musique
    /// suit) : solide pendant la première moitié du cycle, ou pendant la seconde. Il clignote
    /// juste avant de disparaître.
    /// </summary>
    public class BlocRythme : BlocBascule
    {
        public enum Temps { PremierTemps, SecondTemps }

        /// <summary>Un cycle complet, en secondes (même valeur que Godot).</summary>
        public const float Periode = 2.4f;
        /// <summary>Durée du clignotement avant disparition, en secondes.</summary>
        public const float Alerte = 0.4f;

        [Tooltip("Premier temps : solide pendant la première moitié du cycle. Second temps : pendant la seconde.")]
        public Temps temps = Temps.PremierTemps;

        /// <summary>Temps du métronome du niveau.</summary>
        public static float T => Time.timeSinceLevelLoad;

        protected override bool Variante => temps == Temps.SecondTemps;

        protected override bool SolideVoulu()
        {
            if (!Application.isPlaying) return true;
            int phase = (int)(Mathf.Repeat(T, Periode) / (Periode * 0.5f));
            return phase == (int)temps;
        }

        protected override void Jouer(float dt)
        {
            base.Jouer(dt);
            if (Rendu == null) return;
            // Clignote pendant les dernières 0,4 s avant de disparaître
            float demi = Periode * 0.5f, u = Mathf.Repeat(T, demi);
            bool alerte = Solide && u > demi - Alerte && Mathf.Repeat(u * 10f, 1f) < 0.5f;
            Rendu.enabled = !alerte;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Pointilles(Zone(taille), Encre);
            Note(new Vector2(0.1f, taille.y + 0.3f), temps == Temps.PremierTemps ? "1er temps" : "2e temps");
        }
#endif
    }
}
