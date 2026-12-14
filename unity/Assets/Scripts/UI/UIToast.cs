using UnityEngine.UIElements;
using Assets.Scripts.UI.Toolkit;

namespace Assets.Scripts.UI
{
    /// <summary>Non-blocking fading toast banner for instant UX feedback (e.g. Ctrl+S save confirmation).</summary>
    public static class UIToast
    {
        public static void Show(string message, float durationSeconds = 1.8f)
        {
            if (string.IsNullOrEmpty(message)) return;

            VisualElement modalLayer = UIDocumentHost.GetModalLayer();
            if (modalLayer == null) return;

            Label toast = new Label(message);
            toast.AddToClassList("valk-toast");
            toast.pickingMode = PickingMode.Ignore;
            modalLayer.Add(toast);

            long delayMs = (long)(durationSeconds * 1000f);
            toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(delayMs);
        }
    }
}
