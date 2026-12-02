using System.Linq;
using UnityEditor;
using UnityEngine;

namespace INYS.Hub.Edition
{
    /// <summary>Choisir une scène dans le projet pour un chemin de scène.</summary>
    [CustomPropertyDrawer(typeof(ChampSceneAttribute))]
    class ChampSceneDessin : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty prop, GUIContent label)
        {
            if (prop.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, prop, label);
                return;
            }
            var actuelle = string.IsNullOrEmpty(prop.stringValue) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(prop.stringValue);
            EditorGUI.BeginChangeCheck();
            var choisie = (SceneAsset)EditorGUI.ObjectField(position, label, actuelle, typeof(SceneAsset), false);
            if (EditorGUI.EndChangeCheck())
                prop.stringValue = choisie != null ? AssetDatabase.GetAssetPath(choisie) : "";
        }
    }

    /// <summary>Choisir un chapitre de la liste pour un identifiant.</summary>
    [CustomPropertyDrawer(typeof(ChoixChapitreAttribute))]
    class ChoixChapitreDessin : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty prop, GUIContent label)
        {
            ListeChapitres liste = prop.serializedObject.targetObject as ListeChapitres;
            if (liste == null)
                liste = prop.serializedObject.FindProperty("liste")?.objectReferenceValue as ListeChapitres;
            if (liste == null || prop.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, prop, label);
                return;
            }
            var ids = liste.chapitres.Where(c => c != null).Select(c => c.id).ToList();
            var noms = liste.chapitres.Where(c => c != null).Select(c => new GUIContent($"{c.titre}  ({c.id})")).ToList();
            int i = ids.IndexOf(prop.stringValue);
            if (i < 0 && !string.IsNullOrEmpty(prop.stringValue))
            {
                ids.Add(prop.stringValue);
                noms.Add(new GUIContent($"? {prop.stringValue} (introuvable)"));
                i = ids.Count - 1;
            }
            int n = EditorGUI.Popup(position, label, i, noms.ToArray());
            if (n != i && n >= 0) prop.stringValue = ids[n];
        }
    }

    /// <summary>Outils pour tester les verrous des tableaux sans jouer les chapitres.</summary>
    static class ProgressionMenu
    {
        [MenuItem("INYS/Hub/Progression/Effacer la progression")]
        static void Effacer()
        {
            Progression.Reinitialiser();
            Debug.Log("[Hub] Progression effacée.");
        }

        [MenuItem("INYS/Hub/Progression/Terminer le chapitre suivant")]
        static void TerminerSuivant()
        {
            ListeChapitres l = GenerateurHub.TrouverListe();
            if (l == null) return;
            Progression.Recharger();
            Chapitre c = l.chapitres.FirstOrDefault(x => x != null && !Progression.EstTermine(x.id));
            if (c == null) { Debug.Log("[Hub] Tous les chapitres sont déjà terminés."); return; }
            Progression.Terminer(c.id);
            Debug.Log($"[Hub] « {c.titre} » compte comme terminé.");
        }

        [MenuItem("INYS/Hub/Progression/Terminer tous les chapitres")]
        static void TerminerTout()
        {
            ListeChapitres l = GenerateurHub.TrouverListe();
            if (l == null) return;
            Progression.Recharger();
            foreach (Chapitre c in l.chapitres) if (c != null) Progression.Terminer(c.id);
            Debug.Log("[Hub] Tous les chapitres comptent comme terminés.");
        }

        [MenuItem("INYS/Hub/Progression/Ajouter une étincelle")]
        static void Etincelle()
        {
            Progression.Recharger();
            Progression.DonnerEtincelle("test-" + System.Guid.NewGuid().ToString("N"));
            Debug.Log($"[Hub] Étincelles : {Progression.Etincelles}.");
        }
    }
}
