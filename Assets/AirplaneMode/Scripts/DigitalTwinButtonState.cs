using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AirplaneMode.UI
{
    /// <summary>Visual state layer for a glass button. Existing Button callbacks remain untouched.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class DigitalTwinButtonState : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Tooltip("Separate border halo behind the button; assigned by the scene builder.")]
        private Image halo;
        [SerializeField, Tooltip("Idle border glow.")][Range(0, 1)] private float idleGlow = .16f;
        [SerializeField, Tooltip("Hover border glow.")][Range(0, 1)] private float hoverGlow = .53f;
        [SerializeField, Tooltip("Selected border glow.")][Range(0, 1)] private float selectedGlow = .9f;
        [SerializeField, Tooltip("State blend speed in reciprocal seconds.")][Range(1, 30)] private float blendSpeed = 12f;
        private Button button;
        private bool hovered, focused, pressed;
        private float glow;

        public void SetHalo(Image value) => halo = value;
        void Awake() => button = GetComponent<Button>();
        void Update()
        {
            if (halo == null || button == null) return;
            // Existing selection controllers tint normalColor to mark the current route, tab or option.
            Color chosenTint = button.colors.normalColor;
            bool chosen = chosenTint.b > chosenTint.r + .08f && chosenTint.b > chosenTint.g + .025f;
            float target = !button.interactable ? 0f : pressed ? 1f : chosen || focused ? selectedGlow : hovered ? hoverGlow : idleGlow;
            glow = Mathf.MoveTowards(glow, target, Time.unscaledDeltaTime * blendSpeed);
            Color color = new Color(.20f + .13f * glow, .64f + .24f * glow, 1f, glow * .72f);
            if (!button.interactable) color = new Color(.3f, .39f, .48f, .12f);
            halo.color = color;
        }
        public void OnPointerEnter(PointerEventData _) => hovered = true;
        public void OnPointerExit(PointerEventData _) => hovered = false;
        public void OnSelect(BaseEventData _) => focused = true;
        public void OnDeselect(BaseEventData _) => focused = false;
        public void OnPointerDown(PointerEventData _) => pressed = true;
        public void OnPointerUp(PointerEventData _) => pressed = false;
    }
}
