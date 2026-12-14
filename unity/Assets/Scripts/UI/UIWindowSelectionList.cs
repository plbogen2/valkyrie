using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using System.Collections.Generic;

namespace Assets.Scripts.UI
{
    public class UIWindowSelectionList
    {
        protected string _title = "";
        protected UnityEngine.Events.UnityAction<string> _call;
        protected bool _showSortButtons = true;

        protected SortedList<string, SelectionItem> alwaysOnTopItems = new SortedList<string, SelectionItem>();
        protected SortedList<int, SelectionItem> items = new SortedList<int, SelectionItem>();
        protected SortedList<string, SelectionItem> alphaItems = new SortedList<string, SelectionItem>();

        static protected bool alphaSort = false;
        static protected bool reverseSort = false;
        protected bool callAfterCancel = true;
        protected string filterText = "";

        public UIWindowSelectionList(UnityEngine.Events.UnityAction<string> call, string title = "", bool callAfterCancel = false, bool showSortButtons = true)
        {
            _title = title;
            _call = call;
            this.callAfterCancel = callAfterCancel;
            _showSortButtons = showSortButtons;
        }

        public UIWindowSelectionList(UnityEngine.Events.UnityAction<string> call, StringKey title, bool callAfterCancel = false, bool showSortButtons = true)
            : this(call, title.Translate(), callAfterCancel, showSortButtons)
        {
        }
        public void AddItem(StringKey stringKey)
        {
            AddItem(new SelectionItem(stringKey.Translate(), stringKey.key));
        }

        public void AddItem(StringKey stringKey, Color color)
        {
            AddItem(new SelectionItem(stringKey.Translate(), stringKey.key, color));
        }

        public void AddItem(string item, bool alwaysOnTop = false)
        {
            AddItem(new SelectionItem(item, item, alwaysOnTop));
        }

        public void AddItem(string item, Color color)
        {
            AddItem(new SelectionItem(item, item, color));
        }

        public void AddItem(string display, string key, bool alwaysOnTop = false)
        {
            AddItem(new SelectionItem(display, key, alwaysOnTop));
        }

        public void AddItem(string display, string key, Color color)
        {
            AddItem(new SelectionItem(display, key, color));
        }

        virtual public void AddItem(SelectionItem item)
        {
            if (item.AlwaysOnTop)
            {
                alwaysOnTopItems.Add(item.GetDisplay(), item);
                return;
            }
            items.Add(items.Count, item);
            string key = item.GetDisplay();
            int duplicateIndex = 0;
            while (alphaItems.ContainsKey(key))
            {
                key = item.GetDisplay() + "_" + duplicateIndex++;
            }
            alphaItems.Add(key, item);
        }

        virtual public void Draw()
        {
            Update();
        }

        virtual public void Update()
        {
            Destroyer.Dialog();

            VisualElement root = UIDocumentHost.MountScreen("UI/SelectionList");
            if (root == null) return;

            Label titleLabel = root.Q<Label>("title-label");
            if (titleLabel != null)
            {
                titleLabel.text = string.IsNullOrEmpty(_title) ? "" : _title;
                titleLabel.style.display = string.IsNullOrEmpty(_title) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            VisualElement sortBar = root.Q<VisualElement>("sort-bar");
            Button sortIdBtn = root.Q<Button>("sort-id-btn");
            Button sortAlphaBtn = root.Q<Button>("sort-alpha-btn");
            if (sortBar != null)
            {
                sortBar.style.display = _showSortButtons ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (_showSortButtons && sortIdBtn != null && sortAlphaBtn != null)
            {
                sortIdBtn.text = alphaSort ? "ID" : (reverseSort ? "ID ↓" : "ID ↑");
                sortIdBtn.EnableInClassList("valk-sort-btn--active", !alphaSort);
                sortIdBtn.clicked += SortNumerical;

                sortAlphaBtn.text = alphaSort ? (reverseSort ? "Z-A" : "A-Z") : "A-Z";
                sortAlphaBtn.EnableInClassList("valk-sort-btn--active", alphaSort);
                sortAlphaBtn.clicked += SortAlpha;
            }

            TextField searchField = root.Q<TextField>("search-field");
            if (searchField != null)
            {
                bool showSearch = items.Count > 6;
                searchField.style.display = showSearch ? DisplayStyle.Flex : DisplayStyle.None;
                if (showSearch)
                {
                    searchField.SetValueWithoutNotify(filterText);
                    searchField.RegisterValueChangedCallback(evt =>
                    {
                        filterText = evt.newValue ?? "";
                        PopulateListRows(root.Q<ScrollView>("items-scroll"));
                    });
                }
            }

            PopulateListRows(root.Q<ScrollView>("items-scroll"));

            Button cancelBtn = root.Q<Button>("cancel-btn");
            if (cancelBtn != null)
            {
                cancelBtn.text = CommonStringKeys.CANCEL.Translate();
                cancelBtn.clicked += () =>
                {
                    Destroyer.Dialog();
                    if (callAfterCancel)
                    {
                        _call(null);
                    }
                };
            }
        }

        private void PopulateListRows(ScrollView scrollView)
        {
            if (scrollView == null) return;
            scrollView.Clear();

            List<SelectionItem> toDisplay = new List<SelectionItem>(items.Values);
            if (alphaSort)
            {
                toDisplay = new List<SelectionItem>(alphaItems.Values);
            }
            if (reverseSort)
            {
                toDisplay.Reverse();
            }

            toDisplay.InsertRange(0, alwaysOnTopItems.Values);
            if (!string.IsNullOrEmpty(filterText))
            {
                string f = filterText.Trim();
                toDisplay = toDisplay.FindAll(it =>
                    it.AlwaysOnTop ||
                    it.GetDisplay().IndexOf(f, System.StringComparison.OrdinalIgnoreCase) >= 0);
            }

            int lineNum = 0;
            foreach (SelectionItem item in toDisplay)
            {
                string key = item.GetKey();
                Button rowBtn = new Button();
                rowBtn.AddToClassList("valk-list-row");
                if (lineNum % 2 == 1)
                {
                    rowBtn.AddToClassList("valk-list-row--alt");
                }
                rowBtn.text = item.GetDisplay();

                Color itemCol = item.GetColor();
                if (itemCol != Color.white)
                {
                    rowBtn.style.backgroundColor = new StyleColor(new Color(itemCol.r * 0.28f, itemCol.g * 0.28f, itemCol.b * 0.28f, 0.95f));
                    rowBtn.style.color = new StyleColor(itemCol);
                }

                if (key != null)
                {
                    rowBtn.clicked += () => SelectItem(key);
                }
                else
                {
                    rowBtn.SetEnabled(false);
                }

                scrollView.Add(rowBtn);
                lineNum++;
            }
        }

        protected void SortNumerical()
        {
            if (!alphaSort)
            {
                reverseSort = !reverseSort;
            }
            alphaSort = false;
            Update();
        }

        protected void SortAlpha()
        {
            if (alphaSort)
            {
                reverseSort = !reverseSort;
            }
            alphaSort = true;
            Update();
        }

        protected void SelectItem(string key)
        {
            Destroyer.Dialog();
            _call(key);
        }

        public class SelectionItem
        {
            string _display = "";
            string _key = "";
            Color _color = Color.white;

            public bool AlwaysOnTop { get; protected set; }

            public SelectionItem(string display, string key, bool alwaysOnTop = false)
            {
                _key = key;
                _display = display;
                AlwaysOnTop = alwaysOnTop;
            }

            public SelectionItem(string display, string key, Color color)
            {
                _key = key;
                _display = display;
                _color = color;
            }

            public string GetKey()
            {
                return _key;
            }

            public string GetDisplay()
            {
                return _display;
            }

            public void SetColor(Color color)
            {
                _color = color;
            }

            public Color GetColor()
            {
                return _color;
            }

        }
    }
}
