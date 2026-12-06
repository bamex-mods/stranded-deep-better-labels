using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Bamex.StrandedDeep.ModSettings;
using UnityEngine;

namespace Bamex.StrandedDeep.BetterLabels
{
    public sealed partial class BetterLabelsPlugin
    {
        private ConfigEntry<bool> _expanded0, _expanded1;
        private ConfigEntry<string> _lang0, _lang1;
        private ConfigEntry<bool> _autoArm;
        private ConfigEntry<bool> _modEnabledConfig;
        private ConfigEntry<string> _worldScope;
        private GUIStyle _titleUi, _infoUi, _editUi, _buttonUi, _smallUi;
        private GUIStyle _fieldLabelUi, _tileTitleUi, _tileInfoUi;
        private Texture2D _white;

        private void InitConfig()
        {
            // Global, not per-world or per-save-slot. The actual runtime state
            // is snapshotted once in Awake. Changes require restarting Stranded Deep.
            _modEnabledConfig = Config.Bind("Activation", "Enabled", true, "Enable labels only after full game restart.");
            _autoArm = Config.Bind("Activation", "AutoArm", true, "Enable independent label UI after both local players are ready.");
            _expanded0 = Config.Bind("Player 1 UI", "KeyboardExpanded", false, "Remember whether the virtual keyboard is visible.");
            _expanded1 = Config.Bind("Player 2 UI", "KeyboardExpanded", false, "Independent keyboard visibility.");
            _lang0 = Config.Bind("Player 1 UI", "KeyboardLanguage", "RU", "RU / EN / DE (keyboard layout, independent of game language).");
            _lang1 = Config.Bind("Player 2 UI", "KeyboardLanguage", "RU", "RU / EN / DE.");
            _worldScope = Config.Bind("Persistence", "WorldKey", "", "Optional stable unique per-world key. Without it, label rule persistence is disabled for safety.");
        }
        private const string SettingsModId = "com.bamex.strandeddeep.betterlabels";
        private float _nextSettingsRegistration;
        private bool _settingsRegistered;
        private int _settingsLanguage = -1;
        private void UpdateLabelSettings()
        {
            if (Time.realtimeSinceStartup < _nextSettingsRegistration) return;
            _nextSettingsRegistration = Time.realtimeSinceStartup + 5f;
            int lang = UiLanguage();
            if (_settingsRegistered && _settingsLanguage == lang) return;
            if (!ModSettingsClient.IsAvailable()) return;
            if (!_settingsRegistered && !ModSettingsClient.RegisterMod(SettingsModId, "BETTER LABELS", 340)) return;
            _settingsRegistered = ModSettingsClient.AddToggle(SettingsModId, "master_enabled",
                LanguagePolicy.Translate(lang, "Better Labels (после перезапуска)", "Better Labels (after restart)", "Better Labels (nach Neustart)"), 80,
                LanguagePolicy.Translate(lang, "Вкл", "On", "An"), LanguagePolicy.Translate(lang, "Выкл", "Off", "Aus"),
                delegate { return _modEnabledConfig.Value; }, delegate(bool enabled) { _modEnabledConfig.Value = enabled; });
            if (_settingsRegistered) _settingsLanguage = lang;
            else { _settingsLanguage = -1; ModSettingsClient.RemoveMod(SettingsModId); }
        }
        private void RemoveLabelSettings()
        {
            if (_settingsRegistered) ModSettingsClient.RemoveMod(SettingsModId);
            _settingsRegistered = false;
            _settingsLanguage = -1;
        }
        private bool StoredKeyboardExpanded(int p) { return (p == 0 ? _expanded0.Value : _expanded1.Value); }
        private int StoredLanguage(int p)
        {
            string v = ((p == 0 ? _lang0.Value : _lang1.Value) ?? "RU").ToUpperInvariant();
            return v == "RU" ? 1 : v == "DE" ? 2 : 0;
        }
        private void SaveUiPrefs(Session s)
        {
            if (s == null) return;
            (s.PlayerId == 0 ? _expanded0 : _expanded1).Value = s.KeyboardExpanded;
            (s.PlayerId == 0 ? _lang0 : _lang1).Value = s.Language == 1 ? "RU" : s.Language == 2 ? "DE" : "EN";
        }
        private int UiLanguage()
        {
            try
            {
                // The native menu and SceneLocalization both read this path.
                // GetCurrentLanguage() is stale after an explicit language choice.
                var settings = global::Options.GeneralSettings;
                if (settings == null) return 0;
                string path = settings.LangPath;
                string system = String.IsNullOrWhiteSpace(path) ? Application.systemLanguage.ToString() : null;
                return LanguagePolicy.Resolve(path, system);
            }
            catch { return 0; }
        }
        private string T(string ru, string en, string de)
        {
            return LanguagePolicy.Translate(UiLanguage(), ru, en, de);
        }
        private void InitUiStyle()
        {
            if (_titleUi != null) return;
            _white = Texture2D.whiteTexture;
            _titleUi = new GUIStyle(GUI.skin.label);
            _titleUi.alignment = TextAnchor.MiddleCenter; _titleUi.fontSize = 21; _titleUi.fontStyle = FontStyle.Bold;
            _titleUi.normal.textColor = new Color(.91f,.90f,.85f);
            _infoUi = new GUIStyle(GUI.skin.label); _infoUi.fontSize = 13; _infoUi.wordWrap = true; _infoUi.normal.textColor = new Color(.80f,.80f,.76f);
            _smallUi = new GUIStyle(_infoUi); _smallUi.fontSize = 12; _smallUi.alignment=TextAnchor.MiddleCenter;
            _fieldLabelUi = new GUIStyle(_infoUi);_fieldLabelUi.fontSize = 14;
            _editUi = new GUIStyle(GUI.skin.textField); _editUi.fontSize = 21;
            _buttonUi = new GUIStyle(GUI.skin.button); _buttonUi.fontSize = 16; _buttonUi.alignment = TextAnchor.MiddleCenter;
            _tileTitleUi = new GUIStyle(GUI.skin.label); _tileTitleUi.fontSize = 15; _tileTitleUi.fontStyle=FontStyle.Bold;
            _tileTitleUi.normal.textColor=new Color(.94f,.93f,.88f); _tileTitleUi.clipping=TextClipping.Clip;
            _tileInfoUi = new GUIStyle(_infoUi); _tileInfoUi.fontSize = 11; _tileInfoUi.clipping=TextClipping.Clip;
        }
        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color; GUI.color = c; GUI.DrawTexture(r, _white); GUI.color=old;
        }
        private string TileDescription(string categoryPath)
        {
            switch ((categoryPath ?? "").ToLowerInvariant())
            {
                case "materials": return T("Дерево, камни, волокна, ткань", "Wood, stone, fibres, cloth", "Holz, Steine, Fasern, Stoff");
                case "plants": return T("Листья и лечебные растения", "Leaves and medicinal plants", "Blätter und Heilpflanzen");
                case "food": return T("Мясо, рыба, плоды и напитки", "Meat, fish, fruit and drinks", "Fleisch, Fisch, Obst, Getränke");
                case "medicine": return T("Первая помощь и лекарства", "First aid and medicines", "Erste Hilfe und Medizin");
                case "tools": return T("Работа, строительство, рыбалка", "Work, building and fishing", "Arbeit, Bauen und Angeln");
                case "weapons": return T("Оружие и боеприпасы", "Weapons and ammunition", "Waffen und Munition");
                case "equipment": return T("Пояса, ёмкости, навигация", "Belts, containers, navigation", "Gürtel, Behälter, Navigation");
                case "vehicles": return T("Плоты, моторы, гирокоптер", "Rafts, engines, gyrocopter", "Flöße, Motoren, Gyrocopter");
                case "animals": return T("Морские и наземные существа", "Sea and land animals", "Meer- und Landtiere");
                case "collectibles": return T("Находки, сувениры, трофеи", "Finds, curios and trophies", "Fundstücke und Trophäen");
            }
            return "";
        }
        private void ActionButton(Session s, string key, string title, Rect r, bool enabled, bool tile = false, string detail = "")
        {
            if (!enabled) return;
            s.FocusControls.Add(new HitControl(key, r));
            bool selected = s.Focus == key;
            Event e = Event.current;
            if (e.type == EventType.MouseMove && r.Contains(e.mousePosition)) s.Focus = key;
            bool catChoice = s.ChooserOpen && s.ChooserMode == "categories" && key.StartsWith("choice:");
            if (catChoice && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                _physicalKeyboardOwner = s.PlayerId;
                s.MouseHoldKey = key;
                s.MouseHoldStart = Time.realtimeSinceStartup;
                s.MouseHoldConsumed = false;
            }
            if (catChoice && s.MouseHoldKey == key && !s.MouseHoldConsumed &&
                Input.GetMouseButton(0) && Time.realtimeSinceStartup - s.MouseHoldStart >= 0.55f)
            {
                if (DrillCategoryChoice(s, key))
                {
                    s.MouseHoldConsumed = true;
                    return; // The category list changed: stop drawing the old tile.
                }
            }
            Color before = GUI.backgroundColor;
            GUI.backgroundColor = selected ? new Color(.95f,.86f,.68f,1f) : new Color(.53f,.54f,.49f,1f);
            bool clicked = GUI.Button(r, tile ? "" : title, _buttonUi);
            GUI.backgroundColor = before;
            if (tile)
            {
                GUI.Label(new Rect(r.x+13,r.y+6,r.width-26,20),title,_tileTitleUi);
                if (!String.IsNullOrEmpty(detail))
                    GUI.Label(new Rect(r.x+13,r.y+27,r.width-26,16),detail,_tileInfoUi);
            }
            if (clicked)
            {
                if (catChoice && s.MouseHoldConsumed)
                {
                    s.MouseHoldKey=null;
                    s.MouseHoldConsumed=false;
                    return;
                }
                s.Focus = key;
                if (e != null && e.isMouse) _physicalKeyboardOwner = s.PlayerId;
                ActivateFocus(s, key);
            }
            if (catChoice && e.type == EventType.MouseUp && e.button == 0 && s.MouseHoldKey == key)
            {
                s.MouseHoldKey=null;
                s.MouseHoldConsumed=false;
            }
        }
        private void DrawModernSession(Session s)
        {
            if (s.Player == null || s.Player.PlayerCamera == null || s.Player.PlayerCamera.Camera == null) return;
            InitUiStyle();
            Rect vp = s.Player.PlayerCamera.Camera.pixelRect;
            float viewportTop = Screen.height - vp.y - vp.height;
            float width = Mathf.Min(780f, vp.width*.90f);
            if (width < 410f) return;
            float height = s.KeyboardExpanded ? 510f : s.ChooserOpen ? 565f : 300f;
            height = Mathf.Min(height, vp.height*.89f);
            float x=vp.x+(vp.width-width)*.5f, y=viewportTop+(vp.height-height)*.5f;
            Rect panel = new Rect(x,y,width,height);
            Fill(new Rect(vp.x,viewportTop,vp.width,vp.height),new Color(.01f,.02f,.018f,.48f));
            Fill(panel,new Color(.025f,.032f,.030f,.88f));
            GUI.Label(new Rect(x+20,y+17,width-40,34), T("М А Ш И Н К А  Д Л Я  Я Р Л Ы К О В", "L A B E L   M A K E R", "B E S C H R I F T U N G"),_titleUi);
            Fill(new Rect(x+38,y+57,width-76,1),new Color(.73f,.70f,.64f,.65f));
            GUI.Label(new Rect(x+35,y+66,width-70,19),T("Название", "Name", "Name"),_infoUi);
            string fieldName = "bl_name_" + s.PlayerId;
            if (Event.current.type == EventType.MouseDown && panel.Contains(Event.current.mousePosition))
            {
                _physicalKeyboardOwner = s.PlayerId;
                s.NeedsFieldFocus = true;
            }
            // Hardware keyboard works even if the virtual keyboard is folded away.
            // When both players have dialogs, the last opened/clicked one owns it.
            if (Core5Policy.OwnsKeyboard(_physicalKeyboardOwner,s.PlayerId) && Event.current.type == EventType.KeyDown &&
                GUI.GetNameOfFocusedControl() != fieldName &&
                Event.current.keyCode != KeyCode.Escape && Event.current.keyCode != KeyCode.Return &&
                Event.current.keyCode != KeyCode.KeypadEnter &&
                !Event.current.control && !Event.current.alt && !Event.current.command)
                GUI.FocusControl(fieldName);
            GUI.SetNextControlName(fieldName);
            string changed = GUI.TextField(new Rect(x+36,y+90,width-72,38),s.Buffer,Math.Max(MaximumUtf16Length,s.Buffer.Length),_editUi);
            if (Core5Policy.OwnsKeyboard(_physicalKeyboardOwner,s.PlayerId) && s.NeedsFieldFocus && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl(fieldName);
                s.NeedsFieldFocus = false;
            }
            if(Core5Policy.OwnsKeyboard(_physicalKeyboardOwner,s.PlayerId) && changed != null && changed != s.Buffer)
            {
                s.Buffer=changed; s.Edited=true; s.PendingBinding=null; s.Notice="";
            }
            s.FocusControls.Clear();
            float rowY=y+143, pad=36f, gap=12f;
            float third=(width-2*pad-2*gap)/3;
            ActionButton(s,"auto",T("✧ АВТО","✧ AUTO","✧ AUTO"),new Rect(x+pad,rowY,third,39),s.SemanticCrate);
            ActionButton(s,"categories",T("≡ КАТЕГОРИИ","≡ CATEGORIES","≡ KATEGORIEN"),new Rect(x+pad+third+gap,rowY,third,39),s.SemanticCrate);
            ActionButton(s,"keyboard",s.KeyboardExpanded ? T("⌨ СКРЫТЬ","⌨ HIDE","⌨ AUS") : T("⌨ КЛАВИАТУРА","⌨ KEYBOARD","⌨ TASTATUR"),s.SemanticCrate ? new Rect(x+pad+(third+gap)*2,rowY,third,39) : new Rect(x+pad,rowY,width-2*pad,39),true);
            float detailsTop=y+191f;
            if(s.ChooserOpen)
            {
                // Breadcrumb stays within the player's own viewport.
                if(s.ChooserMode=="categories")
                    GUI.Label(new Rect(x+pad,detailsTop-22,width-pad*2,20),
                        s.CategoryPath.Length==0 ? T("Категории: нажать — выбрать, удержать — открыть","Categories: tap to select, hold to open","Kategorien: drücken zum Wählen, halten zum Öffnen") : CategoryName(s.CategoryPath),_infoUi);
                int count = s.Choices.Count;
                int originalPage = s.ChoicePage;
                bool tiles = s.ChooserMode == "categories";
                int pageCount = tiles ? 10 : 6;
                int offset = s.ChoicePage*pageCount;
                float buttonsY;
                if (tiles)
                {
                    const float tileH = 47f, tileGap = 8f;
                    float tileW = (width-2*pad-tileGap)/2f;
                    for (int i=0; i<pageCount && i+offset<count; i++)
                    {
                        int index=i+offset;
                        LabelChoice c=s.Choices[index];
                        int row=i/2, col=i%2;
                        Rect tileRect=new Rect(x+pad+col*(tileW+tileGap),detailsTop+row*(tileH+tileGap),tileW,tileH);
                        string detail = s.CategoryPath.Length == 0 ? TileDescription(c.CategoryPath) :
                            (c.OpensSubcategory && c.Rule != null ? T("Удержать — открыть", "Hold to open", "Halten zum Öffnen") : "");
                        ActionButton(s,"choice:"+index,c.Label,tileRect,true,true,detail);
                        if(!s.ChooserOpen || s.Choices.Count!=count || s.ChoicePage!=originalPage)break;
                    }
                    buttonsY=detailsTop+5*(tileH+tileGap);
                }
                else
                {
                    const float choiceH=33f;
                    for(int i=0;i<pageCount && i+offset<count;i++)
                    {
                        string id="choice:"+(i+offset);
                        LabelChoice c=s.Choices[i+offset];
                        ActionButton(s,id,c.Label,new Rect(x+pad,detailsTop+i*(choiceH+4),width-pad*2,choiceH),true);
                        if(!s.ChooserOpen || s.Choices.Count!=count || s.ChoicePage!=originalPage)break;
                    }
                    buttonsY=detailsTop+pageCount*37;
                }
                if(s.ChoicePage>0)ActionButton(s,"prev",T("◀ СТРАНИЦА","◀ PAGE","◀ SEITE"),new Rect(x+pad,buttonsY,142,29),true);
                if(offset+pageCount<count)ActionButton(s,"next",T("ДАЛЕЕ ▶","NEXT ▶","WEITER ▶"),new Rect(x+width-pad-130,buttonsY,130,29),true);
                int totalPages=Math.Max(1,(count+pageCount-1)/pageCount);
                GUI.Label(new Rect(x+pad+142,buttonsY,width-pad*2-272,29),
                    T("СТР. ","PAGE ","SEITE ")+(s.ChoicePage+1)+"/"+totalPages,_smallUi);
            }
            else if(s.KeyboardExpanded)
            {
                const int cols=8;
                float keyGap=4f, keyH=32f;
                float keyW=(width-pad*2-keyGap*(cols-1))/cols;
                for(int i=0;i<s.Keys.Count;i++)
                {
                    int row=i/cols, col=i%cols;
                    float ky=detailsTop+row*(keyH+keyGap);
                    if(ky+keyH>y+height-71f)break;
                    ActionButton(s,"key:"+i,s.Keys[i],new Rect(x+pad+col*(keyW+keyGap),ky,keyW,keyH),true);
                }
            }
            else
            {
                string note=s.Notice;
                if(string.IsNullOrEmpty(note)) note=s.PendingBinding == null ? T("Выберите способ маркировки или введите название.","Choose a label or enter text.","Etikett auswählen oder Text eingeben.") : T("Назначение ящика будет сохранено с названием.","Storage rule will be saved with the label.","Lagerregel wird zusammen mit dem Namen gespeichert.");
                GUI.Label(new Rect(x+pad,detailsTop,width-pad*2,35),note,_infoUi);
            }
            float footer=y+height-53f;
            Fill(new Rect(x+38,footer-11,width-76,1),new Color(.73f,.70f,.64f,.4f));
            ActionButton(s,"confirm",T("ОК","OK","OK"),new Rect(x+pad,footer,width*.40f,38),true);
            ActionButton(s,"cancel",T("ОТМЕНА","CANCEL","ABBRECHEN"),new Rect(x+width-pad-width*.40f,footer,width*.40f,38),true);
        }
        private bool DrillCategoryChoice(Session s, string key)
        {
            if (s == null || !s.ChooserOpen || s.ChooserMode!="categories" ||
                String.IsNullOrEmpty(key) || !key.StartsWith("choice:")) return false;
            int i;
            if (!Int32.TryParse(key.Substring(7), out i) || i<0 || i>=s.Choices.Count) return false;
            LabelChoice choice=s.Choices[i];
            if (!choice.OpensSubcategory) return false;
            s.CategoryPath=choice.CategoryPath??"";
            CreateCategoryChoices(s);
            s.ChooserOpen=s.Choices.Count>0;
            s.ChoicePage=0;
            s.Focus=s.ChooserOpen?"choice:0":"categories";
            return true;
        }
        private void ActivateFocus(Session s, string key)
        {
            if (s == null || string.IsNullOrEmpty(key)) return;
            if (key=="confirm") { Finish(s,true); return; }
            if (key=="cancel") { Finish(s,false); return; }
            if (key=="keyboard")
            {
                s.KeyboardExpanded=!s.KeyboardExpanded;s.ChooserOpen=false;SaveUiPrefs(s);
                s.Focus=s.KeyboardExpanded?"key:0":"keyboard";return;
            }
            if (key=="auto" && s.SemanticCrate) { s.ChooserOpen=false;s.ChooserMode="content";DoAutoName(s);return; }
            if (key=="categories" && s.SemanticCrate)
            {
                if(s.ChooserOpen && s.ChooserMode=="categories")
                {
                    s.ChooserOpen=false;s.Focus="categories";return;
                }
                s.ChooserMode="categories";
                s.CategoryPath="";
                CreateCategoryChoices(s);
                s.ChooserOpen=s.Choices.Count>0;s.KeyboardExpanded=false;s.ChoicePage=0;
                s.Focus=s.ChooserOpen?"choice:0":"categories";return;
            }
            if (key=="prev") { s.ChoicePage=Math.Max(0,s.ChoicePage-1);s.Focus="choice:"+(s.ChoicePage*(s.ChooserMode=="categories"?10:6));return; }
            if (key=="next") { s.ChoicePage++;s.Focus="choice:"+(s.ChoicePage*(s.ChooserMode=="categories"?10:6));return; }
            if (s.SemanticCrate && key.StartsWith("choice:"))
            {
                int i;if(Int32.TryParse(key.Substring(7),out i)&&i>=0&&i<s.Choices.Count)
                {
                    LabelChoice choice=s.Choices[i];
                    // Back is a navigation-only entry. Other entries, including
                    // expandable parents, are selected by a SHORT press.
                    if (s.ChooserMode=="categories" && choice.OpensSubcategory && choice.Rule==null)
                    {
                        DrillCategoryChoice(s,key);
                        return;
                    }
                    ChooseLabel(s,choice);s.ChooserOpen=false;s.Focus=s.ChooserMode=="categories"?"categories":"auto";
                    if(Core5Policy.OwnsKeyboard(_physicalKeyboardOwner,s.PlayerId))s.NeedsFieldFocus=true;
                }
                return;
            }
            if (key.StartsWith("key:"))
            {
                int i;if(Int32.TryParse(key.Substring(4),out i))
                {
                    ActivateKey(s,i);
                    if (!_sessions.ContainsKey(s.PlayerId)) return;
                    if(s.Keys.Count>0&&i>=s.Keys.Count)s.Focus="key:0";
                    if(s.Keys.Count>0)s.Focus="key:"+Math.Min(i,s.Keys.Count-1);
                }
            }
        }
    }
}
