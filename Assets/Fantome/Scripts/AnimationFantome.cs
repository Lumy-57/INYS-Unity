using UnityEngine;

namespace INYS.Joueur
{
    /// <summary>
    /// Donne à l'Animator du fantôme l'état à jouer (paramètre entier « Etat ») et la vitesse de
    /// course (« VitesseCourse », 1 = course normale). Les clips et les transitions se retouchent
    /// dans les fenêtres Animator et Animation ; ce script ne fait que choisir l'état.
    /// Ordre de priorité : mort, réapparition, dash, mur, saut / chute, atterrissage, course, repos.
    /// Donne aussi « DashDispo » (booléen) à la couche « Lueur » : le fantôme est éclairé tant que
    /// son dash est disponible, sombre une fois utilisé jusqu'à la recharge.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Fantome))]
    [DefaultExecutionOrder(100)] // après Fantome, pour lire l'état de cette image
    public class AnimationFantome : MonoBehaviour
    {
        /// <summary>Les valeurs du paramètre « Etat » de l'Animator.</summary>
        public enum Etat { Repos, Course, Saut, Chute, Mur, Dash, Atterrissage, Mort, Reapparition }

        public static readonly int ParamEtat = Animator.StringToHash("Etat");
        public static readonly int ParamVitesse = Animator.StringToHash("VitesseCourse");
        public static readonly int ParamDashDispo = Animator.StringToHash("DashDispo");

        public Animator animator;

        [Tooltip("Vitesse horizontale (cases/s) à partir de laquelle le fantôme court.")]
        public float seuilCourse = 0.4f;
        [Tooltip("Vitesse verticale (cases/s) sous laquelle on passe du saut à la chute.")]
        public float seuilChute = 0.5f;
        [Tooltip("Durée de l'animation d'atterrissage (si on ne repart pas aussitôt).")]
        public float dureeAtterrissage = 0.15f;
        [Tooltip("Durée de l'animation de réapparition.")]
        public float dureeReapparition = 0.35f;

        /// <summary>L'état donné à l'Animator à cette image.</summary>
        public Etat Courant { get; private set; }

        /// <summary>Vrai tant que le dash est disponible (ou en cours) : le fantôme est éclairé.</summary>
        public bool DashDispo => fantome.Dashes > 0 || fantome.EnDash;

        Fantome fantome;
        float atterrissage, reapparition;
        RuntimeAnimatorController controleurVu;
        bool aDashDispo; // les anciens contrôleurs n'ont pas encore la couche « Lueur »

        void Awake()
        {
            fantome = GetComponent<Fantome>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void OnEnable()
        {
            fantome.Atterrit += QuandAtterrit;
            fantome.Reapparait += QuandReapparait;
        }

        void OnDisable()
        {
            fantome.Atterrit -= QuandAtterrit;
            fantome.Reapparait -= QuandReapparait;
        }

        void QuandAtterrit() => atterrissage = dureeAtterrissage;
        void QuandReapparait() => reapparition = dureeReapparition;

        void Update()
        {
            atterrissage -= Time.deltaTime;
            reapparition -= Time.deltaTime;
            Courant = Choisir();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetInteger(ParamEtat, (int)Courant);
            float course = fantome.vitesseCourse > 0f ? Mathf.Abs(fantome.Vitesse.x) / fantome.vitesseCourse : 1f;
            animator.SetFloat(ParamVitesse, Mathf.Clamp(course, 0.5f, 2f));
            if (controleurVu != animator.runtimeAnimatorController)
            {
                controleurVu = animator.runtimeAnimatorController;
                aDashDispo = false;
                foreach (AnimatorControllerParameter p in animator.parameters)
                    if (p.nameHash == ParamDashDispo && p.type == AnimatorControllerParameterType.Bool) aDashDispo = true;
            }
            if (aDashDispo) animator.SetBool(ParamDashDispo, DashDispo);
        }

        Etat Choisir()
        {
            if (fantome.Mort) return Etat.Mort;
            if (reapparition > 0f) return Etat.Reapparition;
            if (fantome.EnDash) return Etat.Dash;
            bool court = Mathf.Abs(fantome.Vitesse.x) > seuilCourse;
            if (!fantome.AuSol)
            {
                atterrissage = 0f;
                if (fantome.Glisse) return Etat.Mur;
                return fantome.Vitesse.y > seuilChute ? Etat.Saut : Etat.Chute;
            }
            if (atterrissage > 0f && !court) return Etat.Atterrissage;
            return court ? Etat.Course : Etat.Repos;
        }
    }
}
