using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightRide.EditorTools
{
    public static class CreateGameScene
    {
        [MenuItem("Tools/Night Ride/게임 씬 만들기")]
        static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameManager>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/NightRide/NightRide.unity");
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
