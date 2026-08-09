using UnityEngine.UIElements;

namespace Kerbalkind
{
    // [UxmlElement] replaces the UxmlFactory/UxmlTraits pair this used to carry: both are deprecated
    // in Unity 6 and slated for removal. It requires the class to be partial (the source generator
    // emits the UxmlSerializedData half).
    [UxmlElement]
    public partial class ListPresetControl : VisualElement
    {
        // These are the classes that you reference on your .uss file.
        public static string UssClassName = "list-preset";
        public static string UssPresetTypeClassName = UssClassName + "__type";
        public static string UssButtonsClassName = UssClassName + "__buttons";
        public static string UssPrevButtonClassName = UssClassName + "__prev-button";
        public static string UssNextButtonClassName = UssClassName + "__next-button";
        public static string UssValueClassName = UssClassName + "__value";
        public static string UssNavigationButtons = "navigation-buttons";

        public Label PresetTypeLabel;
        public Button PrevButton;
        public Button NextButton;
        public Label ValueLabel;

        [UxmlAttribute]
        public string Type
        {
            get => PresetTypeLabel.text;
            set
            {
                if (Type != value)
                    PresetTypeLabel.text = value;
            }
        }

        [UxmlAttribute]
        public string Value
        {
            get => ValueLabel.text;
            set => ValueLabel.text = value;
        }

        public void UpdateDisplayValues(string typeText, string valueText)
        {
            Type = typeText;
            Value = valueText;
        }

        public void UpdateDisplayValues(string value)
        {
            Value = value;
        }

        public ListPresetControl(string controlName, string typeText, string valueText) : this()
        {
            name = controlName;
            Type = typeText;
            Value = valueText;
        }

        public ListPresetControl(string controlName, string typeText) : this(controlName, typeText, string.Empty)
        { }

        public ListPresetControl()
        {
            AddToClassList(UssClassName);

            PresetTypeLabel = new Label()
            {
                name = "preset-name",
                text = string.Empty
            };
            PresetTypeLabel.AddToClassList(UssPresetTypeClassName);
            hierarchy.Add(PresetTypeLabel);

            PrevButton = new Button()
            {
                name = "preset-prev",
                text = "◀"
            };
            PrevButton.AddToClassList(UssButtonsClassName);
            PrevButton.AddToClassList(UssPrevButtonClassName);
            PrevButton.AddToClassList(UssNavigationButtons);
            hierarchy.Add(PrevButton);

            ValueLabel = new Label()
            {
                name = "preset-value",
                text = string.Empty
            };
            ValueLabel.AddToClassList(UssValueClassName);
            hierarchy.Add(ValueLabel);

            NextButton = new Button()
            {
                name = "preset-next",
                text = "▶"
            };
            NextButton.AddToClassList(UssButtonsClassName);
            NextButton.AddToClassList(UssNextButtonClassName);
            NextButton.AddToClassList(UssNavigationButtons);
            hierarchy.Add(NextButton);
        }
    }
}
