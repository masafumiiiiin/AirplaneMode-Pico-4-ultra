using System;
using AirplaneMode.Archive;
using AirplaneMode.Cabin;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using AirplaneMode.Home;
using AirplaneMode.Tickets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplyStage11JourneySettings
{
    public static string ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode first");
        var checkIn = UnityEngine.Object.FindAnyObjectByType<CheckInPanel>(FindObjectsInactive.Include);
        var search = UnityEngine.Object.FindAnyObjectByType<FlightSearchPanel>(FindObjectsInactive.Include);
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>(FindObjectsInactive.Include);
        var ticket = UnityEngine.Object.FindAnyObjectByType<TicketPrintController>(FindObjectsInactive.Include);
        var passport = UnityEngine.Object.FindAnyObjectByType<PassportArchiveView>(FindObjectsInactive.Include);
        var archive = UnityEngine.Object.FindAnyObjectByType<FlightArchiveController>(FindObjectsInactive.Include);
        if (checkIn == null || search == null || cabin == null || ticket == null || passport == null || archive == null)
            throw new InvalidOperationException("Stage 11 journey bindings missing");

        checkIn.savePresetButton = PresetButton(checkIn,"Save service preset","保存偏好",new Vector2(-102,-166));
        checkIn.loadPresetButton = PresetButton(checkIn,"Load service preset","载入偏好",new Vector2(102,-166));
        search.quickTicket = ticket;
        search.quickCabin = cabin;
        passport.clipboard = ticket.collectionHanging == null ? null : ticket.collectionHanging.parent;
        if (passport.clipboard != null) passport.clipboard.gameObject.SetActive(false);

        if (archive.stampButton != null) Undo.DestroyObjectImmediate(archive.stampButton.gameObject);
        if (archive.skipStampButton != null) Undo.DestroyObjectImmediate(archive.skipStampButton.gameObject);
        if (archive.stampVisual != null) Undo.DestroyObjectImmediate(archive.stampVisual);
        archive.stampButton = null;
        archive.skipStampButton = null;
        archive.stampVisual = null;
        if (archive.collectButton != null)
            ((RectTransform)archive.collectButton.transform).anchoredPosition = new Vector2(-145,-69);
        if (archive.historyButton != null)
            ((RectTransform)archive.historyButton.transform).anchoredPosition = new Vector2(145,-69);

        foreach (var obj in new UnityEngine.Object[] { checkIn, search, passport, archive }) EditorUtility.SetDirty(obj);
        EditorSceneManager.SaveScene(checkIn.gameObject.scene);
        return "Service presets, quick/full journey, passport clipboard and stamp removal bound";
    }

    static Button PresetButton(CheckInPanel checkIn,string name,string title,Vector2 position)
    {
        var existing=checkIn.servicePage.Find(name);
        if (existing != null) return existing.GetComponent<Button>();
        var sample=checkIn.mealButtons[0];
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(Button));
        Undo.RegisterCreatedObjectUndo(go,"Add service preset button");
        go.transform.SetParent(checkIn.servicePage,false);
        var rect=(RectTransform)go.transform;rect.sizeDelta=new Vector2(182,43);rect.anchoredPosition=position;
        var image=go.GetComponent<UnityEngine.UI.Image>();
        image.material=sample.image.material;image.color=sample.image.color;
        var button=go.GetComponent<Button>();button.colors=sample.colors;
        var label=new GameObject("Label",typeof(RectTransform),typeof(Text));
        label.transform.SetParent(go.transform,false);
        var labelRect=(RectTransform)label.transform;labelRect.sizeDelta=rect.sizeDelta;
        var sampleText=sample.GetComponentInChildren<Text>(true);
        var text=label.GetComponent<Text>();
        text.font=sampleText.font;text.fontSize=sampleText.fontSize;
        text.color=sampleText.color;text.alignment=TextAnchor.MiddleCenter;text.text=title;
        text.raycastTarget=false;
        return button;
    }
}
