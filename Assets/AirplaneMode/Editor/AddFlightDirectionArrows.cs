using AirplaneMode.Flights;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adds a separate arrow between existing flight endpoints without rewriting tuned fields.</summary>
public static class AddFlightDirectionArrows
{
    public static string All()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first");
        var scene=EditorSceneManager.GetActiveScene();
        int added=0;
        foreach(var view in Object.FindObjectsByType<FlightInfoView>(FindObjectsInactive.Include))
        {
            if(view.origin==null||view.destination==null)continue;
            var existing=view.transform.Find("Direction arrow · origin to destination");
            var arrow=existing!=null?existing.GetComponent<Text>():null;
            if(arrow==null)
            {
                var go=new GameObject("Direction arrow · origin to destination",typeof(RectTransform),typeof(Text));
                go.transform.SetParent(view.transform,false);
                arrow=go.GetComponent<Text>();
                added++;
            }
            var rect=arrow.rectTransform;
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(28,30);
            rect.anchoredPosition=(view.origin.rectTransform.anchoredPosition+
                view.destination.rectTransform.anchoredPosition)*.5f;
            arrow.font=view.origin.font;
            arrow.fontSize=Mathf.Max(18,view.origin.fontSize+2);
            arrow.fontStyle=FontStyle.Bold;
            arrow.text="→";
            arrow.alignment=TextAnchor.MiddleCenter;
            arrow.color=new Color(.45f,.84f,1f,1f);
            arrow.raycastTarget=false;
            arrow.transform.SetAsLastSibling();
            view.directionArrow=arrow;
            EditorUtility.SetDirty(view);
        }
        EditorSceneManager.SaveScene(scene);
        return $"scene={scene.path}, arrowsAdded={added}";
    }
}
