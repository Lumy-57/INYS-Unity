using System.Collections.Generic;
using System.IO;
using INYS.Elements;
using INYS.Hub;
using INYS.Hub.Edition;
using INYS.Joueur;
using INYS.Joueur.Edition;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace INYS.Niveaux.Edition
{
    /// <summary>
    /// Menu INYS > Niveaux > Générer le chapitre 1 : recrée les 5 niveaux du chapitre 1 de Godot
    /// (Braises, Cendres, Murets, Éveil, Souffle), une scène par niveau dans
    /// Assets/Scenes/Chapitres/Chapitre 1, avec les tuiles, les murs taillés et les pentes peints
    /// dans une Tilemap, les plateformes mobiles et les sorties (prefabs d'Assets/Elements), le
    /// fantôme au départ et la caméra bornée aux limites de la salle. Chaque sortie mène au
    /// niveau suivant ; celle de Souffle termine le chapitre. Le chapitre 1 du hub ouvre Braises.
    /// Une case Godot (16 px) = 1 unité ; Y est retourné (vers le haut dans Unity).
    /// À lancer après INYS > Tuiles, INYS > Murs, INYS > Éléments et INYS > Hub.
    /// </summary>
    public static class GenerateurNiveaux
    {
        const string DossierScenes = "Assets/Scenes/Chapitres/Chapitre 1";
        const string IdChapitre = "chapitre-1";
        const float Px = 1f / 16f;

        const string DossierTuiles = "Assets/Tuiles/Base/Tuiles";
        const string DossierMurs = "Assets/Tuiles/Murs";
        const string DossierPentes = DossierMurs + "/Pentes";
        const string PrefabPlateforme = "Assets/Elements/Prefabs/Plateforme.prefab";
        const string PrefabSortie = "Assets/Elements/Prefabs/Sortie.prefab";

        // Lettre Godot → tuile de base (Assets/Tuiles/Base/Tuiles)
        static readonly Dictionary<char, string> TuilesBase = new Dictionary<char, string>
        {
            { '#', "Mur" }, { '%', "FausseParoi" }, { '=', "Miroir" },
            { '^', "PicsHaut" }, { 'v', "PicsBas" }, { '<', "PicsGauche" }, { '>', "PicsDroite" },
            { 'B', "Sablier" }, { 'D', "Cristal" }, { '*', "Etincelle" }, { 'p', "Pont" },
            { 'I', "MurInvisible" }, { 'e', "SortieSecrete" },
        };

        // Tuiles de base qui peuvent manquer (générateur des tuiles plus ancien) : la case reste vide
        static readonly Dictionary<char, string> TuilesFacultatives = new Dictionary<char, string>
        {
            { 'C', "Bougie" },
        };

        // Lettre Godot → Rule Tile des murs taillés (Assets/Tuiles/Murs)
        static readonly Dictionary<char, string> TuilesMurs = new Dictionary<char, string>
        {
            { 'r', "Roche" }, { 't', "Pierre taillée" }, { 'g', "Givre" },
        };

        const string LettresPentes = "jkuncdfhlmos";

        [MenuItem("INYS/Niveaux/Générer le chapitre 1")]
        public static void Generer()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var tuiles = ChargerTuiles(out List<string> manquantes);
            var plateforme = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPlateforme);
            var sortie = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabSortie);
            if (plateforme == null) manquantes.Add(PrefabPlateforme + " (INYS > Éléments > Générer les prefabs)");
            if (sortie == null) manquantes.Add(PrefabSortie + " (INYS > Éléments > Générer les prefabs)");
            if (manquantes.Count > 0)
            {
                EditorUtility.DisplayDialog("Niveaux", "Il manque :\n\n" + string.Join("\n", manquantes), "OK");
                return;
            }

            NiveauGodot[] niveaux = NiveauxChapitre1.Niveaux;
            var chemins = new string[niveaux.Length];
            bool existent = false;
            for (int i = 0; i < niveaux.Length; i++)
            {
                chemins[i] = $"{DossierScenes}/{i + 1:00} - {niveaux[i].nom}.unity";
                existent |= File.Exists(chemins[i]);
            }
            if (existent && !EditorUtility.DisplayDialog("Niveaux",
                    "Des scènes du chapitre 1 existent déjà dans " + DossierScenes + ". Les remplacer ?", "Remplacer", "Annuler"))
                return;

            CreerDossier(DossierScenes);
            string precedente = SceneManager.GetActiveScene().path;
            try
            {
                for (int i = 0; i < niveaux.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Niveaux", niveaux[i].nom, (float)i / niveaux.Length);
                    Construire(niveaux[i], chemins[i], i + 1 < niveaux.Length ? chemins[i + 1] : null, tuiles, plateforme, sortie);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AjouterAuxBuildSettings(chemins);
            BrancherAuHub(chemins[0]);
            AssetDatabase.SaveAssets();

            if (!string.IsNullOrEmpty(precedente) && File.Exists(precedente))
                EditorSceneManager.OpenScene(precedente);
            Debug.Log($"[Niveaux] {niveaux.Length} niveaux du chapitre 1 générés dans {DossierScenes}.");
        }

        // ---------------------------------------------------------------- scène

        static void Construire(NiveauGodot n, string chemin, string suivant, Dictionary<char, TileBase> tuiles,
                               GameObject prefabPlateforme, GameObject prefabSortie)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // La caméra par défaut laisse la place au prefab Caméra Fantôme
            foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(c.gameObject);

            var racine = new GameObject("Niveau");
            var niveau = racine.AddComponent<Niveau>();
            niveau.nom = n.nom;
            niveau.suivant = suivant;

            // Carte
            var grille = new GameObject("Grille");
            grille.transform.SetParent(racine.transform, false);
            grille.AddComponent<Grid>();
            var carte = new GameObject("Carte");
            carte.transform.SetParent(grille.transform, false);
            var tilemap = carte.AddComponent<Tilemap>();
            // Les icônes 2D ne servent qu'à peindre : on ne montre que la 3D (à réactiver pour éditer)
            carte.AddComponent<TilemapRenderer>().enabled = false;

            var positions = new List<Vector3Int>();
            var aPoser = new List<TileBase>();
            var inconnues = new HashSet<char>();
            Vector2? depart = null;
            for (int ligne = 0; ligne < n.carte.Length; ligne++)
            {
                string rangee = n.carte[ligne];
                for (int col = 0; col < rangee.Length; col++)
                {
                    char c = rangee[col];
                    if (c == '.') continue;
                    Vector2Int g = new Vector2Int(n.origine.x + col, n.origine.y + ligne);
                    if (c == 'P')
                    {
                        // Comme dans Godot : milieu de la case, pieds sur le bas de la case
                        depart = new Vector2(g.x + 0.5f, -(g.y + 1) + 7f * Px);
                        continue;
                    }
                    if (tuiles.TryGetValue(c, out TileBase t))
                    {
                        positions.Add(Case(g));
                        aPoser.Add(t);
                    }
                    else inconnues.Add(c);
                }
            }
            tilemap.SetTiles(positions.ToArray(), aPoser.ToArray());
            if (inconnues.Count > 0)
                Debug.LogWarning($"[Niveaux] {n.nom} : cases laissées vides (pas encore d'équivalent dans Unity) : {string.Join(" ", inconnues)}");

            // Éléments
            var elements = new GameObject("Éléments");
            elements.transform.SetParent(racine.transform, false);
            int k = 0;
            foreach (PlateformeGodot p in n.plateformes)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabPlateforme, elements.transform);
                go.name = k++ == 0 ? "Plateforme" : $"Plateforme {k}";
                // Godot : coin en haut à gauche, la taille descend ; Unity : coin en bas à gauche
                go.transform.localPosition = new Vector3(p.position.x * Px, -(p.position.y * Px + p.taille.y), 0f);
                var e = go.GetComponent<Plateforme>();
                e.taille = p.taille;
                e.course = new Vector2Int(p.course.x, -p.course.y);
                e.pause = p.pause;
                e.depart = p.depart;
                e.declenchement = (Plateforme.Declenchement)p.declenchement;
                e.propulsion = p.propulsion * Px;
                e.montrerTrace = p.montrerTrace;
                e.resetMort = p.resetMort;
                e.sansRetour = p.sansRetour;
                e.vitesse = p.vitesse * Px;
                e.acceleration = (Plateforme.Acceleration)p.acceleration;
                e.memeRetour = p.memeRetour;
                e.vitesseRetour = p.vitesseRetour * Px;
                e.accelerationRetour = (Plateforme.Acceleration)p.accelerationRetour;
                Valider(e);
            }
            k = 0;
            foreach (SortieGodot s in n.sorties)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabSortie, elements.transform);
                go.name = k++ == 0 ? "Sortie" : $"Sortie {k}";
                go.transform.localPosition = new Vector3(s.position.x * Px, -(s.position.y * Px) - 1f, 0f);
                var e = go.GetComponent<Sortie>();
                e.orientation = s.couchee ? Sortie.Orientation.Couchee : Sortie.Orientation.Debout;
                e.largeur = s.largeur;
                Valider(e);
            }

            // Fantôme et caméra
            Vector2 pos = depart ?? Vector2.zero;
            if (depart == null) Debug.LogWarning($"[Niveaux] {n.nom} : pas de départ P dans la carte.");
            var fantomeGo = (GameObject)PrefabUtility.InstantiatePrefab(GenerateurFantome.PrefabFantome());
            fantomeGo.transform.position = pos;
            var fantome = fantomeGo.GetComponent<Fantome>();

            var cameraGo = (GameObject)PrefabUtility.InstantiatePrefab(GenerateurFantome.PrefabCamera());
            var suivi = cameraGo.GetComponent<CameraFantome>();
            suivi.cible = fantome;
            suivi.limiter = true;
            // Limites Godot (Y vers le bas) → Unity (Y vers le haut)
            suivi.limites = new Rect(n.limites.x, -(n.limites.y + n.limites.height), n.limites.width, n.limites.height);
            cameraGo.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y + suivi.decalage.y, -suivi.distance), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(suivi);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cameraGo.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, chemin);
        }

        /// <summary>Case Godot (Y vers le bas) → case de la Tilemap (Y vers le haut).</summary>
        static Vector3Int Case(Vector2Int g) => new Vector3Int(g.x, -g.y - 1, 0);

        static void Valider(ElementNiveau e)
        {
            e.Rafraichir();
            PrefabUtility.RecordPrefabInstancePropertyModifications(e);
            PrefabUtility.RecordPrefabInstancePropertyModifications(e.transform);
        }

        // ---------------------------------------------------------------- tuiles

        static Dictionary<char, TileBase> ChargerTuiles(out List<string> manquantes)
        {
            manquantes = new List<string>();
            var tuiles = new Dictionary<char, TileBase>();
            foreach (var kv in TuilesBase)
            {
                string chemin = $"{DossierTuiles}/{kv.Value}.asset";
                var t = AssetDatabase.LoadAssetAtPath<TileBase>(chemin);
                if (t != null) tuiles[kv.Key] = t;
                else manquantes.Add(chemin + " (INYS > Tuiles > Générer les tuiles)");
            }
            foreach (var kv in TuilesFacultatives)
            {
                var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{DossierTuiles}/{kv.Value}.asset");
                if (t != null) tuiles[kv.Key] = t;
            }
            foreach (var kv in TuilesMurs)
            {
                string chemin = $"{DossierMurs}/{kv.Value}.asset";
                var t = AssetDatabase.LoadAssetAtPath<TileBase>(chemin);
                if (t != null) tuiles[kv.Key] = t;
                else manquantes.Add(chemin + " (INYS > Murs > Générer les murs)");
            }
            // Pentes : « j - Raide, sol qui monte à droite.asset »…
            if (AssetDatabase.IsValidFolder(DossierPentes))
                foreach (string guid in AssetDatabase.FindAssets("t:TileBase", new[] { DossierPentes }))
                {
                    string chemin = AssetDatabase.GUIDToAssetPath(guid);
                    string nom = Path.GetFileNameWithoutExtension(chemin);
                    if (nom.Length > 2 && nom[1] == ' ' && LettresPentes.IndexOf(nom[0]) >= 0)
                        tuiles[nom[0]] = AssetDatabase.LoadAssetAtPath<TileBase>(chemin);
                }
            foreach (char c in LettresPentes)
                if (!tuiles.ContainsKey(c))
                {
                    manquantes.Add($"la pente « {c} » dans {DossierPentes} (INYS > Murs > Générer les murs)");
                    break;
                }
            return tuiles;
        }

        // ---------------------------------------------------------------- hub

        static void AjouterAuxBuildSettings(string[] chemins)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string chemin in chemins)
                if (!scenes.Exists(s => s.path == chemin))
                    scenes.Add(new EditorBuildSettingsScene(chemin, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Le chapitre 1 de la liste du hub ouvre le premier niveau.</summary>
        static void BrancherAuHub(string premier)
        {
            ListeChapitres liste = GenerateurHub.TrouverListe();
            Chapitre c = liste != null ? liste.Trouver(IdChapitre) : null;
            if (c == null)
            {
                Debug.LogWarning($"[Niveaux] Chapitre « {IdChapitre} » introuvable dans la liste des chapitres " +
                                 "(INYS > Hub > Générer le château) : à brancher à la main sur " + premier);
                return;
            }
            c.scene = premier;
            EditorUtility.SetDirty(liste);
        }

        static void CreerDossier(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin)) return;
            string parent = Path.GetDirectoryName(chemin).Replace('\\', '/');
            CreerDossier(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(chemin));
        }
    }
}
