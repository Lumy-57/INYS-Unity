using System;
using System.Collections;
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
    /// avec gel. Interactions de Godot : mort (pics, marée, regard des yeux, ombres, écrasement
    /// par une plateforme, chute hors du niveau) puis réapparition à la dernière bougie ; vent,
    /// zéro gravité, ressorts, cristaux, plateformes mobiles (on est porté, on garde leur élan,
    /// elles peuvent lancer), ponts traversables par le bas, blocs d'ombre qui ne rendent pas le
    /// dash. Pas encore porté : mode Ascension, pentes, givre.
    /// Le fantôme n'a pas de collider : il balaie sa boîte (Physics.BoxCast) contre les collisions
    /// 3D de la scène, dans le plan X/Y (les déclencheurs sont ignorés). Les éléments et les
    /// tuiles le voient à travers LienFantome.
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

        [Header("Vent et zéro gravité (cases/s²)")]
        [Tooltip("Accélération vers la vitesse d'un vent vers le haut ou vers le bas.")]
        public float accelVent = 1500f * Px;
        [Tooltip("Accélération d'un vent de côté quand on ne pousse pas.")]
        public float accelVentCote = 900f * Px;

        [Header("Plateformes mobiles")]
        [Tooltip("Lancé par une plateforme qui s'arrête net : petit bond minimum vers le haut (cases/s).")]
        public float bondPropulsion = 120f * Px;
        [Tooltip("Enfoncé de plus que ça dans un solide par une plateforme, le fantôme est écrasé.")]
        public float profondeurEcrasement = 2f * Px;

        [Header("Mort")]
        [Tooltip("Arrêt sur image à la mort (temps réel, en secondes).")]
        public float arretSurImage = 0.12f;
        [Tooltip("Attente avant de réapparaître, après l'arrêt sur image.")]
        public float attenteReapparition = 0.45f;
        [Tooltip("Son centre plus bas que le bas des limites de la caméra, moins ça (en cases), le fantôme meurt.")]
        public float margeChute = 24f * Px;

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
        /// <summary>Glisse le long d'un mur (en l'air, poussé contre lui, en descente).</summary>
        public bool Glisse { get; private set; }
        /// <summary>Vrai pendant un dash, gel du début compris.</summary>
        public bool EnDash => gel > 0f || dashRestant > 0f;

        public event Action Saute, Atterrit, Dashe, Meurt, Reapparait;

        /// <summary>Mort, en attendant de réapparaître.</summary>
        public bool Mort { get; private set; }
        /// <summary>Morts dans cette scène.</summary>
        public int Morts { get; private set; }
        /// <summary>Centre de la boîte du fantôme quand il réapparaît (départ, puis dernière bougie).</summary>
        public Vector2 PointDeReapparition { get; set; }
        /// <summary>Regard des yeux subi, de 0 à 1 : plein, il tue.</summary>
        public float Exposition { get; private set; }
        /// <summary>Plateforme mobile sous le fantôme (null sinon).</summary>
        public Plateforme PlateformeSous { get; private set; }

        /// <summary>Boîte du fantôme dans le monde (X/Y).</summary>
        public Rect Boite => new Rect((Vector2)transform.position - taille * 0.5f, taille);

        float coyoteRestant, tampon, verrou, dashRestant, gel;
        bool dashEnAttente, sauteEnCours;
        Vector2 dirDash;
        Vector3 echelle = Vector3.one;
        Vector3 echelleVisuel = Vector3.one;

        // Zones traversées à cette image
        Vector2 vent;
        ZeroGravite zeroG;
        // Élan gardé d'une plateforme quittée, jusqu'à toucher le sol ou un mur
        Vector2 elan;
        Vector3 dernierePosPlateforme;
        bool solPlein = true, contreMur, departFixe;
        Vector2 ancre;
        Coroutine reapparition;

        Vent[] vents = Array.Empty<Vent>();
        ZeroGravite[] zonesZeroG = Array.Empty<ZeroGravite>();
        Ressort[] ressorts = Array.Empty<Ressort>();
        Maree[] marees = Array.Empty<Maree>();
        Oeil[] yeux = Array.Empty<Oeil>();
        CameraFantome cameraNiveau;
        readonly RaycastHit[] touches = new RaycastHit[16];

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
            LienFantome.ABouge = false;
            LienFantome.Visuel = visuel;
            LienFantome.Boite = Boite;
            LienFantome.Tuer = Mourir;
            LienFantome.RechargerDash = RechargerDash;
            LienFantome.Propulser = Projeter;
            LienFantome.AllumerBougie = p => PointDeReapparition = p;
        }

        void Start()
        {
            // Les éléments d'un niveau ne bougent pas : on les cherche une fois
            vents = FindObjectsByType<Vent>(FindObjectsSortMode.None);
            zonesZeroG = FindObjectsByType<ZeroGravite>(FindObjectsSortMode.None);
            ressorts = FindObjectsByType<Ressort>(FindObjectsSortMode.None);
            marees = FindObjectsByType<Maree>(FindObjectsSortMode.None);
            yeux = FindObjectsByType<Oeil>(FindObjectsSortMode.None);
            cameraNiveau = FindFirstObjectByType<CameraFantome>();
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
                LienFantome.Tuer = null;
                LienFantome.RechargerDash = null;
                LienFantome.Propulser = null;
                LienFantome.AllumerBougie = null;
            }
            if (reapparition != null)
            {
                reapparition = null;
                Time.timeScale = 1f;
            }
            QuitterPlateforme();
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
            Glisse = false;
            Dashes = dashes;
            elan = Vector2.zero;
            QuitterPlateforme();
            LienFantome.Boite = Boite;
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
            if (!departFixe)
            {
                // Le point de départ, une fois le fantôme posé par la scène
                departFixe = true;
                PointDeReapparition = transform.position;
                ancre = transform.position;
                LienFantome.Bougie = PointDeReapparition;
            }
            bool actif = Controle && !Transition.EnCours && !Mort;
            if (actif)
            {
                SuivrePlateforme();
                if (!Mort) Physique(dt);
                if (!Mort) Dangers(dt);
            }
            Visuel(dt);
            LienFantome.Boite = Boite;
            LienFantome.AuSol = AuSol;
            LienFantome.Regard = Regard;
            // Comme dans Godot : le fantôme brille tant que son dash est disponible (ou mort)
            LienFantome.Brille = Mort || Dashes > 0;
            if (!Mort && Vector2.Distance(transform.position, ancre) > 2f * Px) LienFantome.ABouge = true;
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
            Zones();
            bool sol = AuSol;

            if (sol)
            {
                coyoteRestant = coyote;
                // Un bloc d'ombre porte le fantôme mais ne lui rend pas son dash
                if (dashRestant <= 0f && solPlein) Dashes = dashes;
            }
            else coyoteRestant -= dt;
            // Zéro gravité : le dash revient dès qu'il est fini, même en l'air
            if (zeroG != null && zeroG.rechargeDash && dashRestant <= 0f) Dashes = dashes;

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
                // Vent de côté : la vitesse visée glisse dans son sens (on avance à peine contre lui)
                float cible = ix * vitesseCourse + vent.x * Vent.CoteNormal;
                // En l'air, l'élan d'une plateforme quittée s'ajoute : on file avec elle sans pousser
                if (!sol) cible += elan.x;
                if (vent.x != 0f && ix == 0f) accel = accelVentCote;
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
            Glisse = mur != 0 && ix != 0f && (ix > 0f ? 1 : -1) == mur && v.y < 0f;
            if (Glisse) chute = glissadeMur;
            if (vent.y > 0f)
            {
                // Courant d'air : on monte, sans couper le saut
                v.y = Mathf.MoveTowards(v.y, Vent.MonteeNormale * vent.y, accelVent * dt);
                sauteEnCours = false;
            }
            else if (vent.y < 0f)
            {
                // Vent vers le bas : il plaque le fantôme, plus vite qu'une chute
                v.y = Mathf.MoveTowards(v.y, Vent.DescenteNormale * vent.y, accelVent * dt);
                sauteEnCours = false;
            }
            else if (zeroG != null)
                // Zéro gravité : on flotte sur son élan, qui s'éteint doucement
                v.y = Mathf.MoveTowards(v.y, 0f, zeroG.freinage * dt);
            else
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
            elan = Vector2.zero;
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
            elan = Vector2.zero;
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
            contreMur = false;

            if (d.x != 0f)
            {
                float s = Mathf.Sign(d.x);
                if (Balayer(new Vector3(s, 0f, 0f), Mathf.Abs(d.x), out float fait, out _))
                {
                    Vitesse.x = 0f;
                    contreMur = true;
                }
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
            LireSol();

            if (AuSol || contreMur) elan = Vector2.zero;
            if (AuSol && !etaitAuSol)
            {
                Etirer(new Vector2(1.35f, 0.7f));
                Atterrit?.Invoke();
            }
        }

        /// <summary>
        /// Ce qu'il y a sous le fantôme : du sol « plein » (pas seulement des blocs d'ombre) et une
        /// plateforme mobile. En quittant une plateforme sans être posé ailleurs, il garde son élan
        /// (vers le haut, elle s'ajoute aussi au saut).
        /// </summary>
        void LireSol()
        {
            Plateforme sous = null;
            solPlein = false;
            if (AuSol)
            {
                int n = Touches(Vector3.down, Peau);
                for (int i = 0; i < n; i++)
                {
                    RaycastHit h = touches[i];
                    if (h.normal.y <= 0.7f) continue;
                    var bloc = h.collider.GetComponentInParent<BlocLumiereOmbre>();
                    if (bloc == null || bloc.mode != BlocLumiereOmbre.Mode.Ombre) solPlein = true;
                    if (sous == null) sous = h.collider.GetComponentInParent<Plateforme>();
                }
            }
            if (PlateformeSous != null && sous == null && !AuSol)
            {
                Vector2 m = PlateformeSous.Mouvement;
                elan = new Vector2(m.x, 0f);
                Vitesse.x += m.x;
                if (m.y > 0f) Vitesse.y += m.y;
            }
            if (sous != PlateformeSous)
            {
                QuitterPlateforme();
                PlateformeSous = sous;
                if (sous != null)
                {
                    sous.FantomeDessus = true;
                    dernierePosPlateforme = sous.PositionCorps;
                }
            }
        }

        void QuitterPlateforme()
        {
            if (PlateformeSous != null) PlateformeSous.FantomeDessus = false;
            PlateformeSous = null;
        }

        /// <summary>
        /// Porté par la plateforme sous lui : le fantôme la suit (sans traverser les murs). Puis les
        /// plateformes qui le poussent l'écartent ; coincé contre un solide, il est écrasé.
        /// </summary>
        void SuivrePlateforme()
        {
            if (PlateformeSous != null)
            {
                // La position physique (pas celle du Transform interpolé, en retard d'une image)
                Vector3 p = PlateformeSous.PositionCorps;
                Vector3 d = p - dernierePosPlateforme;
                dernierePosPlateforme = p;
                if (d.x != 0f)
                {
                    float s = Mathf.Sign(d.x);
                    Balayer(new Vector3(s, 0f, 0f), Mathf.Abs(d.x), out float fait, out _);
                    transform.position += new Vector3(s * fait, 0f, 0f);
                }
                if (d.y != 0f)
                {
                    float s = Mathf.Sign(d.y);
                    Balayer(new Vector3(0f, s, 0f), Mathf.Abs(d.y), out float fait, out _);
                    transform.position += new Vector3(0f, s * fait, 0f);
                }
            }
            Ecarter();
        }

        void Ecarter()
        {
            bool touchePlateforme = false;
            var demi = new Vector3(taille.x * 0.5f, taille.y * 0.5f, 0.25f);
            foreach (Collider c in Physics.OverlapBox(transform.position, demi - new Vector3(Peau, Peau, 0f) * 0.5f,
                                                      Quaternion.identity, solides, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<Plateforme>() == null) continue;
                touchePlateforme = true;
                // On sort de la plateforme par le côté le moins enfoncé
                Bounds b = c.bounds;
                Rect r = Boite;
                float gauche = r.xMax - b.min.x, droite = b.max.x - r.xMin;
                float bas = r.yMax - b.min.y, haut = b.max.y - r.yMin;
                float m = Mathf.Min(Mathf.Min(gauche, droite), Mathf.Min(bas, haut));
                // Posé dessus (centre au-dessus de son dessus) : toujours par le haut, pour ne pas
                // glisser de côté quand elle monte vite
                bool dessus = r.center.y > b.max.y - 0.25f * r.height;
                Vector3 sortie = dessus || m == haut ? Vector3.up * (haut + Peau)
                    : m == gauche ? Vector3.left * (gauche + Peau)
                    : m == droite ? Vector3.right * (droite + Peau)
                    : Vector3.down * (bas + Peau);
                transform.position += sortie;
            }
            if (!touchePlateforme) return;
            // Enfoncé dans un solide au-delà du jeu laissé aux coins : écrasé
            var serre = demi - new Vector3(profondeurEcrasement, profondeurEcrasement, 0f);
            foreach (Collider c in Physics.OverlapBox(transform.position, serre, Quaternion.identity, solides, QueryTriggerInteraction.Ignore))
                if (!EstPontTraversable(c, Vector3.zero))
                {
                    Mourir();
                    return;
                }
        }

        /// <summary>Avance la boîte dans une direction ; vrai si un solide l'arrête.</summary>
        bool Balayer(Vector3 dir, float distance, out float fait, out RaycastHit hit)
        {
            int n = Touches(dir, distance);
            hit = default;
            bool touche = false;
            for (int i = 0; i < n; i++)
                if (!touche || touches[i].distance < hit.distance)
                {
                    hit = touches[i];
                    touche = true;
                }
            fait = touche ? Mathf.Max(0f, hit.distance - Peau) : distance;
            return touche;
        }

        /// <summary>
        /// Les solides rencontrés en balayant la boîte, rangés au début de « touches ». Comme avec
        /// un seul BoxCast, ce que la boîte recoupe déjà au départ ne compte pas, ni un pont qu'on
        /// traverse par le bas.
        /// </summary>
        int Touches(Vector3 dir, float distance)
        {
            var demi = new Vector3(taille.x * 0.5f - Peau, taille.y * 0.5f - Peau, 0.25f);
            int n = Physics.BoxCastNonAlloc(transform.position, demi, dir, touches, Quaternion.identity, distance + Peau,
                                            solides, QueryTriggerInteraction.Ignore);
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = touches[i];
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                if (EstPontTraversable(h.collider, dir)) continue;
                touches[k++] = h;
            }
            return k;
        }

        /// <summary>Un pont (PontSensUnique) ne porte que ce qui tombe dessus par le haut.</summary>
        bool EstPontTraversable(Collider c, Vector3 dir)
        {
            var pont = c.GetComponent<INYS.Tuiles.PontSensUnique>();
            if (pont == null || pont.planche != c) return false;
            if (dir != Vector3.down) return true;
            return transform.position.y - taille.y * 0.5f < c.bounds.max.y - pont.marge;
        }

        /// <summary>Seule une paroi verticale compte comme mur.</summary>
        int DirectionMur()
        {
            if (Balayer(Vector3.right, detectionMur, out _, out RaycastHit d) && Mathf.Abs(d.normal.x) > 0.9f) return 1;
            if (Balayer(Vector3.left, detectionMur, out _, out RaycastHit g) && Mathf.Abs(g.normal.x) > 0.9f) return -1;
            return 0;
        }

        // ------------------------------------------------------------ éléments

        /// <summary>Vents et zéro gravité où se trouve le fantôme ; ressorts qu'il touche.</summary>
        void Zones()
        {
            Rect r = Boite;
            // Somme des vents selon leur force (haut et bas s'annulent, comme gauche et droite) ;
            // deux vents du même sens ne s'additionnent pas
            float haut = 0f, bas = 0f, gauche = 0f, droite = 0f;
            foreach (Vent v in vents)
            {
                if (v == null || !v.isActiveAndEnabled || !Dans(v, v.taille, r)) continue;
                switch (v.direction)
                {
                    case Vent.Sens.Haut: haut = Mathf.Max(haut, v.force); break;
                    case Vent.Sens.Bas: bas = Mathf.Max(bas, v.force); break;
                    case Vent.Sens.Gauche: gauche = Mathf.Max(gauche, v.force); break;
                    default: droite = Mathf.Max(droite, v.force); break;
                }
            }
            vent = new Vector2(droite - gauche, haut - bas);

            zeroG = null;
            foreach (ZeroGravite z in zonesZeroG)
                if (z != null && z.isActiveAndEnabled && Dans(z, z.taille, r)) zeroG = z;

            foreach (Ressort res in ressorts)
            {
                if (res == null || !res.isActiveAndEnabled) continue;
                Rect zone = Ressort.Detection;
                zone.position += (Vector2)res.transform.position;
                // Pas quand on monte déjà vite (comme dans Godot)
                if (!zone.Overlaps(r) || Vitesse.y > 50f * Px) continue;
                Lancer(new Vector2(Vitesse.x, res.force));
                res.Detendre();
            }
        }

        static bool Dans(Component e, Vector2Int cases, Rect boite)
        {
            var zone = new Rect((Vector2)e.transform.position, new Vector2(Mathf.Max(1, cases.x), Mathf.Max(1, cases.y)));
            return zone.Overlaps(boite);
        }

        /// <summary>Marée, regard des yeux, chute hors du niveau.</summary>
        void Dangers(float dt)
        {
            Rect r = Boite;
            foreach (Maree m in marees)
                if (m != null && m.isActiveAndEnabled && r.yMin < m.Niveau - 3f * Px)
                {
                    Mourir();
                    return;
                }

            bool vu = false;
            foreach (Oeil o in yeux)
                if (o != null && o.isActiveAndEnabled && o.Voit(r.center))
                {
                    vu = true;
                    break;
                }
            if (vu)
            {
                Exposition += dt / Oeil.TempsExposition;
                if (Exposition >= 1f)
                {
                    Exposition = 0f;
                    Mourir();
                    return;
                }
            }
            else Exposition = Mathf.Max(Exposition - dt * Oeil.Recuperation / Oeil.TempsExposition, 0f);

            // Comme dans Godot : le centre du fantôme passe sous le bas de la salle, plus la marge
            if (cameraNiveau != null && cameraNiveau.limiter && r.center.y < cameraNiveau.limites.yMin - margeChute)
                Mourir();
        }

        /// <summary>Rend le dash (cristaux) ; vrai s'il manquait.</summary>
        public bool RechargerDash()
        {
            if (Mort || Dashes >= dashes) return false;
            Dashes = dashes;
            return true;
        }

        /// <summary>Propulsion par un ressort : rend le dash et annule le dash en cours.</summary>
        public void Lancer(Vector2 v)
        {
            elan = Vector2.zero;
            QuitterPlateforme();
            Vitesse = v;
            Dashes = dashes;
            dashRestant = 0f;
            dashEnAttente = false;
            gel = 0f;
            coyoteRestant = 0f;
            tampon = 0f;
            sauteEnCours = false;
            AuSol = false;
            Etirer(new Vector2(0.65f, 1.4f));
        }

        /// <summary>
        /// Lancé par une plateforme mobile rapide qui s'arrête net : le fantôme garde sa vitesse et
        /// file avec, comme s'il l'avait quittée en pleine course. Le dash n'est pas rendu.
        /// </summary>
        public void Projeter(Vector2 v)
        {
            if (Mort || dashRestant > 0f) return;
            v.y = Mathf.Max(v.y, bondPropulsion);
            Vitesse = v;
            elan = new Vector2(v.x, 0f);
            QuitterPlateforme();
            sauteEnCours = false;
            AuSol = false;
            Etirer(new Vector2(0.75f, 1.3f));
        }

        // ------------------------------------------------------------ mort

        /// <summary>Le fantôme meurt, puis réapparaît à la dernière bougie.</summary>
        public void Mourir()
        {
            if (Mort || !isActiveAndEnabled) return;
            Mort = true;
            Morts++;
            LienFantome.Mort = true;
            Vitesse = Vector2.zero;
            elan = Vector2.zero;
            Exposition = 0f;
            QuitterPlateforme();
            Meurt?.Invoke();
            reapparition = StartCoroutine(Reapparaitre());
        }

        IEnumerator Reapparaitre()
        {
            // Arrêt sur image : le fantôme reste visible un instant, un peu gonflé, puis disparaît
            if (visuel != null) Etirer(new Vector2(1.25f, 1.25f));
            float echelle = Time.timeScale;
            Time.timeScale = 0.02f;
            yield return new WaitForSecondsRealtime(arretSurImage);
            Time.timeScale = echelle;
            Cacher(true);
            yield return new WaitForSeconds(attenteReapparition);

            // Tout revient comme à la dernière bougie
            LienFantome.Bougie = PointDeReapparition;
            LienFantome.ABouge = false;
            LienFantome.SignalerMort();
            Placer(new Vector3(PointDeReapparition.x, PointDeReapparition.y, transform.position.z));
            ancre = PointDeReapparition;
            gel = 0f;
            Cacher(false);
            Etirer(new Vector2(0.6f, 1.4f));
            Mort = false;
            LienFantome.Mort = false;
            reapparition = null;
            Reapparait?.Invoke();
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
