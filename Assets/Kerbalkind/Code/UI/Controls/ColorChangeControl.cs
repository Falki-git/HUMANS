using UnityEngine;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    // [UxmlElement] replaces the deprecated UxmlFactory/UxmlTraits pair - see ListPresetControl.
    [UxmlElement]
    public partial class ColorChangeControl : VisualElement
    {
        public static string UssClassName = "color-change";
        public static string UssNameLabelClassName = UssClassName + "__label";
        public static string UssColorElementClassName = UssClassName + "__color-element";
        public static string UssSlidersClassName = UssClassName + "__sliders";
        public static string UssRedSliderClassName = UssClassName + "__red-slider";
        public static string UssGreenSliderClassName = UssClassName + "__green-slider";
        public static string UssBlueSliderClassName = UssClassName + "__blue-slider";

        public Label NameLabel;
        public VisualElement ColorElement;
        public SliderInt RedSlider;
        public SliderInt GreenSlider;
        public SliderInt BlueSlider;

        [UxmlAttribute]
        public string ControlName
        {
            get => NameLabel.text;
            set => NameLabel.text = value;
        }

        // Deliberately not a [UxmlAttribute]: Unity 6's UXML serialization has no converter for
        // Color32, and the old UxmlTraits didn't expose this either. The three int channels below
        // are the UXML-facing way to set a colour.
        public Color32 ColorValue
        {
            get => ColorElement.style.backgroundColor.value;
            set => ColorElement.style.backgroundColor = (Color)value;
        }

        [UxmlAttribute]
        public int RedValue
        {
            get => (int)RedSlider.value;
            set => RedSlider.SetValueWithoutNotify(value);
        }

        [UxmlAttribute]
        public int GreenValue
        {
            get => (int)GreenSlider.value;
            set => GreenSlider.SetValueWithoutNotify(value);
        }

        [UxmlAttribute]
        public int BlueValue
        {
            get => (int)BlueSlider.value;
            set => BlueSlider.SetValueWithoutNotify(value);
        }

        public void UpdateDisplayValues(Color32 color)
        {
            RedValue = color.r;
            GreenValue = color.g;
            BlueValue = color.b;
            ColorValue = color;
        }

        public ColorChangeControl(string controlName, Color32 color) : this()
        {
            ControlName = controlName;
            ColorValue = color;
            RedValue = color.r;
            GreenValue = color.g;
            BlueValue = color.b;
        }

        public ColorChangeControl(string controlName) : this(controlName, Color.black)
        { }

        public ColorChangeControl()
        {
            AddToClassList(UssClassName);

            NameLabel = new Label()
            {
                name = "color-change-label",
                text = string.Empty
            };
            NameLabel.AddToClassList(UssNameLabelClassName);
            hierarchy.Add(NameLabel);

            ColorElement = new VisualElement()
            {
                name = "color-element"
            };
            ColorElement.AddToClassList(UssColorElementClassName);
            hierarchy.Add(ColorElement);

            RedSlider = new SliderInt()
            {
                name = "red-slider",
                showInputField = true,
                lowValue = 0,
                highValue = 255,
                value = 0
            };
            RedSlider.AddToClassList(UssSlidersClassName);
            RedSlider.AddToClassList(UssRedSliderClassName);
            hierarchy.Add(RedSlider);

            GreenSlider = new SliderInt()
            {
                name = "green-slider",
                showInputField = true,
                lowValue = 0,
                highValue = 255,
                value = 0
            };
            GreenSlider.AddToClassList(UssSlidersClassName);
            GreenSlider.AddToClassList(UssGreenSliderClassName);
            hierarchy.Add(GreenSlider);

            BlueSlider = new SliderInt()
            {
                name = "blue-slider",
                showInputField = true,
                lowValue = 0,
                highValue = 255,
                value = 0
            };
            BlueSlider.AddToClassList(UssSlidersClassName);
            BlueSlider.AddToClassList(UssBlueSliderClassName);
            hierarchy.Add(BlueSlider);
        }
    }
}
