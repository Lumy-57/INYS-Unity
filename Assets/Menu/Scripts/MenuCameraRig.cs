using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace INYS.Menu
{
    /// <summary>
    /// Déplace la caméra du menu d'un MenuPoint à l'autre.
    /// À mettre sur la caméra du menu. Les boutons appellent GoTo("options"), Retour()...
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)] // place la caméra avant que les couches de parallaxe ne la mémorisent
    public class MenuCameraRig : MonoBehaviour
    {
        [Tooltip("Caméra déplacée. Vide = la caméra de cet objet, sinon Camera.main.")]
        public Camera cam;

        [Tooltip("Points de vue du menu. Vide = tous les MenuPoint de la scène.")]
        public List<MenuPoint> points = new List<MenuPoint>();

        [Tooltip("Point affiché au lancement.")]
        public string pointDeDepart = "titre";

        [Header("Transition")]
        [Min(0.01f)] public float duree = 1.4f;
        public AnimationCurve courbe = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("La caméra recule un peu au milieu du trajet (en unités, le long de son axe arrière).")]
        public float recul = 2.5f;
        [Tooltip("La caméra monte un peu au milieu du trajet.")]
        public float arc = 0.8f;
        [Tooltip("Ignore Time.timeScale (menu pause).")]
        public bool tempsReel = true;

        [Header("Vie au repos")]
        [Tooltip("Flottement lent de la caméra, en unités.")]
        public Vector2 respiration = new Vector2(0.12f, 0.08f);
        public float periodeRespiration = 7f;
        [Tooltip("La caméra suit légèrement la souris / le stick droit (en unités).")]
        public Vector2 suiviPointeur = new Vector2(0.35f, 0.2f);
        [Tooltip("Rotation ajoutée par le suivi du pointeur (en degrés).")]
        public float inclinaisonPointeur = 1.2f;
        public float douceurPointeur = 4f;

#if ENABLE_INPUT_SYSTEM
        [Header("Entrées")]
        [Tooltip("Action « retour » (ex. UI/Cancel). Optionnel.")]
        public InputActionReference actionRetour;
#endif

        [Header("Événements")]
        public UnityEvent<string> onDepart;
        public UnityEvent<string> onArrivee;

        public MenuPoint Actuel { get; private set; }
        public bool EnMouvement { get; private set; }

        readonly Stack<MenuPoint> historique = new Stack<MenuPoint>();
        Vector3 basePos;
        Quaternion baseRot;
        float baseFov, baseOrtho;
        Vector2 pointeur;
        bool pret;

        // Transition en cours
        MenuPoint cible;
        Vector3 dPos; Quaternion dRot; float dFov, dOrtho;
        float t;

        void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (points.Count == 0)
                points.AddRange(FindObjectsByType<MenuPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (actionRetour != null && actionRetour.action != null)
            {
                actionRetour.action.performed += SurRetour;
                actionRetour.action.Enable();
            }
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (actionRetour != null && actionRetour.action != null)
                actionRetour.action.performed -= SurRetour;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void SurRetour(InputAction.CallbackContext _) => Retour();
#endif

        void Start()
        {
            MenuPoint depart = Trouver(pointDeDepart);
            if (depart == null && points.Count > 0) depart = points[0];
            if (depart != null) Placer(depart);
        }

        /// <summary>Va au point portant cet id (appelable depuis un bouton).</summary>
        public void GoTo(string id)
        {
            MenuPoint p = Trouver(id);
            if (p == null)
            {
                Debug.LogWarning($"[Menu] Aucun MenuPoint avec l'id « {id} ».", this);
                return;
            }
            GoTo(p, true);
        }

        public void GoTo(MenuPoint p) => GoTo(p, true);

        /// <summary>Revient au point précédent.</summary>
        public void Retour()
        {
            if (historique.Count == 0) return;
            GoTo(historique.Pop(), false);
        }

        /// <summary>Place la caméra sur un point sans transition.</summary>
        public void Placer(MenuPoint p)
        {
            if (p == null) return;
            if (Actuel != null && Actuel != p) Actuel.AfficherPanneau(false, this);
            Actuel = p;
            cible = null;
            EnMouvement = false;
            pret = true;
            basePos = p.transform.position;
            baseRot = p.transform.rotation;
            baseFov = p.fieldOfView;
            baseOrtho = p.orthographicSize;
            Appliquer();
            p.AfficherPanneau(true, this);
            p.onArrivee?.Invoke();
            onArrivee?.Invoke(p.id);
        }

        void GoTo(MenuPoint p, bool memoriser)
        {
            if (p == null || p == (cible != null ? cible : Actuel)) return;
            if (memoriser && Actuel != null) historique.Push(Actuel);

            if (Actuel != null) Actuel.AfficherPanneau(false, this);
            if (cible != null) cible.AfficherPanneau(false, this);

            dPos = basePos; dRot = baseRot; dFov = baseFov; dOrtho = baseOrtho;
            cible = p;
            t = 0f;
            EnMouvement = true;
            p.onDepart?.Invoke();
            onDepart?.Invoke(p.id);
        }

        MenuPoint Trouver(string id)
        {
            foreach (MenuPoint p in points)
                if (p != null && p.id == id) return p;
            return null;
        }

        void LateUpdate()
        {
            float dt = tempsReel ? Time.unscaledDeltaTime : Time.deltaTime;

            if (cible != null)
            {
                t += dt / duree;
                float k = courbe.Evaluate(Mathf.Clamp01(t));
                float bosse = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                Quaternion rot = Quaternion.Slerp(dRot, cible.transform.rotation, k);
                basePos = Vector3.LerpUnclamped(dPos, cible.transform.position, k)
                          + Vector3.up * (arc * bosse)
                          - (rot * Vector3.forward) * (recul * bosse);
                baseRot = rot;
                baseFov = Mathf.LerpUnclamped(dFov, cible.fieldOfView, k);
                baseOrtho = Mathf.LerpUnclamped(dOrtho, cible.orthographicSize, k);

                if (t >= 1f)
                {
                    MenuPoint arrive = cible;
                    cible = null;
                    Actuel = arrive;
                    EnMouvement = false;
                    basePos = arrive.transform.position;
                    baseRot = arrive.transform.rotation;
                    arrive.AfficherPanneau(true, this);
                    arrive.onArrivee?.Invoke();
                    onArrivee?.Invoke(arrive.id);
                }
            }

            if (!pret) return;
            LirePointeur(dt);
            Appliquer();
        }

        void LirePointeur(float dt)
        {
            Vector2 voulu = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Application.isFocused)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                voulu = new Vector2(m.x / Mathf.Max(1, Screen.width), m.y / Mathf.Max(1, Screen.height)) * 2f - Vector2.one;
            }
            if (Gamepad.current != null)
            {
                Vector2 s = Gamepad.current.rightStick.ReadValue();
                if (s.sqrMagnitude > 0.04f) voulu = s;
            }
#endif
            voulu = Vector2.ClampMagnitude(voulu, 1f);
            pointeur = Vector2.Lerp(pointeur, voulu, 1f - Mathf.Exp(-douceurPointeur * dt));
        }

        void Appliquer()
        {
            float temps = tempsReel ? Time.unscaledTime : Time.time;
            float w = Mathf.PI * 2f / Mathf.Max(0.1f, periodeRespiration);
            Vector3 flotte = new Vector3(Mathf.Sin(temps * w) * respiration.x,
                                         Mathf.Sin(temps * w * 0.7f + 1.3f) * respiration.y, 0f);
            Vector3 suivi = new Vector3(pointeur.x * suiviPointeur.x, pointeur.y * suiviPointeur.y, 0f);

            transformCamera.SetPositionAndRotation(
                basePos + baseRot * (flotte + suivi),
                baseRot * Quaternion.Euler(-pointeur.y * inclinaisonPointeur, pointeur.x * inclinaisonPointeur, 0f));

            if (cam != null)
            {
                if (cam.orthographic) cam.orthographicSize = baseOrtho;
                else cam.fieldOfView = baseFov;
            }
        }

        Transform transformCamera => cam != null ? cam.transform : transform;
    }
}
