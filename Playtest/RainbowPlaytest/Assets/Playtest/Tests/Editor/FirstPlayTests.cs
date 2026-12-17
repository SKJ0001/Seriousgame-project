using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public class FirstPlayTests
{
    const string ScenePath = "Assets/Playtest/Scenes/FirstPlay.unity";

    [Test]
    public void SceneUsesFinalArtAndAllThirtySixChoices()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var controller = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
            .Single(component => component && component.GetType().FullName == "Rainbow.Playtest.FirstPlay");
        var fields = new SerializedObject(controller);
        var art = (Component)fields.FindProperty("finalArtPrefab").objectReferenceValue;
        Assert.That(art.gameObject, Is.EqualTo(Resources.Load<GameObject>("FinalArt68/SurfaceV2")));
        var funeral = fields.FindProperty("funeral");
        foreach (string reference in new[] { "placements", "art" })
            Assert.That(funeral.FindPropertyRelative(reference).objectReferenceValue, Is.Not.Null);
        var manuscript = (TextAsset)funeral.FindPropertyRelative("manuscript").objectReferenceValue;
        var choices = manuscript.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(row => row.Split('\t')).ToArray();
        Assert.That(choices, Has.Length.EqualTo(36));
        Assert.That(choices.All(c => c.Length == 8 && c.All(s => !string.IsNullOrWhiteSpace(s))), Is.True);
        Assert.That(choices.Select(c => c[1]).Distinct().Count(), Is.EqualTo(36));
        var items = choices.GroupBy(c => c[0]).ToArray();
        Assert.That(items, Has.Length.EqualTo(12));
        Assert.That(items.All(item => item.Count() == 3), Is.True);
    }

    [UnityTest]
    public IEnumerator FirstPlayStartsAtTitle()
    {
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        yield return null;
        var controller = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(component => component && component.GetType().FullName == "Rainbow.Playtest.FirstPlay");
        Assert.That(controller.isActiveAndEnabled, Is.True);
        var stage = controller.GetType().GetField("stage",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.That(stage.GetValue(controller).ToString(), Is.EqualTo("Title"));
        LogAssert.NoUnexpectedReceived();
        yield return new ExitPlayMode();
    }
}
