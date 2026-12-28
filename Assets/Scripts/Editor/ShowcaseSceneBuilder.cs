using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// DungeonRanger > Create Showcase Scene: makes Assets/Scenes/Showcase.unity with
///   1 Main Menu: the title screen, drawn in the Game view without pressing Play,
///   Showcase: builds the sample rooms (characters, items, traps, wands, rings, bosses, characters and a room per floor) in edit mode,
/// plus a camera aimed at the rooms and a light. Running it again replaces the scene.
/// The scene is not added to the build.
/// </summary>
public static class ShowcaseSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Showcase.unity";

    [MenuItem("DungeonRanger/Create Showcase Scene")]
    public static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var center = PrototypeShowcase.Center;
        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.transform.position = center + new Vector3(0f, 62f, -58f);
        camera.transform.LookAt(center);
        camera.fieldOfView = 50f;
        camera.farClipPlane = 400f;
        camera.gameObject.AddComponent<AudioListener>();

        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

        new GameObject("1 Main Menu").AddComponent<PrototypeMainMenu>();
        new GameObject("Showcase (Rooms 2-7)").AddComponent<PrototypeShowcase>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        SceneView.lastActiveSceneView?.LookAt(center, Quaternion.Euler(45f, 0f, 0f), 70f);
        Debug.Log($"Showcase scene saved to {ScenePath}.");
    }
}
