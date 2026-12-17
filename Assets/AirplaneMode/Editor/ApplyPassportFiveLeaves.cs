using System;
using AirplaneMode.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyPassportFiveLeaves
{
    public static string ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode first");
        var book = UnityEngine.Object.FindAnyObjectByType<PassportPageBook>(FindObjectsInactive.Include);
        if (book == null || book.pageHinges == null || book.pageHinges.Length < 3)
            throw new InvalidOperationException("Prototype passport leaves missing");
        if (book.pageHinges.Length >= 5) return "Passport already has five leaves";
        var leaves = new Transform[5];
        Array.Copy(book.pageHinges, leaves, book.pageHinges.Length);
        var source = book.pageHinges[2];
        for (int i = book.pageHinges.Length; i < 5; i++)
        {
            var duplicate = UnityEngine.Object.Instantiate(source.gameObject, source.parent);
            Undo.RegisterCreatedObjectUndo(duplicate, "Add passport leaf " + (i + 1));
            duplicate.name = "Page " + (i + 1) + " · spine bone";
            duplicate.transform.localPosition = source.localPosition + new Vector3(0, (i - 2) * .003f, 0);
            duplicate.transform.localRotation = source.localRotation;
            foreach (Transform child in duplicate.transform)
                if (child.name.StartsWith("Paper leaf", StringComparison.Ordinal))
                    child.name = "Paper leaf " + (i + 1);
            leaves[i] = duplicate.transform;
        }
        book.pageHinges = leaves;
        EditorUtility.SetDirty(book);
        EditorSceneManager.SaveScene(book.gameObject.scene);
        return "Five physical leaves bound to five passport bookmarks";
    }
}
