using System;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Content;
using Assets.Scripts.UI.Toolkit;
using System.Collections.Generic;
using System.Linq;

namespace Assets.Scripts.UI
{
    public class UIWindowSelectionListTraits : UIWindowSelectionList
    {
        protected List<TraitGroup> traitGroups = new List<TraitGroup>();

        protected List<SelectionItemTraits> allItems = new List<SelectionItemTraits>();
        protected SortedList<string, SelectionItemTraits> alwaysOnTopTraitItems = new SortedList<string, SelectionItemTraits>();
        protected SortedList<int, SelectionItemTraits> traitItems = new SortedList<int, SelectionItemTraits>();
        protected SortedList<string, SelectionItemTraits> alphaTraitItems = new SortedList<string, SelectionItemTraits>();

        protected Dictionary<string, List<string>> initialExclusions = new Dictionary<string, List<string>>();

        protected float scrollPos = 0;

        protected ScrollView traitScrollView;
        protected ScrollView itemScrollView;

        string val_base_translated = null;
        string val_source_translated = null;
        string val_traits_translated = null;
        string val_type_translated = null;

        protected UIElementSearchBox searchUI;
        protected string searchString = "";

        private static readonly Color DISABLED_TRAIT_COLOR = new Color(0.18f, 0.06f, 0.08f, 0.92f);
        private static readonly Color SELECTED_TRAIT_COLOR = new Color(0.12f, 0.17f, 0.26f, 0.96f);
        private static readonly Color NOT_SELECTED_TRAIT_COLOR = new Color(0.06f, 0.08f, 0.12f, 0.88f);

        public UIWindowSelectionListTraits(UnityEngine.Events.UnityAction<string> call, string title = "", bool callAfterCancel = false) : base(call, title, callAfterCancel)
        {
            val_base_translated = CommonStringKeys.BASE.Translate();
            val_source_translated = CommonStringKeys.SOURCE.Translate();
            val_traits_translated = CommonStringKeys.TRAITS.Translate();
            val_type_translated = CommonStringKeys.TYPE.Translate();
        }

        public UIWindowSelectionListTraits(UnityEngine.Events.UnityAction<string> call, StringKey title, bool callAfterCancel = false) : base(call, title, callAfterCancel)
        {
            val_base_translated = CommonStringKeys.BASE.Translate();
            val_source_translated = CommonStringKeys.SOURCE.Translate();
            val_traits_translated = CommonStringKeys.TRAITS.Translate();
            val_type_translated = CommonStringKeys.TYPE.Translate();
        }


        override public void Draw()
        {
            foreach (SelectionItemTraits item in allItems)
            {
                var itemTraits = item.GetTraits();
                foreach (string category in itemTraits.Keys)
                {
                    bool found = false;
                    foreach (TraitGroup tg in traitGroups)
                    {
                        var traitGroupName = tg.GetName();
                        if (traitGroupName.Equals(category))
                        {
                            found = true;
                            string key = item.GetKey();
                            tg.AddTraits(item);
                        }
                    }

                    if (!found)
                    {
                        TraitGroup tg = new TraitGroup(category);
                        tg.AddTraits(item);
                        traitGroups.Add(tg);
                    }
                }
            }

            foreach (SelectionItemTraits item in allItems)
            {
                foreach (TraitGroup tg in traitGroups)
                {
                    tg.AddItem(item);
                }
            }

            foreach (var exclusion in initialExclusions)
            {
                foreach (string item in exclusion.Value)
                {
                    ExcludeTrait(exclusion.Key, item);
                }
            }

            Update();
        }

        override public void Update()
        {
            if (traitScrollView != null)
            {
                scrollPos = traitScrollView.scrollOffset.y;
            }
            else
            {
                scrollPos = 0f;
            }

            Destroyer.Dialog();
            VisualElement root = UIDocumentHost.MountScreen("UI/SelectionListTraits");
            if (root == null) return;

            Label titleLabel = root.Q<Label>("title-label");
            if (titleLabel != null)
            {
                titleLabel.text = string.IsNullOrEmpty(_title) ? "" : _title;
                titleLabel.style.display = string.IsNullOrEmpty(_title) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            TextField searchField = root.Q<TextField>("search-field");
            if (searchField != null)
            {
                searchField.SetValueWithoutNotify(searchString);
                searchField.RegisterValueChangedCallback(evt =>
                {
                    searchString = evt.newValue ?? "";
                    if (itemScrollView != null)
                    {
                        DrawItemList(itemScrollView);
                    }
                });
            }

            Button sortIdBtn = root.Q<Button>("sort-id-btn");
            Button sortAlphaBtn = root.Q<Button>("sort-alpha-btn");
            if (sortIdBtn != null && sortAlphaBtn != null)
            {
                sortIdBtn.text = alphaSort ? "ID" : (reverseSort ? "ID ↓" : "ID ↑");
                sortIdBtn.EnableInClassList("valk-sort-btn--active", !alphaSort);
                sortIdBtn.clicked += SortNumerical;

                sortAlphaBtn.text = alphaSort ? (reverseSort ? "Z-A" : "A-Z") : "A-Z";
                sortAlphaBtn.EnableInClassList("valk-sort-btn--active", alphaSort);
                sortAlphaBtn.clicked += SortAlpha;
            }

            traitScrollView = root.Q<ScrollView>("traits-scroll");
            itemScrollView = root.Q<ScrollView>("items-scroll");

            PopulateTraitList(traitScrollView);
            if (traitScrollView != null && scrollPos > 0f)
            {
                traitScrollView.schedule.Execute(() => traitScrollView.scrollOffset = new Vector2(0f, scrollPos));
            }

            if (itemScrollView != null)
            {
                DrawItemList(itemScrollView);
            }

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

        private void PopulateTraitList(ScrollView container)
        {
            if (container == null) return;
            container.Clear();

            foreach (TraitGroup tg in traitGroups)
            {
                Label hdr = new Label(tg.GetName());
                hdr.AddToClassList("valk-trait-group-hdr");
                container.Add(hdr);

                foreach (string s in tg.traits.Keys)
                {
                    TraitGroup tmpGroup = tg;
                    string tmpTrait = s;

                    VisualElement row = new VisualElement();
                    row.AddToClassList("valk-trait-row");

                    Button traitBtn = new Button();
                    traitBtn.AddToClassList("valk-trait-btn");
                    traitBtn.text = s;

                    var isExcluded = tg.traits[s].excluded;
                    var isSelected = tg.traits[s].selected;
                    if (isSelected)
                    {
                        traitBtn.style.backgroundColor = new StyleColor(SELECTED_TRAIT_COLOR);
                        traitBtn.clicked += () => ToggleTraitSelectState(tmpGroup, tmpTrait);
                    }
                    else if (isExcluded)
                    {
                        traitBtn.style.backgroundColor = new StyleColor(DISABLED_TRAIT_COLOR);
                        traitBtn.clicked += () => ToggleTraitSelectState(tmpGroup, tmpTrait);
                        traitBtn.text = "<s>" + s + "</s>";
                    }
                    else
                    {
                        int itemCount = 0;
                        foreach (SelectionItemTraits item in tg.traits[s].items)
                        {
                            if (traitGroups.All(g => g.ActiveItem(item)))
                            {
                                itemCount++;
                            }
                        }

                        if (itemCount <= 0)
                        {
                            traitBtn.style.backgroundColor = new StyleColor(DISABLED_TRAIT_COLOR);
                            traitBtn.SetEnabled(false);
                        }
                        else
                        {
                            traitBtn.clicked += () => ToggleTraitSelectState(tmpGroup, tmpTrait);
                            traitBtn.style.backgroundColor = new StyleColor(tg.NoneSelected() ? SELECTED_TRAIT_COLOR : NOT_SELECTED_TRAIT_COLOR);
                        }
                    }

                    Button excludeBtn = new Button();
                    excludeBtn.AddToClassList("valk-trait-exclude-btn");
                    excludeBtn.text = "×";
                    excludeBtn.clicked += () => ExcludeTrait(tmpGroup, tmpTrait, true);

                    row.Add(traitBtn);
                    row.Add(excludeBtn);
                    container.Add(row);
                }
            }
        }

        protected virtual void DrawItemList(ScrollView itemScrollView)
        {
            itemScrollView.Clear();
            itemScrollView.contentContainer.style.flexDirection = FlexDirection.Column;
            itemScrollView.contentContainer.style.flexWrap = Wrap.NoWrap;

            List<SelectionItemTraits> toDisplay = new List<SelectionItemTraits>(traitItems.Values);
            if (alphaSort)
            {
                toDisplay = new List<SelectionItemTraits>(alphaTraitItems.Values);
            }
            if (reverseSort)
            {
                toDisplay.Reverse();
            }

            toDisplay.InsertRange(0, alwaysOnTopTraitItems.Values);

            foreach (SelectionItemTraits item in toDisplay)
            {
                bool display = true;
                foreach (TraitGroup tg in traitGroups)
                {
                    display &= tg.ActiveItem(item);
                }

                if (!display) continue;

                DrawItem(item, itemScrollView);
            }
        }

        protected virtual void DrawItem(SelectionItemTraits item, VisualElement container)
        {
            string key = item.GetKey();
            if (!string.IsNullOrEmpty(searchString))
            {
                if (key == null || key.IndexOf(searchString, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }
            }

            Button rowBtn = new Button();
            rowBtn.AddToClassList("valk-list-row");
            rowBtn.text = item.GetDisplay();
            if (alphaSort)
            {
                rowBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
            }

            Color rowColor = item.GetColor();
            if (rowColor == Color.white)
            {
                rowColor = new Color(0.075f, 0.095f, 0.14f, 0.95f);
            }
            float luma = rowColor.r * 0.299f + rowColor.g * 0.587f + rowColor.b * 0.114f;
            Color textColor = luma > 0.55f ? Color.black : new Color(0.90f, 0.94f, 0.98f);
            rowBtn.style.backgroundColor = new StyleColor(rowColor);
            rowBtn.style.color = new StyleColor(textColor);

            if (key != null)
            {
                rowBtn.clicked += () => SelectItem(key);
            }
            else
            {
                rowBtn.SetEnabled(false);
            }

            container.Add(rowBtn);
        }

        protected void ToggleTraitSelectState(TraitGroup group, string trait)
        {
            if (!group.traits.ContainsKey(trait)) return;

            group.traits[trait].selected = !group.traits[trait].selected;
            group.traits[trait].excluded = false;
            Update();
        }

        protected void ExcludeTrait(TraitGroup group, string trait, bool update)
        {
            if (!group.traits.ContainsKey(trait)) return;

            group.traits[trait].excluded = !group.traits[trait].excluded;
            group.traits[trait].selected = false;
            if(update)
                Update();
        }

        public void AddItem(StringKey stringKey, Dictionary<string, IEnumerable<string>> traits)
        {
            AddItem(new SelectionItemTraits(stringKey.Translate(), stringKey.key, traits));
        }

        public void AddItem(StringKey stringKey, Dictionary<string, IEnumerable<string>> traits, Color color)
        {
            AddItem(new SelectionItemTraits(stringKey.Translate(), stringKey.key, traits), color);
        }

        public void AddItem(string item, Dictionary<string, IEnumerable<string>> traits)
        {
            AddItem(new SelectionItemTraits(item, item, traits));
        }

        public void AddItem(string item, Dictionary<string, IEnumerable<string>> traits, Color color)
        {
            AddItem(new SelectionItemTraits(item, item, traits), color);
        }

        public void AddItem(string display, string key, Dictionary<string, IEnumerable<string>> traits, bool alwaysOnTop = false)
        {
            AddItem(new SelectionItemTraits(display, key, traits, alwaysOnTop));
        }

        public void AddItem(string display, string key, Dictionary<string, IEnumerable<string>> traits, Color color)
        {
            AddItem(new SelectionItemTraits(display, key, traits), color);
        }

        public void AddItem(QuestData.QuestComponent qc)
        {
            Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();

            traits.Add(val_type_translated, new string[] { new StringKey("val", qc.typeDynamic.ToUpper()).Translate() });
            traits.Add(val_source_translated, new string[] { qc.source });

            AddItem(new SelectionItemTraits(qc.sectionName, qc.sectionName, traits));
        }

        public void AddItem(GenericData component)
        {
            AddItem(CreateItem(component));
        }

        public void AddItem(GenericData component, Color color)
        {
            AddItem(CreateItem(component), color);
        }

        override public void AddItem(SelectionItem item)
        {
            if (item is SelectionItemTraits traitItem)
            {
                AddTraitItem(traitItem);
            }
            else
            {
                AddTraitItem(new SelectionItemTraits(item));
            }
        }

        private void AddTraitItem(SelectionItemTraits traitItem)
        {
            allItems.Add(traitItem);
            if (traitItem.AlwaysOnTop)
            {
                alwaysOnTopTraitItems.Add(traitItem.GetDisplay(), traitItem);
                return;
            }
            
            string key = traitItem.GetDisplay();
            int duplicateIndex = 0;
            while (alphaTraitItems.ContainsKey(key))
            {
                key = traitItem.GetDisplay() + "_" + duplicateIndex++;
            }

            traitItems.Add(traitItems.Count, traitItem);
            alphaTraitItems.Add(key, traitItem);
        }

        protected void AddItem(SelectionItem item, Color color)
        {
            item.SetColor(color);
            AddItem(item);
        }

        protected SelectionItemTraits CreateItem(GenericData component)
        {
            Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();

            List<string> sets = new List<string>();
            foreach (string s in component.sets)
            {
                if (s.Length == 0)
                {
                    sets.Add(val_base_translated);
                }
                else
                {
                    sets.Add(new StringKey("val", s).Translate());
                }
            }
            traits.Add(val_source_translated, sets);

            List<string> traitlocal = new List<string>();
            foreach (string s in component.traits)
            {
                traitlocal.Add(new StringKey("val", s).Translate());
            }
            traits.Add(val_traits_translated, traitlocal);

            return new SelectionItemTraits(component.name.Translate(), component.sectionName, traits);
        }

        public void AddNewComponentItem(string type)
        {
            Dictionary<string, IEnumerable<string>> traits = new Dictionary<string, IEnumerable<string>>();

            traits.Add(val_type_translated, new string[] { new StringKey("val", type.ToUpper()).Translate() });
            traits.Add(val_source_translated, new string[] { new StringKey("val", "NEW").Translate() });

            AddItem(new SelectionItemTraits(new StringKey("val", "NEW_X", new StringKey("val", type.ToUpper())).Translate(), "{NEW:" + type + "}", traits, true));
        }

        public void SelectTrait(string type, string trait)
        {
            foreach (TraitGroup tg in traitGroups)
            {
                if (tg.GetName().Equals(type))
                {
                    ToggleTraitSelectState(tg, trait);
                    return;
                }
            }
        }

        public void ExcludeTrait(string type, string trait)
        {
            foreach (TraitGroup tg in traitGroups)
            {
                if (tg.GetName().Equals(type))
                {
                    ExcludeTrait(tg, trait, false);
                    return;
                }
            }
        }

        public void InitExcludeTrait(string type, string exclusion)
        {
            if (!initialExclusions.ContainsKey(type))
            {
                initialExclusions.Add(type, new List<string>());
            }
            initialExclusions[type].Add(exclusion);
        }

        public void ExcludeExpansions()
        {
            List<string> enabled = new List<string>();
            enabled.Add(val_base_translated);
            foreach (string anyPack in Game.Get().cd.GetLoadedPackIDs())
            {
                bool packRequired = string.Empty == anyPack 
                    || anyPack.Equals("base", StringComparison.InvariantCultureIgnoreCase)
                    || Game.Get().CurrentQuest.qd.quest.packs.Any(s => anyPack.Equals(s));
                
                if (!packRequired)
                {
                    InitExcludeTrait(val_source_translated, new StringKey("val", anyPack).Translate());
                }
            }
        }

        public class SelectionItemTraits : SelectionItem
        {
            Dictionary<string, IEnumerable<string>> _traits = new Dictionary<string, IEnumerable<string>>();

            public SelectionItemTraits(string display, string key) : base(display, key)
            {
            }

            public SelectionItemTraits(string display, string key, Dictionary<string, IEnumerable<string>> traits, bool alwaysOnTop = false) : base(display, key, alwaysOnTop)
            {
                _traits = traits;
            }

            public SelectionItemTraits(SelectionItem item) : base(item.GetDisplay(), item.GetKey(), item.AlwaysOnTop)
            {
            }

            public Dictionary<string, IEnumerable<string>> GetTraits()
            {
                return _traits;
            }
        }
        
        protected class TraitGroup
        {
            public Dictionary<string, Trait> traits = new Dictionary<string, Trait>();
            public List<SelectionItem> ungrouped = new List<SelectionItem>();
            public string _name = "";
            protected TraitGroupFilterMode _filterMode = TraitGroupFilterMode.Strict;

            public TraitGroup(string name)
            {
                _name = name;

                //If the trait group is of type "Source", we set the filter mode to AtLeastOneSelected
                var sourceWording = CommonStringKeys.SOURCE.Translate();
                if (sourceWording.Trim().Equals(name, StringComparison.InvariantCultureIgnoreCase))
                {
                    _filterMode = TraitGroupFilterMode.AtLeastOneSelected;
                }
            }

            public string GetName()
            {
                return _name;
            }

            public bool NoneSelected()
            {
                return traits.Values.All(t => !t.selected);
            }

            public bool ActiveItem(SelectionItemTraits item)
            {
                var itemTraits = traits
                    .Where(t => t.Value.items.Contains(item)).ToList();
                var itemTraitKeys = itemTraits.Select(t => t.Key).ToSet();
                
                bool hasAllSelectedTraits = traits
                    .Where(st => st.Value.selected)
                    .Select(st => st.Key)
                    .All(selectedTrait => itemTraitKeys.Contains(selectedTrait));

                if (!hasAllSelectedTraits)
                {
                    return false;
                }

                switch (_filterMode)
                {
                    case TraitGroupFilterMode.AtLeastOneSelected:
                    {
                        var noneSelected = NoneSelected();
                        bool atLeastOneNotExcludedSelected = itemTraits
                            .Where(t => !t.Value.excluded)
                            .Any(t => noneSelected || t.Value.selected);
                        return atLeastOneNotExcludedSelected;
                    }
                    case TraitGroupFilterMode.Strict:
                    default:
                    {
                        bool noneExcluded = !itemTraits.Any(t => t.Value.excluded);
                        return noneExcluded;
                    }
                }
            }

            public void AddTraits(SelectionItemTraits item)
            {
                foreach (string trait in item.GetTraits()[_name])
                {
                    if (!traits.ContainsKey(trait))
                    {
                        traits.Add(trait, new Trait());
                    }
                }
            }

            public void AddItem(SelectionItemTraits item)
            {
                if (!item.GetTraits().ContainsKey(_name))
                {
                    ungrouped.Add(item);
                }
                else
                {
                    foreach (string s in item.GetTraits()[_name])
                    {
                        traits[s].items.Add(item);
                    }
                }
            }

            public class Trait
            {
                public bool selected = false;
                public bool excluded = false;
                public List<SelectionItem> items = new List<SelectionItem>();
            }
            
            protected enum TraitGroupFilterMode
            {
                // Old default. All traits must be selected and none of the traits need to be excluded.
                Strict,
                // All traits must be selected. Exclusion only works if no traits are selected.
                AtLeastOneSelected,
            }
        }
    }
}
