using System.Collections.Generic;
using INYS.Menu;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace INYS.Joueur.Edition
{
    /// <summary>
    /// Crée l'Animator Controller du fantôme et un clip par état (repos, course, saut, chute, mur,
    /// dash, atterrissage, mort, réapparition), puis équipe le prefab : Animator + AnimationFantome.
    /// Les clips animent le nœud « Visuel/Pose » (position, rotation, échelle) et la position des
    /// yeux ; on les retouche ensuite dans la fenêtre Animation (sélectionner le Fantôme).
    /// Une seconde couche « Lueur » (clips Eclaire et Sombre) teinte le corps selon « DashDispo » :
    /// éclairé tant que le dash est disponible, sombre une fois utilisé jusqu'à la recharge.
    /// Hiérarchie du visuel : Visuel (retourné selon le regard, écrasé par les sauts) > Pose
    /// (animée) > Corps (maillage du fantôme et yeux).
    /// </summary>
    public static class GenerateurAnimationsFantome
    {
        public const string Dossier = GenerateurFantome.Dossier + "/Animations";
        public const string CheminControleur = Dossier + "/Fantome.controller";
        const string CheminPose = "Visuel/Pose";
        const string CoucheLueur = "Lueur";
        // Teinte du corps quand le dash est utilisé (multiplie la couleur du matériau)
        const float TeinteSombre = 0.55f;

        [MenuItem("INYS/Fantôme/Générer les animations")]
        public static void Generer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GenerateurFantome.CheminFantome);
            if (prefab == null)
            {
                // Un nouveau prefab est équipé d'office
                GenerateurFantome.PrefabFantome();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(GenerateurFantome.CheminFantome);
                return;
            }

            bool remplacer = false;
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur) != null)
            {
                int choix = EditorUtility.DisplayDialogComplex("Animations du fantôme",
                    "Les animations existent déjà. Remplacer les clips et le contrôleur ? Tes retouches dessus seront perdues.\n" +
                    "« Garder » équipe seulement le prefab avec les animations actuelles.",
                    "Remplacer", "Annuler", "Garder");
                if (choix == 1) return;
                remplacer = choix == 0;
            }

            GameObject racine = PrefabUtility.LoadPrefabContents(GenerateurFantome.CheminFantome);
            try
            {
                Equiper(racine, remplacer);
                PrefabUtility.SaveAsPrefabAsset(racine, GenerateurFantome.CheminFantome);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(GenerateurFantome.CheminFantome);
            Debug.Log("[Fantôme] Animations prêtes dans " + Dossier + ".");
        }

        /// <summary>
        /// Met le fantôme (racine d'un prefab en cours d'édition) à la bonne hiérarchie et lui ajoute
        /// l'Animator et AnimationFantome. Crée les clips et le contrôleur s'ils manquent.
        /// </summary>
        public static void Equiper(GameObject racine, bool remplacer = false)
        {
            var f = racine.GetComponent<Fantome>();
            if (f == null || f.visuel == null)
            {
                Debug.LogError("[Fantôme] Pas de Fantome ou de visuel sur " + racine.name + ".");
                return;
            }
            Transform corps = Restructurer(racine, f);
            AnimatorController controleur = Controleur(racine.transform, corps, remplacer);

            var animator = racine.GetComponent<Animator>();
            if (animator == null) animator = racine.AddComponent<Animator>();
            animator.runtimeAnimatorController = controleur;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var a = racine.GetComponent<AnimationFantome>();
            if (a == null) a = racine.AddComponent<AnimationFantome>();
            a.animator = animator;
        }

        /// <summary>
        /// Ancienne hiérarchie (le maillage directement sur « Visuel ») : on glisse un nœud
        /// « Pose » au-dessus du maillage, renommé « Corps ». Renvoie le Corps.
        /// </summary>
        static Transform Restructurer(GameObject racine, Fantome f)
        {
            Transform pose = f.visuel.Find("Pose");
            if (pose != null)
            {
                Transform c = pose.Find("Corps");
                return c != null ? c : pose;
            }

            Transform corps = f.visuel;
            var visuel = new GameObject("Visuel").transform;
            visuel.SetParent(racine.transform, false);
            visuel.SetSiblingIndex(corps.GetSiblingIndex());
            visuel.localPosition = corps.localPosition;
            visuel.localRotation = corps.localRotation;
            Vector3 s = corps.localScale;
            visuel.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));

            pose = new GameObject("Pose").transform;
            pose.SetParent(visuel, false);

            corps.SetParent(pose, false);
            corps.name = "Corps";
            corps.localPosition = Vector3.zero;
            corps.localRotation = Quaternion.identity;
            corps.localScale = Vector3.one;

            f.visuel = visuel;
            return corps;
        }

        // ------------------------------------------------------------ contrôleur

        static AnimatorController Controleur(Transform racine, Transform corps, bool remplacer)
        {
            var existant = AssetDatabase.LoadAssetAtPath<AnimatorController>(CheminControleur);
            if (existant != null && !remplacer)
            {
                // « Garder » : on ajoute seulement la couche de lueur si elle manque encore
                AjouterCoucheLueur(existant, racine, corps, false);
                AssetDatabase.SaveAssets();
                return existant;
            }

            if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder(GenerateurFantome.Dossier, "Animations");
            var clips = Clips(racine, corps, remplacer);

            if (existant != null) AssetDatabase.DeleteAsset(CheminControleur);
            var c = AnimatorController.CreateAnimatorControllerAtPath(CheminControleur);
            c.AddParameter(new AnimatorControllerParameter
            {
                name = "Etat", type = AnimatorControllerParameterType.Int, defaultInt = 0
            });
            c.AddParameter(new AnimatorControllerParameter
            {
                name = "VitesseCourse", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
            });

            AnimatorStateMachine sm = c.layers[0].stateMachine;
            var noms = System.Enum.GetNames(typeof(AnimationFantome.Etat));
            for (int i = 0; i < noms.Length; i++)
            {
                var etat = (AnimationFantome.Etat)i;
                AnimatorState st = sm.AddState(noms[i], new Vector3(300f + (i % 3) * 220f, 60f * (i / 3) - 60f, 0f));
                st.motion = clips[i];
                st.writeDefaultValues = true;
                if (etat == AnimationFantome.Etat.Course)
                {
                    st.speedParameter = "VitesseCourse";
                    st.speedParameterActive = true;
                }
                if (etat == AnimationFantome.Etat.Repos) sm.defaultState = st;

                // Une transition par état depuis Any State : AnimationFantome choisit l'état
                AnimatorStateTransition t = sm.AddAnyStateTransition(st);
                t.AddCondition(AnimatorConditionMode.Equals, i, "Etat");
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.canTransitionToSelf = false;
                t.duration = etat switch
                {
                    AnimationFantome.Etat.Mort => 0f,          // l'arrêt sur image montre tout de suite la pose
                    AnimationFantome.Etat.Dash => 0.03f,
                    AnimationFantome.Etat.Reapparition => 0f,
                    AnimationFantome.Etat.Atterrissage => 0.04f,
                    _ => 0.1f,
                };
            }
            AjouterCoucheLueur(c, racine, corps, remplacer);
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }

        /// <summary>
        /// Couche « Lueur » : deux états, Eclaire (dash disponible) et Sombre (dash utilisé), qui ne
        /// touchent qu'à la couleur du corps. Ne fait rien si la couche existe déjà.
        /// </summary>
        static void AjouterCoucheLueur(AnimatorController c, Transform racine, Transform corps, bool remplacer)
        {
            foreach (AnimatorControllerLayer l in c.layers) if (l.name == CoucheLueur) return;

            var rendu = corps.GetComponent<MeshRenderer>();
            Material m = rendu != null ? rendu.sharedMaterial : null;
            if (m == null)
            {
                Debug.LogWarning("[Fantôme] Pas de matériau sur le corps : couche « Lueur » non créée.");
                return;
            }
            string propriete = m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            Color pleine = m.HasProperty(propriete) ? m.GetColor(propriete) : Color.white;
            Color sombre = new Color(pleine.r * TeinteSombre, pleine.g * TeinteSombre, pleine.b * TeinteSombre, pleine.a);
            string chemin = AnimationUtility.CalculateTransformPath(corps, racine);
            AnimationClip eclaire = ClipCouleur("Eclaire", chemin, propriete, pleine, remplacer);
            AnimationClip assombri = ClipCouleur("Sombre", chemin, propriete, sombre, remplacer);

            bool aParam = false;
            foreach (AnimatorControllerParameter p in c.parameters) if (p.name == "DashDispo") aParam = true;
            if (!aParam)
                c.AddParameter(new AnimatorControllerParameter
                {
                    name = "DashDispo", type = AnimatorControllerParameterType.Bool, defaultBool = true
                });

            var sm = new AnimatorStateMachine { name = CoucheLueur, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(sm, c);
            c.AddLayer(new AnimatorControllerLayer
            {
                name = CoucheLueur,
                stateMachine = sm,
                defaultWeight = 1f,
                blendingMode = AnimatorLayerBlendingMode.Override,
            });

            // Sans « write defaults » : la couche ne doit pas écraser la pose de la couche de base
            AnimatorState etatEclaire = sm.AddState("Eclaire", new Vector3(300f, 0f, 0f));
            etatEclaire.motion = eclaire;
            etatEclaire.writeDefaultValues = false;
            AnimatorState etatSombre = sm.AddState("Sombre", new Vector3(300f, 100f, 0f));
            etatSombre.motion = assombri;
            etatSombre.writeDefaultValues = false;
            sm.defaultState = etatEclaire;

            Transition(etatEclaire, etatSombre, AnimatorConditionMode.IfNot);
            Transition(etatSombre, etatEclaire, AnimatorConditionMode.If);
            EditorUtility.SetDirty(c);
        }

        static void Transition(AnimatorState de, AnimatorState vers, AnimatorConditionMode mode)
        {
            AnimatorStateTransition t = de.AddTransition(vers);
            t.AddCondition(mode, 0f, "DashDispo");
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0.08f;
        }

        /// <summary>Clip qui tient le corps à une couleur (les deux clés se retouchent ensuite).</summary>
        static AnimationClip ClipCouleur(string nom, string chemin, string propriete, Color couleur, bool remplacer)
        {
            string cheminClip = $"{Dossier}/{nom}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cheminClip);
            bool nouveau = clip == null;
            if (!nouveau && !remplacer) return clip;
            if (nouveau) clip = new AnimationClip { name = nom };
            else clip.ClearCurves();

            string[] canaux = { "r", "g", "b", "a" };
            for (int i = 0; i < 4; i++)
            {
                var courbe = AnimationCurve.Constant(0f, 0.1f, couleur[i]);
                AnimationUtility.SetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve(chemin, typeof(MeshRenderer), $"material.{propriete}.{canaux[i]}"), courbe);
            }
            var reglages = AnimationUtility.GetAnimationClipSettings(clip);
            reglages.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, reglages);

            if (nouveau) AssetDatabase.CreateAsset(clip, cheminClip);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        // ------------------------------------------------------------ clips

        /// <summary>Une image clé : décalage, inclinaison (degrés, vers l'avant si négatif),
        /// échelle de la pose, et décalage des yeux (vers l'avant en x).</summary>
        struct Cle
        {
            public float t, x, y, rot, sx, sy, ox, oy;

            public Cle(float t, float x = 0f, float y = 0f, float rot = 0f, float sx = 1f, float sy = 1f,
                       float ox = 0f, float oy = 0f)
            {
                this.t = t; this.x = x; this.y = y; this.rot = rot;
                this.sx = sx; this.sy = sy; this.ox = ox; this.oy = oy;
            }
        }

        static AnimationClip[] Clips(Transform racine, Transform corps, bool remplacer)
        {
            // Les yeux, et leur place de repos
            var yeux = new List<Transform>();
            var g = corps.GetComponent<GhostPlaceholder>();
            if (g != null && g.yeux != null)
                foreach (Transform o in g.yeux) if (o != null) yeux.Add(o);

            var d = new Dictionary<AnimationFantome.Etat, (Cle[] cles, bool boucle)>
            {
                // Respiration lente
                [AnimationFantome.Etat.Repos] = (new[]
                {
                    new Cle(0f),
                    new Cle(1f, y: 0.03f, sx: 1.03f, sy: 0.97f),
                    new Cle(2f),
                }, true),
                // Penché vers l'avant, petits rebonds, les yeux regardent devant
                [AnimationFantome.Etat.Course] = (new[]
                {
                    new Cle(0f, rot: -8f, sx: 1.03f, sy: 0.96f, ox: 0.04f),
                    new Cle(0.09f, y: 0.04f, rot: -10f, sx: 0.98f, sy: 1.03f, ox: 0.04f),
                    new Cle(0.18f, rot: -8f, sx: 1.03f, sy: 0.96f, ox: 0.04f),
                    new Cle(0.27f, y: 0.04f, rot: -6f, sx: 0.98f, sy: 1.03f, ox: 0.04f),
                    new Cle(0.36f, rot: -8f, sx: 1.03f, sy: 0.96f, ox: 0.04f),
                }, true),
                // Étiré vers le haut, les yeux levés
                [AnimationFantome.Etat.Saut] = (new[]
                {
                    new Cle(0f, rot: -4f, sx: 0.92f, sy: 1.08f, ox: 0.02f, oy: 0.04f),
                    new Cle(0.3f, rot: -2f, sx: 0.96f, sy: 1.04f, ox: 0.02f, oy: 0.03f),
                }, false),
                // Gonflé, flotte en tanguant, les yeux baissés
                [AnimationFantome.Etat.Chute] = (new[]
                {
                    new Cle(0f, rot: -3f, sx: 1.05f, sy: 0.97f, ox: 0.01f, oy: -0.03f),
                    new Cle(0.25f, y: 0.02f, rot: 3f, sx: 1.03f, sy: 0.99f, ox: 0.01f, oy: -0.035f),
                    new Cle(0.5f, rot: -3f, sx: 1.05f, sy: 0.97f, ox: 0.01f, oy: -0.03f),
                }, true),
                // Plaqué au mur (devant lui), qui frotte ; les yeux regardent loin du mur
                [AnimationFantome.Etat.Mur] = (new[]
                {
                    new Cle(0f, x: 0.03f, rot: 6f, sx: 0.92f, sy: 1.04f, ox: -0.04f, oy: 0.02f),
                    new Cle(0.12f, x: 0.03f, y: 0.01f, rot: 7f, sx: 0.92f, sy: 1.04f, ox: -0.04f, oy: 0.02f),
                    new Cle(0.24f, x: 0.03f, rot: 6f, sx: 0.92f, sy: 1.04f, ox: -0.04f, oy: 0.02f),
                }, true),
                // Élan : se ramasse puis file (l'étirement selon la direction reste dans Fantome)
                [AnimationFantome.Etat.Dash] = (new[]
                {
                    new Cle(0f, sx: 0.9f, sy: 0.9f, ox: 0.05f),
                    new Cle(0.06f, rot: -6f, sx: 1.08f, sy: 1.08f, ox: 0.05f),
                    new Cle(0.2f, rot: -3f, ox: 0.04f),
                }, false),
                // Tassé au contact, puis revient
                [AnimationFantome.Etat.Atterrissage] = (new[]
                {
                    new Cle(0f, y: -0.05f, sx: 1.15f, sy: 0.85f, oy: -0.02f),
                    new Cle(0.15f),
                }, false),
                // Gonfle et tourne (la première image est celle de l'arrêt sur image)
                [AnimationFantome.Etat.Mort] = (new[]
                {
                    new Cle(0f, rot: 10f, sx: 1.2f, sy: 1.2f, oy: 0.03f),
                    new Cle(0.3f, rot: 35f, sx: 1.5f, sy: 1.5f, oy: 0.03f),
                }, false),
                // Surgit du point de réapparition, dépasse un peu sa taille, se pose
                [AnimationFantome.Etat.Reapparition] = (new[]
                {
                    new Cle(0f, rot: 20f, sx: 0.05f, sy: 0.05f),
                    new Cle(0.2f, rot: -4f, sx: 1.12f, sy: 1.12f),
                    new Cle(0.35f),
                }, false),
            };

            int n = System.Enum.GetValues(typeof(AnimationFantome.Etat)).Length;
            var clips = new AnimationClip[n];
            for (int i = 0; i < n; i++)
            {
                var etat = (AnimationFantome.Etat)i;
                string chemin = $"{Dossier}/{etat}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(chemin);
                bool nouveau = clip == null;
                if (!nouveau && !remplacer)
                {
                    clips[i] = clip;
                    continue;
                }
                if (nouveau) clip = new AnimationClip { name = etat.ToString() };
                else clip.ClearCurves();

                var (cles, boucle) = d[etat];
                Remplir(clip, cles, racine, yeux);
                var reglages = AnimationUtility.GetAnimationClipSettings(clip);
                reglages.loopTime = boucle;
                AnimationUtility.SetAnimationClipSettings(clip, reglages);

                if (nouveau) AssetDatabase.CreateAsset(clip, chemin);
                else EditorUtility.SetDirty(clip);
                clips[i] = clip;
            }
            return clips;
        }

        static void Remplir(AnimationClip clip, Cle[] cles, Transform racine, List<Transform> yeux)
        {
            Courbe(clip, CheminPose, "m_LocalPosition.x", cles, c => c.x);
            Courbe(clip, CheminPose, "m_LocalPosition.y", cles, c => c.y);
            Courbe(clip, CheminPose, "m_LocalPosition.z", cles, c => 0f);
            Courbe(clip, CheminPose, "localEulerAnglesRaw.x", cles, c => 0f);
            Courbe(clip, CheminPose, "localEulerAnglesRaw.y", cles, c => 0f);
            Courbe(clip, CheminPose, "localEulerAnglesRaw.z", cles, c => c.rot);
            Courbe(clip, CheminPose, "m_LocalScale.x", cles, c => c.sx);
            Courbe(clip, CheminPose, "m_LocalScale.y", cles, c => c.sy);
            Courbe(clip, CheminPose, "m_LocalScale.z", cles, c => 1f);

            foreach (Transform oeil in yeux)
            {
                string chemin = AnimationUtility.CalculateTransformPath(oeil, racine);
                Vector3 p = oeil.localPosition;
                Courbe(clip, chemin, "m_LocalPosition.x", cles, c => p.x + c.ox);
                Courbe(clip, chemin, "m_LocalPosition.y", cles, c => p.y + c.oy);
                Courbe(clip, chemin, "m_LocalPosition.z", cles, c => p.z);
            }
        }

        static void Courbe(AnimationClip clip, string chemin, string propriete, Cle[] cles, System.Func<Cle, float> valeur)
        {
            var courbe = new AnimationCurve();
            foreach (Cle c in cles) courbe.AddKey(c.t, valeur(c));
            for (int i = 0; i < courbe.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(courbe, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(courbe, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(chemin, typeof(Transform), propriete), courbe);
        }
    }
}
