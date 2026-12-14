using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI.Toolkit
{
    /// <summary>
    /// Hosts the root Unity UI Toolkit UIDocument alongside legacy UICanvas during migration.
    /// Manages screen and modal layers plus theme/accessibility classes.
    /// </summary>
    public static class UIDocumentHost
    {
        private static GameObject hostGo;
        private static UIDocument uiDocument;
        private static PanelSettings runtimePanelSettings;
        private static StyleSheet themeSheet;
        private static VisualElement hudLayer;
        private static VisualElement screenLayer;
        private static VisualElement modalLayer;
        private static VisualElement logsLayer;

        public static bool IsInitialized => uiDocument != null && uiDocument.rootVisualElement != null;

        public static VisualElement MountScreen(string uxmlResourcePath)
        {
            EnsureInitialized();
            ClearScreens();

            VisualTreeAsset asset = Resources.Load<VisualTreeAsset>(uxmlResourcePath);
            if (asset == null)
            {
                ValkyrieTools.ValkyrieDebug.Log("Warning: UI Toolkit UXML not found at Resources/" + uxmlResourcePath);
                return null;
            }

            TemplateContainer instance = asset.Instantiate();
            instance.style.flexGrow = 1f;
            instance.style.width = Length.Percent(100);
            instance.style.height = Length.Percent(100);
            instance.style.position = Position.Absolute;
            instance.style.left = 0;
            instance.style.top = 0;
            instance.style.right = 0;
            instance.style.bottom = 0;

            ApplyThemeClasses(instance);
            screenLayer.Add(instance);
            return instance;
        }

        public static VisualElement MountModal(string uxmlResourcePath)
        {
            EnsureInitialized();
            VisualTreeAsset asset = Resources.Load<VisualTreeAsset>(uxmlResourcePath);
            if (asset == null)
            {
                ValkyrieTools.ValkyrieDebug.Log("Warning: UI Toolkit UXML not found at Resources/" + uxmlResourcePath);
                return null;
            }

            TemplateContainer instance = asset.Instantiate();
            instance.style.flexGrow = 1f;
            instance.style.width = Length.Percent(100);
            instance.style.height = Length.Percent(100);
            instance.style.position = Position.Absolute;
            instance.style.left = 0;
            instance.style.top = 0;
            instance.style.right = 0;
            instance.style.bottom = 0;

            ApplyThemeClasses(instance);
            modalLayer.Add(instance);
            return instance;
        }

        public static void ClearHud()
        {
            hudLayer?.Clear();
        }

        public static VisualElement GetHudLayer()
        {
            EnsureInitialized();
            return hudLayer;
        }

        public static void ClearLogs()
        {
            logsLayer?.Clear();
        }

        public static VisualElement GetLogsLayer()
        {
            EnsureInitialized();
            return logsLayer;
        }

        public static void ClearScreens()
        {
            screenLayer?.Clear();
            modalLayer?.Clear();
        }

        public static void ClearModals()
        {
            modalLayer?.Clear();
        }

        public static VisualElement GetModalLayer()
        {
            EnsureInitialized();
            return modalLayer;
        }

        public static void ApplyThemeClasses(VisualElement root)
        {
            if (root == null) return;
            Game game = Game.Get();
            bool isDescent = game != null && game.gameType is D2EGameType;

            root.EnableInClassList("theme-mom", !isDescent);
            root.EnableInClassList("theme-descent", isDescent);
            root.EnableInClassList("high-contrast", UIScaler.highContrast);

            root.RemoveFromClassList("scale-compact");
            root.RemoveFromClassList("scale-default");
            root.RemoveFromClassList("scale-large");
            if (UIScaler.textScale < 0.95f) root.AddToClassList("scale-compact");
            else if (UIScaler.textScale > 1.05f) root.AddToClassList("scale-large");
            else root.AddToClassList("scale-default");
        }

        private static void EnsureInitialized()
        {
            if (hostGo == null)
            {
                hostGo = new GameObject("UIDocumentHost");
                Object.DontDestroyOnLoad(hostGo);
            }

            if (uiDocument == null)
            {
                uiDocument = hostGo.GetComponent<UIDocument>() ?? hostGo.AddComponent<UIDocument>();
                uiDocument.sortingOrder = 100;
            }

            if (runtimePanelSettings == null)
            {
                runtimePanelSettings = Resources.Load<PanelSettings>("UI/ValkyriePanelSettings");
                if (runtimePanelSettings == null)
                {
                    runtimePanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                    runtimePanelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                    runtimePanelSettings.referenceResolution = new Vector2Int(1920, 1080);
                    runtimePanelSettings.match = 0.5f;
                }
            }

            if (uiDocument.panelSettings == null)
            {
                uiDocument.panelSettings = runtimePanelSettings;
            }

            if (themeSheet == null)
            {
                themeSheet = Resources.Load<StyleSheet>("UI/ValkyrieTheme");
            }

            VisualElement root = uiDocument.rootVisualElement;
            if (root != null)
            {
                root.style.position = Position.Absolute;
                root.style.left = 0;
                root.style.top = 0;
                root.style.right = 0;
                root.style.bottom = 0;
                if (themeSheet != null && !root.styleSheets.Contains(themeSheet))
                {
                    root.styleSheets.Add(themeSheet);
                }

                if (screenLayer == null || screenLayer.parent != root)
                {
                    root.Clear();
                    hudLayer = CreateFullLayer("valk-hud-layer");
                    screenLayer = CreateFullLayer("valk-screen-layer");
                    modalLayer = CreateFullLayer("valk-modal-layer");
                    logsLayer = CreateFullLayer("valk-logs-layer");

                    root.Add(hudLayer);
                    root.Add(screenLayer);
                    root.Add(modalLayer);
                    root.Add(logsLayer);
                }
            }
        }

        private static VisualElement CreateFullLayer(string layerName)
        {
            VisualElement layer = new VisualElement { name = layerName };
            layer.pickingMode = PickingMode.Ignore;
            layer.style.position = Position.Absolute;
            layer.style.left = 0;
            layer.style.top = 0;
            layer.style.right = 0;
            layer.style.bottom = 0;
            return layer;
        }
    }
}
