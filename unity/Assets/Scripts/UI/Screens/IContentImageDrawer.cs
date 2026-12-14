using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Screens
{
    internal interface IContentImageDrawer
    {
        void DrawPicture(Texture2D texture, UIElement ui_picture_shadow);
    }

    internal interface IContentImageToolkitDrawer
    {
        void DrawPicture(Texture2D texture, VisualElement target);
    }
}