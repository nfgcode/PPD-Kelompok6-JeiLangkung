using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JeiLangkung.Pixel
{
    /// <summary>Tombol menu bergaya layar retro: kursor "&gt;" dan latar lebih terang menandai fokus keyboard atau mouse.</summary>
    public sealed class PixelButton : Button
    {
        private TMP_Text label;
        private Image background;
        private string caption;
        private float baseSize;
        /// <summary>
        /// Gaya tombol menu Figma: bidang abu tua dengan "&gt;" selalu tampil; tombol yang dipilih lebih terang dan tulisannya
        /// lebih besar.
        /// </summary>
        public bool FigmaStyle { get; set; }

        public void Setup(TMP_Text text, Image image, string value)
        {
            label = text;
            background = image;
            transition = Transition.None;
            SetCaption(value);
        }

        public void SetCaption(string value)
        {
            caption = value;
            DoStateTransition(currentSelectionState, true);
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable()) Select();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (label == null || background == null) return;
            bool focused = state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed;
            if (FigmaStyle)
            {
                if (baseSize <= 0) baseSize = label.fontSize;
                label.text = "> " + caption;
                label.fontSize = focused ? baseSize * 1.35f : baseSize;
                label.color = state == SelectionState.Disabled ? PixelPalette.Dark : Color.white;
                background.color = state == SelectionState.Pressed ? new Color32(80, 80, 80, 255) : focused ? new Color32(58, 58, 58, 255) : new Color32(44, 44, 44, 255);
                return;
            }
            label.text = (focused ? "> " : "  ") + caption;
            label.color = state == SelectionState.Disabled ? PixelPalette.Dark : state == SelectionState.Pressed ? PixelPalette.Black : PixelPalette.White;
            background.color = state == SelectionState.Pressed ? PixelPalette.Light : focused ? PixelPalette.Dark : PixelPalette.Black;
        }
    }
}
