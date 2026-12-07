using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace INYS.Elements
{
    /// <summary>
    /// Plateforme mobile : elle fait l'aller-retour entre deux bouts, A (là où l'élément est posé)
    /// et B (A + « Course »), en ligne droite : à l'horizontale, à la verticale ou en diagonale.
    /// L'aller (A → B) et le retour (B → A) ont chacun leur vitesse et leur accélération, et elle
    /// peut attendre que le fantôme monte dessus pour partir. « Sans retour » en fait un aller
    /// simple. Le fantôme qui la quitte garde son élan (Mouvement) ; si elle arrive assez vite au
    /// bout de sa course, elle le lance en s'arrêtant (« Propulsion »).
    /// Le prefab : la racine reste en A ; l'enfant « Corps » (Rigidbody cinématique +
    /// BoxCollider + « Visuel ») se déplace ; l'enfant « Trace » montre le chemin.
    /// </summary>
    public class Plateforme : ElementNiveau
    {
        public enum Declenchement { Toujours, FantomeDessus, FantomeDessusAuxDeuxBouts }
        public enum Acceleration { Constante, DouceAuDepartEtALArrivee, DouceAuDepart, DouceALArrivee }

        [Tooltip("Taille de la plateforme, en cases.")]
        public Vector2Int taille = new Vector2Int(3, 1);
        [Tooltip("Le bout B, en cases depuis le bout A : (6, 0) = 6 cases à droite, (0, 4) = 4 cases plus haut.")]
        public Vector2Int course = new Vector2Int(6, 0);
        [Tooltip("Secondes d'arrêt à chaque bout (0,4 = normal).")]
        [Range(0f, 5f)] public float pause = 0.4f;
        [Tooltip("Où elle se trouve au lancement : 0 = au bout A, 1 = au bout B. Elle part vers B (vers A si elle commence en B).")]
        [Range(0f, 1f)] public float depart = 0f;
        [Tooltip("Toujours : aller-retour sans s'arrêter. Fantôme dessus : attend en A que le fantôme monte, va en B, puis revient seule. Aux deux bouts : attend le fantôme à chaque bout.")]
        public Declenchement declenchement = Declenchement.Toujours;
        [Tooltip("Vitesse d'arrivée à un bout (cases/s) à partir de laquelle elle lance le fantôme posé dessus en s'arrêtant. 0 = jamais. (9,375 = normal, soit 150 px/s)")]
        [Range(0f, 50f)] public float propulsion = 150f / PxParCase;
        [Tooltip("Montre en jeu la ligne de points du chemin. Décoché, le joueur ne voit pas d'avance où elle va.")]
        public bool montrerTrace = true;
        [Tooltip("Quand le fantôme meurt, elle revient à son point de départ et repart de zéro.")]
        public bool resetMort = false;
        [Tooltip("Aller simple : elle fait le trajet une seule fois puis reste au bout.")]
        public bool sansRetour = false;

        [Header("Aller (A → B)")]
        [Tooltip("Vitesse moyenne de l'aller, en cases/s (3,75 = normal, soit 60 px/s).")]
        [Range(0.3f, 25f)] public float vitesse = 60f / PxParCase;
        [Tooltip("Comment elle prend de la vitesse à l'aller.")]
        public Acceleration acceleration = Acceleration.Constante;

        [Header("Retour (B → A)")]
        [Tooltip("Le retour reprend la vitesse et l'accélération de l'aller.")]
        public bool memeRetour = true;
        [Tooltip("Vitesse moyenne du retour, en cases/s (si « Même retour » est décoché).")]
        [Range(0.3f, 25f)] public float vitesseRetour = 60f / PxParCase;
        [Tooltip("Accélération du retour (si « Même retour » est décoché).")]
        public Acceleration accelerationRetour = Acceleration.Constante;

        /// <summary>À mettre à vrai par le fantôme quand il est posé sur cette plateforme.</summary>
        [System.NonSerialized] public bool FantomeDessus;
        /// <summary>Vitesse de la dernière image, en cases/s : le fantôme la garde en la quittant.</summary>
        public Vector2 Mouvement { get; private set; }
        /// <summary>La partie qui bouge (enfant « Corps ») : le fantôme posé dessus la suit.</summary>
        public Transform Corps => corps;
        /// <summary>
        /// Position physique de la partie qui bouge. Le Rigidbody est interpolé : son Transform
        /// suit avec une image de retard, alors que sa collision est déjà ici.
        /// </summary>
        public Vector3 PositionCorps => rb != null ? rb.position : corps != null ? corps.position : transform.position;

        Transform corps;
        Rigidbody rb;
        int sens = 1;       // 1 = aller, -1 = retour
        float t, attente;
        bool retenue, fini;
        Vector2 posLocale;

        float VitesseAller => vitesse;
        float VitesseRetourReelle => memeRetour ? vitesse : vitesseRetour;
        Acceleration AccelRetour => memeRetour ? acceleration : accelerationRetour;
        Vector2 Course => course;

        protected override void Appliquer()
        {
            corps = Enfant("Corps");
            if (corps == null) return;
            rb = corps.GetComponent<Rigidbody>();
            var r = Zone(taille);
            Remplir(corps.Find("Visuel"), r);
            Collision(corps.GetComponent<BoxCollider>(), r);
            corps.localPosition = Application.isPlaying ? corps.localPosition : (Vector3)(Course * Mathf.Clamp01(depart));

            var trace = Enfant("Trace");
            if (trace != null)
            {
                var ligne = trace.GetComponent<LineRenderer>();
                if (ligne != null)
                {
                    ligne.useWorldSpace = false;
                    ligne.positionCount = 2;
                    ligne.SetPosition(0, new Vector3(r.center.x, r.center.y, 0f));
                    ligne.SetPosition(1, new Vector3(r.center.x + course.x, r.center.y + course.y, 0f));
                    ligne.enabled = montrerTrace;
                }
            }
        }

        void Start()
        {
            if (Application.isPlaying) Remettre();
        }

        /// <summary>À la mort du fantôme, elle ne revient au départ que si « Reset mort » est coché.</summary>
        public override void Reinitialiser()
        {
            if (resetMort) Remettre();
        }

        /// <summary>Remet la plateforme à son départ, comme au lancement du niveau.</summary>
        void Remettre()
        {
            if (corps == null) return;
            t = 0f; attente = 0f; fini = false;
            Mouvement = Vector2.zero;
            if (depart >= 1f)
            {
                sens = -1;
                PlacerCorps(Course);
            }
            else
            {
                sens = 1;
                float duree = Duree();
                t = Mathf.Clamp01(depart) * duree;
                PlacerCorps(duree > 0f ? Course * Lisser(t / duree, acceleration) : Vector2.zero);
            }
            retenue = Retient();
        }

        void PlacerCorps(Vector2 local)
        {
            posLocale = local;
            corps.localPosition = local;
            if (rb != null) rb.position = corps.position;
        }

        float Duree() => Course.magnitude / Mathf.Max(sens > 0 ? VitesseAller : VitesseRetourReelle, 0.05f);

        /// <summary>Part parcourue (0 → 1) après une part p (0 → 1) du temps du trajet.</summary>
        static float Lisser(float p, Acceleration a) => a switch
        {
            Acceleration.DouceAuDepartEtALArrivee => 0.5f - 0.5f * Mathf.Cos(Mathf.PI * p),
            Acceleration.DouceAuDepart => 1f - Mathf.Cos(Mathf.PI * 0.5f * p),
            Acceleration.DouceALArrivee => Mathf.Sin(Mathf.PI * 0.5f * p),
            _ => p,
        };

        /// <summary>Vitesse en fin de trajet, en part de la vitesse moyenne.</summary>
        static float VitesseFinale(Acceleration a) => a switch
        {
            Acceleration.DouceAuDepartEtALArrivee => 0f,
            Acceleration.DouceAuDepart => Mathf.PI * 0.5f,
            Acceleration.DouceALArrivee => 0f,
            _ => 1f,
        };

        bool Retient() => sansRetour
            ? declenchement != Declenchement.Toujours
            : declenchement == Declenchement.FantomeDessusAuxDeuxBouts || (declenchement == Declenchement.FantomeDessus && sens > 0);

        void FixedUpdate()
        {
            if (!Application.isPlaying || corps == null) return;
            float dt = Time.fixedDeltaTime;
            Vector2 avant = posLocale;
            Avancer(dt);
            Mouvement = (posLocale - avant) / dt;
        }

        void Avancer(float dt)
        {
            float duree = Duree();
            if (duree <= 0f || fini) return;
            if (attente > 0f) { attente -= dt; return; }
            if (retenue)
            {
                if (!FantomeDessus) return;
                retenue = false;
            }
            t += dt;
            float p = Mathf.Min(t / duree, 1f);
            float f = Lisser(p, sens > 0 ? acceleration : AccelRetour);
            posLocale = Course * (sens > 0 ? f : 1f - f);
            if (rb != null) rb.MovePosition(transform.TransformPoint(posLocale));
            else corps.localPosition = posLocale;
            if (p < 1f) return;

            // Arrêt net au bout : le fantôme posé dessus continue sur sa lancée
            if (propulsion > 0f && FantomeDessus)
            {
                var a = sens > 0 ? acceleration : AccelRetour;
                Vector2 arrivee = Course.normalized * (sens > 0 ? VitesseAller : VitesseRetourReelle) * VitesseFinale(a) * sens;
                if (arrivee.magnitude >= propulsion) LienFantome.Propulser?.Invoke(arrivee);
            }
            if (sansRetour) { fini = true; return; }
            sens = -sens;
            t = 0f;
            attente = pause;
            retenue = Retient();
        }

        /// <summary>Vrai si elle lance le fantôme en arrivant en B (aller) ou en A (retour).</summary>
        bool Lance(bool aller)
        {
            if (propulsion <= 0f) return false;
            float v = aller || memeRetour ? vitesse : vitesseRetour;
            var a = aller || memeRetour ? acceleration : accelerationRetour;
            return v * VitesseFinale(a) >= propulsion;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            var r = Zone(taille);
            var b = new Rect(r.position + Course, r.size);
            Pointilles(b, Encre);
            Gizmos.color = Doux;
            Gizmos.DrawLine(transform.TransformPoint(r.center), transform.TransformPoint(b.center));
            string attend = declenchement == Declenchement.Toujours ? "" : " · attend";
            Note(new Vector2(0.1f, taille.y + 0.3f), "A" + attend + (montrerTrace ? "" : " · tracé caché")
                + (resetMort ? " · reset à la mort" : "") + (sansRetour ? " · sans retour" : "") + (Lance(false) && !sansRetour ? " · lance" : ""));
            string retour = memeRetour || sansRetour ? "" : $" / {vitesseRetour:0.##}";
            Note(b.position + new Vector2(0.1f, taille.y + 0.3f), $"B · {vitesse:0.##}{retour} cases/s"
                + (declenchement == Declenchement.FantomeDessusAuxDeuxBouts ? " · attend" : "") + (Lance(true) ? " · lance" : ""));
        }
#endif
    }
}
