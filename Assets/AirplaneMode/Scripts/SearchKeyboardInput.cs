using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace AirplaneMode.UI
{
    /// <summary>Uses TMP's native system-keyboard lifecycle, including the platform IME.
    /// Never opens a second TouchScreenKeyboard or clears text on application focus loss.</summary>
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class SearchKeyboardInput : MonoBehaviour, IPointerClickHandler
    {
        TMP_InputField field;
        public TMP_InputField Field => field!=null?field:(field=GetComponent<TMP_InputField>());
        void Awake()=>Configure();
        public void Configure()
        {
            var input=Field;
            input.contentType=TMP_InputField.ContentType.Standard;
            input.inputType=TMP_InputField.InputType.Standard;
            input.characterValidation=TMP_InputField.CharacterValidation.None;
            input.keyboardType=TouchScreenKeyboardType.Default;
            input.shouldHideSoftKeyboard=false;
            input.shouldHideMobileInput=false;
            input.lineType=TMP_InputField.LineType.SingleLine;
            input.onValidateInput=null;
        }
        public void OnPointerClick(PointerEventData eventData)=>Open();
        public void Open()
        {
            if(!isActiveAndEnabled||!Field.interactable||Field.readOnly)return;
            Configure();
            if(EventSystem.current!=null && EventSystem.current.currentSelectedGameObject!=gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
            Field.ActivateInputField();
            // TMP opens and polls the platform keyboard itself. Editor uses the desktop IME.
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallAtStartup()
        {
            SceneManager.sceneLoaded-=OnSceneLoaded;
            SceneManager.sceneLoaded+=OnSceneLoaded;
            Install();
        }
        static void OnSceneLoaded(Scene scene,LoadSceneMode mode)=>Install();
        public static int Install()
        {
            int count=0;
            foreach(var input in Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(input.name.IndexOf("search",System.StringComparison.OrdinalIgnoreCase)<0)continue;
                var bridge=input.GetComponent<SearchKeyboardInput>();
                if(bridge==null)bridge=input.gameObject.AddComponent<SearchKeyboardInput>();
                bridge.Configure();
                var box=input.GetComponent<BoxCollider>();
                if(box==null)
                {
                    box=input.gameObject.AddComponent<BoxCollider>();
                    var rect=(RectTransform)input.transform;
                    box.size=new Vector3(rect.rect.width,rect.rect.height,8);
                }
                var canvas=input.GetComponentInParent<Canvas>(true);
                if(canvas!=null && canvas.renderMode==RenderMode.WorldSpace)
                {
                    if(canvas.worldCamera==null)canvas.worldCamera=Camera.main;
                    if(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>()==null)
                        canvas.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
                }
                var press=input.GetComponent<AirplaneMode.Home.HandPressTarget>();
                if(press==null)press=input.gameObject.AddComponent<AirplaneMode.Home.HandPressTarget>();
                press.searchInput=bridge;
                count++;
            }
            return count;
        }
    }
}
