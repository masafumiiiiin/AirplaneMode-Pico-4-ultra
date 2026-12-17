using System;
using AirplaneMode.Cabin;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ApplyFocusRouteHeader
{
    public static string ApplyToActiveScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before editing the focus HUD");
        var cabin = UnityEngine.Object.FindAnyObjectByType<CabinExperienceController>();
        ApplyToCabin(cabin);
        EditorSceneManager.SaveScene(cabin.gameObject.scene);
        return "Focus route endpoints, times, beacons and dashed aircraft path bound";
    }

    public static void ApplyToCabin(CabinExperienceController cabin)
    {
        if (cabin == null || cabin.routeText == null) throw new InvalidOperationException("Cabin route label missing");
        var parent = cabin.routeText.transform.parent as RectTransform;
        if (parent == null) throw new InvalidOperationException("Cabin map panel missing");
        var existing = parent.Find("Route endpoints and scheduled times");
        if (existing != null)
        {
            BindExisting(cabin,existing);
            cabin.routeText.gameObject.SetActive(false);
            return;
        }
        var font = cabin.routeText.font;
        var header = new GameObject("Route endpoints and scheduled times",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        Undo.RegisterCreatedObjectUndo(header,"Add focus route header");
        header.transform.SetParent(parent,false);
        var rect = (RectTransform)header.transform;
        rect.anchoredPosition = new Vector2(0,91);
        rect.sizeDelta = new Vector2(498,67);
        var background = header.GetComponent<UnityEngine.UI.Image>();
        background.color = new Color(.025f,.065f,.12f,.86f);
        background.raycastTarget = false;

        cabin.routeOriginText = Label(rect,"Origin code",new Vector2(-181,10),new Vector2(76,34),22,font);
        cabin.routeDestinationText = Label(rect,"Destination code",new Vector2(181,10),new Vector2(76,34),22,font);
        cabin.routeDepartureTimeText = Label(rect,"Departure time UTC",new Vector2(-179,-18),new Vector2(145,25),14,font);
        cabin.routeArrivalTimeText = Label(rect,"Arrival time UTC",new Vector2(179,-18),new Vector2(145,25),14,font);
        Label(rect,"Departure beacon icon",new Vector2(-231,11),new Vector2(28,31),22,font).text = "◉";
        Label(rect,"Arrival beacon icon",new Vector2(231,11),new Vector2(28,31),22,font).text = "◎";
        var aircraft = Label(rect,"Aircraft route icon",new Vector2(0,10),new Vector2(38,40),29,font);
        aircraft.text = "✈";
        aircraft.color = new Color(1f,.88f,.58f,1f);
        for (int side = -1; side <= 1; side += 2)
            for (int segment = 0; segment < 7; segment++)
            {
                var dash = new GameObject((side < 0 ? "Left" : "Right") + " route dash " + segment,
                    typeof(RectTransform),typeof(UnityEngine.UI.Image));
                dash.transform.SetParent(rect,false);
                var dashRect = (RectTransform)dash.transform;
                dashRect.anchoredPosition = new Vector2(side*(44+segment*13),10);
                dashRect.sizeDelta = new Vector2(8,2);
                var image = dash.GetComponent<UnityEngine.UI.Image>();
                image.color = new Color(.66f,.86f,1f,.83f);
                image.raycastTarget = false;
            }
        cabin.routeText.gameObject.SetActive(false);
        EditorUtility.SetDirty(cabin);
    }

    static void BindExisting(CabinExperienceController cabin,Transform header)
    {
        cabin.routeOriginText = header.Find("Origin code")?.GetComponent<Text>();
        cabin.routeDestinationText = header.Find("Destination code")?.GetComponent<Text>();
        cabin.routeDepartureTimeText = header.Find("Departure time UTC")?.GetComponent<Text>();
        cabin.routeArrivalTimeText = header.Find("Arrival time UTC")?.GetComponent<Text>();
        EditorUtility.SetDirty(cabin);
    }

    static Text Label(Transform parent,string name,Vector2 position,Vector2 size,int sizePt,Font font)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = sizePt;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.88f,.96f,1f,1f);
        text.raycastTarget = false;
        return text;
    }
}
