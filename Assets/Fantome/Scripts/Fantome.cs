using System;
using INYS.Elements;
using INYS.Hub;
using UnityEngine;
using UnityEngine.InputSystem;

namespace INYS.Joueur
{
    /// <summary>
    /// Le fantôme jouable, porté depuis Player.cs (Godot) : mêmes réglages, convertis en cases
    /// (16 px Godot = 1 case = 1 unité Unity), avec Y vers le haut. Course, coyote time, tampon de
    /// saut, saut variable, apex adouci, chute rapide, glissade et saut mural, dash 8 directions
    /// avec gel. Pas encore porté : mode Ascension, pentes, vent, zéro gravité, givre, ressorts,
    /// plateformes mobiles et mort.
    /// Le fantôme n'a pas de collider : il balaie sa boîte (Physics.BoxCast) contre les collisions
    /// 3D de la scène, dans le plan X/Y (les déclencheurs sont ignorés).
    /// </summary>
    [DisallowMultipleComponent]
    public class Fantome : MonoBehaviour
    {
        const float Px = 1f / 16f;   // un pixel Godot, en cases
        const float Peau = 0.01f;    // jeu laissé entre la boîte et les murs

        /// <summary>Le fantôme actif de la scène (null s'il n'y en a pas).</summary>
        public static Fantome Courant { get; private set; }

        [Header("Course (cases/s)")]
        public float vitesseCourse = 130f * Px;
        public float accelSol = 1100f * Px;
        public float freinSol = 1400f * Px;
        public float accelAir = 800f * Px;
        public float freinAir = 600f * Px;
        [Tooltip("Freinage quand on va plus vite que la course dans le sens poussé : on garde l'élan d'un dash.")]
        public float freinSurvitesse = 300f * Px;

        [Header("Saut")]
        public float gravite = 950f * Px;
        [Tooltip("Gravité réduite au sommet du saut tant que saut est tenu.")]
        public float multApex = 0.5f;
        public float seuilApex = 40f * Px;
        public float chuteMax = 260f * Px;
        [Tooltip("Chute max en tenant bas.")]
        public float chuteRapide = 360f * Px;
        public float vitesseSaut = 330f * Px;
        [Tooltip("Relâcher saut pendant la montée multiplie la vitesse par ce facteur.")]
        public float coupeSaut = 0.45f;
        public float coyote = 0.1f;
        public float tamponSaut = 0.12f;

        [Header("Murs")]
        public float glissadeMur = 70f * Px;
        public float sautMuralX = 170f * Px;
        public float sautMuralY = 310f * Px;
        [Tooltip("Durée pendant laquelle la course ne compte plus après un saut mural.")]
        public float verrouMural = 0.13f;
        public float detectionMur = 3f * Px;

        [Header("Dash")]
        public float vitesseDash = 380f * Px;
        public float dureeDash = 0.15f;
        [Tooltip("Gel au début du dash : la direction est lue à la fin du gel.")]
        public float gelDash = 0.05f;
        [Tooltip("Vitesse gardée à la fin du dash.")]
        public float finDash = 0.55f;
        [Min(0)] public int dashes = 1;

        [Header("Collision")]
        [Tooltip("Boîte du fantôme, en cases (10 × 14 px dans Godot).")]
        public Vector2 taille = new Vector2(10f * Px, 14f * Px);
        public LayerMask solides = ~0;

        [Header("Visuel")]
        public Transform visuel;
        public Light lueur;
        public float lueurPleine = 1.6f;
        [Tooltip("Intensité de la lueur quand le dash est épuisé.")]
        public float lueurVide = 0.8f;

        [Header("Contrôles")]
        public InputAction deplacement = new InputAction("Déplacement", InputActionType.Value, expectedControlType: "Vector2");
        public InputAction saut = new InputAction("Saut", InputActionType.Button);
        public InputAction dash = new InputAction("Dash", InputActionType.Button);
        public InputAction interagir = new InputAction("Interagir", InputActionType.Button);

        /// <summary>Faux pendant une animation (entrée dans un tableau…) : plus de physique ni de contrôle.</summary>
        [NonSerialized] public bool Controle = true;
        [NonSerialized] public Vector2 Vitesse;
        /// <summary>Taille du visuel pour les animations (1 = normal).</summary>
        [NonSerialized] public float echelleAnim = 1f;

        public int Regard { get; set; } = 1;
        public int Dashes { get; private set; }
        public bool AuSol { get; private set; }

        public event Action Saute, Atterrit, Dashe;

        /// <summary>Boîte du fantôme dans le monde (X/Y).</summary>
        public Rect Boite => new Rect((Vector2)transform.position - taille * 0.5f, taille);

        float coyoteRestant, tampon, verrou, dashRestant, gel;
        bool dashEnAttente, sauteEnCours;
        Vector2 dirDash;
        Vector3 echelle = Vector3.one;
        Vector3 echelleVisuel = Vector3.one;

        void Awake()
        {
            Dashes = dashes;
            if (visuel != null)
            {
                Vector3 s = visuel.localScale;
                echelleVisuel = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
        }

        void OnEnable()
        {
            Courant = this;
            if (deplacement.bindings.Count == 0) ControlesParDefaut();
            deplacement.Enable();
            saut.Enable();
            dash.Enable();
            interagir.Enable();
            LienFantome.Present = true;
            LienFantome.Mort = false;
        }

        void OnDisable()
        {
            deplacement.Disable();
            saut.Disable();
            dash.Disable();
            interagir.Disable();
            if (Courant == this)
            {
                Courant = null;
                LienFantome.Present = false;
            }
        }

        /// <summary>Touches de Godot (controls.gd). Les lettres sont des touches physiques :
        /// W A S D en QWERTY sont Z Q S D en AZERTY.</summary>
        public void ControlesParDefaut()
        {
            deplacement = new InputAction("Déplacement", InputActionType.Value, expectedControlType: "Vector2");
            deplacement.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            deplacement.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            deplacement.AddBinding("<Gamepad>/leftStick");
            deplacement.AddBinding("<Gamepad>/dpad");

            saut = new InputAction("Saut", InputActionType.Button);
            saut.AddBinding("<Keyboard>/c");
            saut.AddBinding("<Keyboard>/space");
            saut.AddBinding("<Keyboard>/k");
            saut.AddBinding("<Gamepad>/buttonSouth");

            dash = new InputAction("Dash", InputActionType.Button);
            dash.AddBinding("<Keyboard>/x");
            dash.AddBinding("<Keyboard>/leftShift");
            dash.AddBinding("<Keyboard>/j");
            dash.AddBinding("<Gamepad>/buttonWest");
            dash.AddBinding("<Gamepad>/buttonEast");

            interagir = new InputAction("Interagir", InputActionType.Button);
            interagir.AddBinding("<Keyboard>/e");
            interagir.AddBinding("<Gamepad>/buttonNorth");
        }

        /// <summary>Pose le fantôme (centre de sa boîte) et remet son élan à zéro.</summary>
        public void Placer(Vector3 position)
        {
            transform.position = position;
            Vitesse = Vector2.zero;
            dashRestant = 0f;
            gel = 0f;
            tampon = 0f;
            sauteEnCours = false;
            AuSol = false;
            Dashes = dashes;
        }

        /// <summary>Cache ou montre le visuel et la lueur.</summary>
        public void Cacher(bool cache)
        {
            if (visuel != null) visuel.gameObject.SetActive(!cache);
            if (lueur != null) lueur.enabled = !cache;
        }

        /// <summary>Écrase ou étire le visuel, qui revient tout seul à sa forme.</summary>
        public void Etirer(Vector2 s) => echelle = new Vector3(s.x, s.y, 1f);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (Controle && !Transition.EnCours) Physique(dt);
            Visuel(dt);
            LienFantome.Boite = Boite;
            LienFantome.Brille = Dashes > 0 || dashRestant > 0f;
            if (Vitesse.sqrMagnitude > 0.01f) LienFantome.ABouge = true;
        }

        void Physique(float dt)
        {
            if (interagir.WasPressedThisFrame())
            {
                Tableau t = Tableau.Devant(Boite);
                if (t != null)
                {
                    t.Interagir(this);
                    if (!Controle) return;
                }
            }

            if (gel > 0f)
            {
                gel -= dt;
                return;
            }

            LireAxes(out float ix, out float iy);
            bool sol = AuSol;

            if (sol)
            {
                coyoteRestant = coyote;
                if (dashRestant <= 0f) Dashes = dashes;
            }
            else coyoteRestant -= dt;

            if (saut.WasPressedThisFrame()) tampon = tamponSaut;
            else tampon -= dt;
            verrou -= dt;

            if (dash.WasPressedThisFrame() && Dashes > 0 && dashRestant <= 0f)
            {
                DebutDash(ix, iy);
                return;
            }
            if (dashRestant > 0f)
            {
                MajDash(dt, sol);
                return;
            }

            Vector2 v = Vitesse;
            // Course horizontale
            if (verrou <= 0f)
            {
                float accel = sol ? (ix != 0f ? accelSol : freinSol) : (ix != 0f ? accelAir : freinAir);
                float cible = ix * vitesseCourse;
                // On garde l'élan d'un dash si on pousse dans le même sens
                if (cible != 0f && Mathf.Abs(v.x) > Mathf.Abs(cible) && Mathf.Sign(v.x) == Mathf.Sign(cible))
                    accel = freinSurvitesse;
                v.x = Mathf.MoveTowards(v.x, cible, accel * dt);
            }
            if (ix != 0f) Regard = ix > 0f ? 1 : -1;

            int mur = sol ? 0 : DirectionMur();

            // Gravité, avec un apex plus doux quand on maintient saut
            float g = gravite;
            if (Mathf.Abs(v.y) < seuilApex && saut.IsPressed()) g *= multApex;
            float chute = iy < 0f ? chuteRapide : chuteMax;
            if (mur != 0 && ix != 0f && (ix > 0f ? 1 : -1) == mur && v.y < 0f) chute = glissadeMur;
            v.y = Mathf.MoveTowards(v.y, -chute, g * dt);

            // Saut variable : relâcher coupe la montée
            if (sauteEnCours && v.y > 0f && !saut.IsPressed())
            {
                v.y *= coupeSaut;
                sauteEnCours = false;
            }
            if (v.y <= 0f) sauteEnCours = false;
            Vitesse = v;

            if (tampon > 0f)
            {
                if (coyoteRestant > 0f) Sauter();
                else if (mur != 0) SautMural(mur);
            }

            Bouger(dt);
        }

        void LireAxes(out float ix, out float iy)
        {
            Vector2 e = deplacement.ReadValue<Vector2>();
            ix = Mathf.Abs(e.x) < 0.3f ? 0f : Mathf.Clamp(e.x, -1f, 1f);
            iy = Mathf.Abs(e.y) < 0.3f ? 0f : Mathf.Clamp(e.y, -1f, 1f);
        }

        void DebutDash(float ix, float iy)
        {
            var dir = new Vector2(ix, iy);
            if (dir == Vector2.zero) dir = new Vector2(Regard, 0f);
            dirDash = dir.normalized;
            dashEnAttente = true;
            Dashes -= 1;
            dashRestant = dureeDash;
            gel = gelDash;
            Vitesse = Vector2.zero;
            sauteEnCours = false;
            Etirer(Mathf.Abs(dirDash.x) > Mathf.Abs(dirDash.y) ? new Vector2(1.3f, 0.75f) : new Vector2(0.75f, 1.3f));
            Dashe?.Invoke();
        }

        void MajDash(float dt, bool sol)
        {
            // Comme dans Celeste, la direction est lue à la fin du gel : on peut la corriger au dernier moment
            if (dashEnAttente)
            {
                dashEnAttente = false;
                LireAxes(out float ix, out float iy);
                var dir = new Vector2(ix, iy);
                if (dir != Vector2.zero) dirDash = dir.normalized;
            }
            dashRestant -= dt;
            Vitesse = dirDash * vitesseDash;
            // Sauter pendant un dash au sol garde la vitesse (petit « hyper »)
            if (tampon > 0f && sol)
            {
                dashRestant = 0f;
                Sauter();
            }
            else if (dashRestant <= 0f)
                Vitesse *= finDash;
            Bouger(dt);
        }

        void Sauter()
        {
            Vitesse.y = vitesseSaut;
            tampon = 0f;
            coyoteRestant = 0f;
            sauteEnCours = true;
            Etirer(new Vector2(0.7f, 1.35f));
            Saute?.Invoke();
        }

        void SautMural(int mur)
        {
            Vitesse = new Vector2(-mur * sautMuralX, sautMuralY);
            verrou = verrouMural;
            Regard = -mur;
            tampon = 0f;
            sauteEnCours = true;
            Etirer(new Vector2(0.7f, 1.35f));
            Saute?.Invoke();
        }

        // ------------------------------------------------------------ collisions

        void Bouger(float dt)
        {
            Vector2 d = Vitesse * dt;
            bool etaitAuSol = AuSol;

            if (d.x != 0f)
            {
                float s = Mathf.Sign(d.x);
                if (Balayer(new Vector3(s, 0f, 0f), Mathf.Abs(d.x), out float fait, out _)) Vitesse.x = 0f;
                transform.position += new Vector3(s * fait, 0f, 0f);
            }
            if (d.y != 0f)
            {
                float s = Mathf.Sign(d.y);
                if (Balayer(new Vector3(0f, s, 0f), Mathf.Abs(d.y), out float fait, out _))
                {
                    Vitesse.y = 0f;
                    if (s > 0f) sauteEnCours = false;
                }
                transform.position += new Vector3(0f, s * fait, 0f);
            }

            AuSol = Vitesse.y <= 0f && Balayer(Vector3.down, Peau, out _, out RaycastHit sol) && sol.normal.y > 0.7f;
            if (AuSol && !etaitAuSol)
            {
                Etirer(new Vector2(1.35f, 0.7f));
                Atterrit?.Invoke();
            }
        }

        /// <summary>Avance la boîte dans une direction ; vrai si un solide l'arrête.</summary>
        bool Balayer(Vector3 dir, float distance, out float fait, out RaycastHit hit)
        {
            var demi = new Vector3(taille.x * 0.5f - Peau, taille.y * 0.5f - Peau, 0.25f);
            if (Physics.BoxCast(transform.position, demi, dir, out hit, Quaternion.identity, distance + Peau,
                                solides, QueryTriggerInteraction.Ignore))
            {
                fait = Mathf.Max(0f, hit.distance - Peau);
                return true;
            }
            fait = distance;
            return false;
        }

        /// <summary>Seule une paroi verticale compte comme mur.</summary>
        int DirectionMur()
        {
            if (Balayer(Vector3.right, detectionMur, out _, out RaycastHit d) && Mathf.Abs(d.normal.x) > 0.9f) return 1;
            if (Balayer(Vector3.left, detectionMur, out _, out RaycastHit g) && Mathf.Abs(g.normal.x) > 0.9f) return -1;
            return 0;
        }

        // ------------------------------------------------------------ visuel

        void Visuel(float dt)
        {
            echelle = Vector3.Lerp(echelle, Vector3.one, 1f - Mathf.Exp(-14f * dt));
            if (visuel != null)
                visuel.localScale = Vector3.Scale(echelleVisuel, new Vector3(echelle.x * Regard, echelle.y, 1f)) * echelleAnim;
            if (lueur != null)
            {
                // Le fantôme pâlit quand son dash est épuisé
                float cible = (Dashes > 0 || dashRestant > 0f ? lueurPleine : lueurVide) * echelleAnim;
                lueur.intensity = Mathf.Lerp(lueur.intensity, cible, 1f - Mathf.Exp(-10f * dt));
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
            Gizmos.DrawWireCube(transform.position, new Vector3(taille.x, taille.y, 0.5f));
        }
#endif
    }
}
