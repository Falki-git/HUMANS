using UnityEngine;
using UnityEngine.UIElements;

namespace Kerbalkind
{
    // [UxmlElement] replaces the deprecated UxmlFactory/UxmlTraits pair - see ListPresetControl.
    [UxmlElement]
    public partial class CultureControl : VisualElement
    {
        public static string UssClassName = "culture-control";
        public static string UssCultureName = UssClassName + "__name";
        public static string UssCulturePicture = UssClassName + "__picture";
        public static string UssCulturePictureEmpty = UssClassName + "--empty";

        public Button CulturePictureButton;
        public Label CultureNameLabel;

        [UxmlAttribute]
        public string CultureName
        {
            get => CultureNameLabel.text;
            set => CultureNameLabel.text = value;
        }

        /// <summary>
        /// Mirrors the old "IsEmpty" UXML trait: toggles the placeholder class used when a culture
        /// has no picture.
        /// </summary>
        [UxmlAttribute]
        public bool IsEmpty
        {
            get => CulturePictureButton.ClassListContains(UssCulturePictureEmpty);
            set
            {
                if (value)
                    CulturePictureButton.AddToClassList(UssCulturePictureEmpty);
                else
                    CulturePictureButton.RemoveFromClassList(UssCulturePictureEmpty);
            }
        }

        public CultureControl(string controlName, string cultureName, Texture2D culturePicture) : this()
        {
            name = controlName;
            CultureName = cultureName;
            if (culturePicture != null)
                CulturePictureButton.style.backgroundImage = culturePicture;
            else
                CulturePictureButton.AddToClassList(UssCulturePictureEmpty);
        }

        public CultureControl(string controlName, string cultureName) : this(controlName, cultureName, null)
        { }

        public CultureControl()
        {
            AddToClassList(UssClassName);

            CulturePictureButton = new Button()
            {
                name = "culture-button",
                text = string.Empty
            };
            CulturePictureButton.AddToClassList(UssCulturePicture);
            hierarchy.Add(CulturePictureButton);

            CultureNameLabel = new Label()
            {
                name = "culture-name",
                text = string.Empty
            };
            CultureNameLabel.AddToClassList(UssCultureName);
            hierarchy.Add(CultureNameLabel);
        }
    }
}
