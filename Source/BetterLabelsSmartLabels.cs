using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using BepInEx;
using HarmonyLib;
using Beam;
using Beam.Crafting;

namespace Bamex.StrandedDeep.BetterLabels
{
    // Optional soft bridge. A future Item Framework adapter can register at runtime;
    // no hard dependency on any specific framework class or assembly.
    public interface IBetterLabelsItemIdentityProvider
    {
        bool TryIdentify(Beam.IPickupable item, string languageCode, out string stableItemId, out string localizedName);
    }
    public sealed partial class BetterLabelsPlugin
    {
        private sealed class LabelBinding
        {
            internal string Kind="";
            internal string TemplateId="";
            internal readonly List<string> Keys=new List<string>();
            internal string Title="";
            internal bool Auto;
        }
        private sealed class LabelChoice
        {
            internal string Label;
            internal string InsertText;
            internal LabelBinding Rule;
            internal bool OpensSubcategory;
            internal string CategoryPath="";
        }
        private static readonly List<IBetterLabelsItemIdentityProvider> _identityProviders = new List<IBetterLabelsItemIdentityProvider>();
        public static void RegisterItemIdentityProvider(IBetterLabelsItemIdentityProvider provider)
        {
            if(provider!=null && !_identityProviders.Contains(provider))_identityProviders.Add(provider);
        }
        public static void UnregisterItemIdentityProvider(IBetterLabelsItemIdentityProvider provider)
        {
            if(provider!=null)_identityProviders.Remove(provider);
        }
        private static string ProviderIdentity(IPickupable item,string language,out string localizedName)
        {
            localizedName="";
            foreach(IBetterLabelsItemIdentityProvider provider in new List<IBetterLabelsItemIdentityProvider>(_identityProviders))
            {
                try
                {
                    string id,display;
                    if(provider.TryIdentify(item,language,out id,out display) && !String.IsNullOrEmpty(id))
                    {
                        if(id.Length>180)continue;
                        localizedName=display??"";
                        return "MOD:"+id;
                    }
                }
                catch{}
            }
            return null;
        }
        private readonly Dictionary<string,BSCategoryDefinition> _categoryDefinitions =
            new Dictionary<string,BSCategoryDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly List<BSTemplate> _templates=new List<BSTemplate>();
        // Built-in group identities are deliberately independent of localized titles.
        // User template categories are discovered from Category paths; these three groups
        // include legacy template assignments from the original Preview templates.json.
        private static readonly string[] _woodTemplateIds = { "wood", "planks", "sticks", "logs" };
        private readonly Dictionary<string,BSRecord> _records=new Dictionary<string,BSRecord>(StringComparer.OrdinalIgnoreCase);
        private string _loadedScope="";
        private bool _persistenceReady;
        private string _sidecarPath;
        private string _sidecarOriginal;

        // Base catalog ships with the DLL. The optional JSON file can override or extend
        // entries, but a missing/old/invalid file must not erase all categories.
        // NOTE: template symbols are taken from the existing 0.1.0/0.1.1 catalog.
        private void AddCatalogTemplate(string id,string category,string ru,string en,string de,string[] types,string[] attrs)
        {
            BSTemplate value=new BSTemplate();
            value.Id=id;value.Category=category;value.RU=ru;value.EN=en;value.DE=de;
            value.InteractiveTypes=types;value.AttributeTypes=attrs;
            for(int i=0;i<_templates.Count;i++)
            {
                if(String.Equals(_templates[i].Id,id,StringComparison.OrdinalIgnoreCase))
                { _templates[i]=value;return; }
            }
            _templates.Add(value);
        }
        // Full offline catalog: all groups are always available, independent of crate contents.
        // Enum symbols verified against the Beam.InteractiveType metadata dump for this game build.
        // User JSON can add/override entries; existing world sidecar keys remain valid.
        private void AddCatalogCategory(string id,string ru,string en,string de)
        {
            _categoryDefinitions[id]=new BSCategoryDefinition{Id=id,RU=ru,EN=en,DE=de};
        }
        private void RegisterBuiltInCatalog()
        {
            AddCatalogCategory("materials","Материалы","Materials","Materialien");
            AddCatalogCategory("materials/wood","Древесина","Wood","Holz");
            AddCatalogCategory("materials/minerals","Камни и глина","Stone & clay","Stein & Lehm");
            AddCatalogCategory("materials/fibres","Волокна","Fibres","Fasern");
            AddCatalogCategory("materials/textiles","Ткань","Cloth","Stoff");
            AddCatalogCategory("materials/hides","Шкуры и кожа","Hides & leather","Häute & Leder");
            AddCatalogCategory("materials/scrap","Металлолом","Scrap","Schrott");
            AddCatalogCategory("materials/parts","Детали","Components","Bauteile");
            AddCatalogCategory("plants","Растения","Plants","Pflanzen");
            AddCatalogCategory("plants/leaves","Листья","Leaves","Blätter");
            AddCatalogCategory("plants/herbs","Лекарственные","Medicinal herbs","Heilpflanzen");
            AddCatalogCategory("food","Еда","Food","Nahrung");
            AddCatalogCategory("food/meat","Мясо","Meat","Fleisch");
            AddCatalogCategory("food/fish","Рыба","Fish","Fisch");
            AddCatalogCategory("food/fruit","Фрукты","Fruit","Früchte");
            AddCatalogCategory("food/vegetables","Овощи","Vegetables","Gemüse");
            AddCatalogCategory("food/coconuts","Кокосы","Coconuts","Kokosnüsse");
            AddCatalogCategory("food/drinks","Напитки","Drinks","Getränke");
            AddCatalogCategory("food/canned","Консервы","Canned food","Konserven");
            AddCatalogCategory("medicine","Медицина","Medicine","Medizin");
            AddCatalogCategory("medicine/firstaid","Первая помощь","First aid","Erste Hilfe");
            AddCatalogCategory("medicine/remedies","Лекарства","Remedies","Heilmittel");
            AddCatalogCategory("medicine/herbs","Травы","Herbs","Heilkräuter");
            AddCatalogCategory("tools","Инструменты","Tools","Werkzeuge");
            AddCatalogCategory("tools/cutting","Рубящие","Cutting tools","Schneidwerkzeuge");
            AddCatalogCategory("tools/building","Строительные","Building tools","Bauwerkzeuge");
            AddCatalogCategory("tools/fishing","Рыбалка","Fishing","Angeln");
            AddCatalogCategory("tools/lighting","Освещение","Lighting","Beleuchtung");
            AddCatalogCategory("tools/utility","Полезные","Utility","Hilfsgeräte");
            AddCatalogCategory("weapons","Оружие","Weapons","Waffen");
            AddCatalogCategory("weapons/melee","Холодное","Melee","Nahkampf");
            AddCatalogCategory("weapons/ranged","Дальнобойное","Ranged","Fernkampf");
            AddCatalogCategory("weapons/ammo","Боеприпасы","Ammunition","Munition");
            AddCatalogCategory("equipment","Снаряжение","Equipment","Ausrüstung");
            AddCatalogCategory("equipment/belts","Пояса","Belts","Gürtel");
            AddCatalogCategory("equipment/containers","Ёмкости","Containers","Behälter");
            AddCatalogCategory("equipment/diving","Для дайвинга","Diving","Tauchen");
            AddCatalogCategory("equipment/navigation","Навигация","Navigation","Navigation");
            AddCatalogCategory("vehicles","Транспорт","Vehicles","Fahrzeuge");
            AddCatalogCategory("vehicles/raft","Плот","Raft","Floß");
            AddCatalogCategory("vehicles/engines","Моторы","Engines","Motoren");
            AddCatalogCategory("vehicles/gyro","Гирокоптер","Gyrocopter","Tragschrauber");
            AddCatalogCategory("animals","Животные","Animals","Tiere");
            AddCatalogCategory("animals/sea","Морские","Sea animals","Meerestiere");
            AddCatalogCategory("animals/birds","Птицы","Birds","Vögel");
            AddCatalogCategory("animals/land","Наземные","Land animals","Landtiere");
            AddCatalogCategory("collectibles","Находки","Collectibles","Fundstücke");
            AddCatalogCategory("collectibles/curios","Сувениры","Curios","Andenken");
            AddCatalogCategory("collectibles/trophies","Трофеи","Trophies","Trophäen");
            AddCatalogTemplate("planks","materials/wood","Доски","Planks","Bretter",new string[0],new string[]{"Plank"});
            AddCatalogTemplate("wood","materials","Древесина","Wood","Holz",new string[]{"CRAFTING_STICK","CRAFTING_LOG"},new string[]{"Plank"});
            AddCatalogTemplate("sticks","materials","Палки","Sticks","Stöcke",new string[]{"CRAFTING_STICK"},new string[0]);
            AddCatalogTemplate("logs","materials","Брёвна","Logs","Baumstämme",new string[]{"CRAFTING_LOG"},new string[0]);
            AddCatalogTemplate("stones","materials","Камни","Rocks","Steine",new string[]{"CRAFTING_ROCK"},new string[0]);
            AddCatalogTemplate("lashings","materials","Бичева","Lashings","Bindeschnüre",new string[]{"CRAFTING_LASHING"},new string[0]);
            AddCatalogTemplate("clay","materials","Глина","Clay","Lehm",new string[]{"CRAFTING_CLAY"},new string[0]);
            AddCatalogTemplate("plants","plants","Листья","Leaves","Blätter",new string[]{"CRAFTING_LEAVES","CRAFTING_PALM_FROND"},new string[0]);
            AddCatalogTemplate("scrap_materials","materials/scrap","Обломки","Scrap","Schrott",new string[]{"SCRAP","SCRAP_BUOYANT"},new string[0]);
            AddCatalogTemplate("cloth_materials","materials/textiles","Ткань","Cloth","Stoff",new string[]{"CRAFTING_CLOTH"},new string[0]);
            AddCatalogTemplate("hide_materials","materials/hides","Кожа и шкуры","Leather and hides","Leder und Häute",new string[]{"CRAFTING_RAWHIDE","CRAFTING_LEATHER"},new string[0]);
            AddCatalogTemplate("engine_parts","materials/parts","Запчасти","Parts","Ersatzteile",new string[]{"CRAFTING_ENGINE_PART","CRAFTING_FILTER_PART","CRAFTING_ELECTRIC_PART","CRAFTING_FUEL_PART","CRAFTING_GYRO_PART"},new string[0]);
            AddCatalogTemplate("herbal_plants","plants/herbs","Лечебные растения","Medicinal plants","Heilpflanzen",new string[]{"MEDICAL_PIPI","MEDICAL_ALOE","MEDICAL_AJUGA","MEDICAL_WAVULAVULA"},new string[0]);
            AddCatalogTemplate("meat","food/meat","Мясо","Meat","Fleisch",new string[]{"FOOD_MEAT"},new string[0]);
            AddCatalogTemplate("fish_food","food/fish","Рыба","Fish","Fisch",new string[]{"ANIMALS_FISH"},new string[0]);
            AddCatalogTemplate("fruit","food/fruit","Фрукты","Fruit","Obst",new string[]{"FOOD_FRUIT"},new string[0]);
            AddCatalogTemplate("potatoes","food/vegetables","Картофель","Potatoes","Kartoffeln",new string[]{"FOOD_POTATO"},new string[0]);
            AddCatalogTemplate("coconuts","food/coconuts","Кокосы","Coconuts","Kokosnüsse",new string[]{"FOOD_COCONUT_GREEN","FOOD_COCONUT_DRINKABLE","FOOD_COCONUT_HALF"},new string[0]);
            AddCatalogTemplate("drinks","food/drinks","Вода","Water","Wasser",new string[]{"FOOD_WATER_BOTTLE","FOOD_WATER_SKIN","FOOD_COCONUT_FLASK"},new string[0]);
            AddCatalogTemplate("canned","food/canned","Консервы","Cans","Dosen",new string[]{"FOOD_CAN_BEANS"},new string[0]);
            AddCatalogTemplate("firstaid","medicine/firstaid","Перевязка","First aid","Erste Hilfe",new string[]{"MEDICAL_BANDAGE","MEDICAL_GAUZE","MEDICAL_SPLINT"},new string[0]);
            AddCatalogTemplate("remedies","medicine/remedies","Лекарства","Remedies","Heilmittel",new string[]{"MEDICAL_BREATH_BOOST","MEDICAL_REPELLENT","MEDICAL_ALOE_SALVE","MEDICAL_ANTIDOTE","MEDICAL_SUNSCREEN"},new string[0]);
            AddCatalogTemplate("med_herbs","medicine/herbs","Лекарственные травы","Medicinal herbs","Heilkräuter",new string[]{"MEDICAL_PIPI","MEDICAL_ALOE","MEDICAL_AJUGA","MEDICAL_WAVULAVULA"},new string[0]);
            AddCatalogTemplate("cutting_tools","tools/cutting","Рубящие","Cutting","Schneidwerkzeuge",new string[]{"TOOLS_STONE_TOOL","TOOLS_KNIFE","TOOLS_AXE","TOOLS_MACHETTE","TOOLS_PICK"},new string[0]);
            AddCatalogTemplate("building_tools","tools/building","Строительные","Building tools","Bauwerkzeuge",new string[]{"TOOLS_HAMMER","TOOLS_HOE","TOOLS_DUCTTAPE"},new string[0]);
            AddCatalogTemplate("fishing_tools","tools/fishing","Рыболовные","Fishing gear","Angelausrüstung",new string[]{"TOOLS_FISHINGROD","TOOLS_BOBBER","TOOLS_FISHING_SPEAR"},new string[0]);
            AddCatalogTemplate("lighting_tools","tools/lighting","Свет","Lighting","Licht",new string[]{"TOOLS_TORCH","TOOLS_LANTERN","TOOLS_FLASHLIGHT","CRAFTING_FIRE_TORCH"},new string[0]);
            AddCatalogTemplate("utility_tools","tools/utility","Прочие инструменты","Utility tools","Hilfswerkzeuge",new string[]{"TOOLS_COMPASS","TOOLS_PADDLE","TOOLS_LABEL_MAKER","TOOLS_KINDLING","TOOLS_SPYGLASS"},new string[0]);
            AddCatalogTemplate("melee_weapons","weapons/melee","Копья","Spears","Speere",new string[]{"TOOLS_SPEAR","TOOLS_FISHING_SPEAR"},new string[0]);
            AddCatalogTemplate("ranged_weapons","weapons/ranged","Дальнобойное","Ranged weapons","Fernwaffen",new string[]{"TOOLS_BOW","TOOLS_SPEARGUN","TOOLS_GUN"},new string[0]);
            AddCatalogTemplate("ammunition","weapons/ammo","Стрелы","Ammunition","Munition",new string[]{"TOOLS_ARROW","TOOLS_SPEARGUN_ARROW"},new string[0]);
            AddCatalogTemplate("tool_belts","equipment/belts","Пояса","Tool belts","Werkzeuggürtel",new string[]{"CRAFTING_TOOL_BELT","CRAFTING_TOOL_BELT_POUCH_1","CRAFTING_TOOL_BELT_POUCH_2","CRAFTING_TOOL_BELT_POUCH_3"},new string[0]);
            AddCatalogTemplate("carrying_containers","equipment/containers","Фляги и канистры","Flasks and cans","Flaschen und Kanister",new string[]{"FOOD_WATER_SKIN","FOOD_COCONUT_FLASK","FOOD_WATER_BOTTLE","TOOLS_JERRYCAN"},new string[0]);
            AddCatalogTemplate("diving_equipment","equipment/diving","Для дайвинга","Diving","Tauchen",new string[]{"TOOLS_AIRTANK"},new string[0]);
            AddCatalogTemplate("navigation_equipment","equipment/navigation","Навигация","Navigation","Navigation",new string[]{"TOOLS_COMPASS","TOOLS_SPYGLASS","TOOLS_PADDLE"},new string[0]);
            AddCatalogTemplate("raft_equipment","vehicles/raft","Для плота","Raft gear","Floßzubehör",new string[]{"SCRAP_BUOYANT","TOOLS_PADDLE"},new string[0]);
            AddCatalogTemplate("motor_parts","vehicles/engines","Детали мотора","Motor parts","Motorteile",new string[]{"CRAFTING_ENGINE_PART","CRAFTING_FILTER_PART","CRAFTING_ELECTRIC_PART","CRAFTING_FUEL_PART"},new string[0]);
            AddCatalogTemplate("gyro_parts","vehicles/gyro","Для гирокоптера","Gyrocopter parts","Tragschrauber-Teile",new string[]{"CRAFTING_GYRO_PART"},new string[0]);
            AddCatalogTemplate("marine_animals","animals/sea","Морские животные","Sea animals","Meerestiere",new string[]{"ANIMALS_FISH","ANIMALS_CRAB","ANIMALS_STINGRAY","ANIMALS_SHARK"},new string[0]);
            AddCatalogTemplate("birds","animals/birds","Птицы","Birds","Vögel",new string[]{"ANIMALS_SEAGULL","ANIMALS_BAT"},new string[0]);
            AddCatalogTemplate("land_animals","animals/land","Наземные животные","Land animals","Landtiere",new string[]{"ANIMALS_BOAR","ANIMALS_HOG","ANIMALS_SNAKE"},new string[0]);
            AddCatalogTemplate("curios","collectibles/curios","Сувениры","Curios","Andenken",new string[]{"EASTEREGG_WOLLIE","EASTEREGG_DEADEX","EASTEREGG_RUBBERDUCK"},new string[0]);
            AddCatalogTemplate("trophies","collectibles/trophies","Трофеи","Trophies","Trophäen",new string[]{"TROPHY"},new string[0]);
        }
        private void LoadRuleState()
        {
            _templates.Clear(); _categoryDefinitions.Clear(); _records.Clear(); _loadedScope=""; _persistenceReady=false; _sidecarPath=null; _sidecarOriginal=null;
            RegisterBuiltInCatalog();
            // A bad external catalog must never prevent loading otherwise valid world rules.
            try
            {
                string templatePath=Path.Combine(Paths.ConfigPath,"StrandedDeepBetterLabels","templates.json");
                if(File.Exists(templatePath))
                {
                    BSTemplateCollection catalog=Core5Policy.ReadCatalog(File.ReadAllText(templatePath,Encoding.UTF8));
                    if(catalog.Templates!=null)
                        foreach(BSTemplate x in catalog.Templates)
                            if(x!=null && !String.IsNullOrEmpty(x.Id) && x.InteractiveTypes!=null && x.AttributeTypes!=null)
                                AddCatalogTemplate(x.Id,x.Category,x.RU,x.EN,x.DE,x.InteractiveTypes,x.AttributeTypes);
                    if(catalog.Categories!=null)
                        foreach(BSCategoryDefinition def in catalog.Categories)
                            if(def!=null && !String.IsNullOrEmpty(def.Id))_categoryDefinitions[def.Id]=def;
                    Logger.LogInfo("BLABELS_CATALOG_EXTERNAL_LOADED: templates="+(catalog.Templates==null?0:catalog.Templates.Count));
                }
                else Logger.LogWarning("BLABELS_CATALOG_EXTERNAL_MISSING: using built-in categories");
            }
            catch(Exception ex)
            {
                Logger.LogWarning("BLABELS_CATALOG_EXTERNAL_INVALID: using built-in categories; "+ex.Message);
                _templates.Clear();_categoryDefinitions.Clear();RegisterBuiltInCatalog();
            }
            int roots=0;foreach(string path in _categoryDefinitions.Keys)if(path.IndexOf('/')<0)roots++;
            Logger.LogInfo("BLABELS_CATALOG_READY: templates="+_templates.Count+";categories="+_categoryDefinitions.Count+";roots="+roots);
            try
            {
                // The metadata store never touches the game's data_COOP.json.
                // A generated world key needs authoritative world identity; until it exists, require an explicit per-world key.
                string key=_worldScope==null?"":(_worldScope.Value??"").Trim();
                if(key.Length<3 || key.Length>64)
                {
                    Logger.LogWarning("BLABELS_RULES_SESSION_ONLY: configure Persistence/WorldKey to a unique key for this saved world. Rule data is NOT persisted yet.");
                    return;
                }
                foreach(char ch in key) if(!(Char.IsLetterOrDigit(ch)||ch=='_'||ch=='-'))
                {
                    Logger.LogWarning("BLABELS_WORLDKEY_INVALID: use only letters/numbers/_/-");return;
                }
                _loadedScope=key;
                _sidecarPath=Path.Combine(Paths.ConfigPath,"StrandedDeepBetterLabels","Worlds",key+".json");
                if(File.Exists(_sidecarPath))
                {
                    _sidecarOriginal=File.ReadAllText(_sidecarPath,Encoding.UTF8);
                    BSRecordCollection c=Core5Policy.ReadMetadata(_sidecarOriginal,key);
                    foreach(BSRecord r in c.Records) _records.Add(r.CrateId,r);
                }
                if(_sidecarOriginal==null && File.Exists(_sidecarPath+".bak"))throw new IOException("Primary metadata missing; backup preserved; manual recovery required");
                _persistenceReady=true;
                Logger.LogInfo("BLABELS_RULES_READY: scope="+key+";count="+_records.Count+";path="+_sidecarPath);
            }
            catch(Exception ex){_persistenceReady=false;_records.Clear();Logger.LogError("BLABELS_RULES_LOAD_FAILED: "+ex.Message);}
        }
        private bool WriteRuleState()
        {
            if(!_persistenceReady || String.IsNullOrEmpty(_sidecarPath))return false;
            if (!String.Equals((_worldScope.Value ?? "").Trim(), _loadedScope, StringComparison.Ordinal)) return false;
            string staging=null;
            try
            {
                string current=File.Exists(_sidecarPath)?File.ReadAllText(_sidecarPath,Encoding.UTF8):null;
                if(!String.Equals(current,_sidecarOriginal,StringComparison.Ordinal))
                    throw new IOException("Label metadata changed externally; restart before editing");
                BSRecordCollection c=new BSRecordCollection();c.WorldKey=_loadedScope;
                List<string> ids=new List<string>(_records.Keys);ids.Sort(StringComparer.Ordinal);
                foreach(string id in ids)c.Records.Add(_records[id]);
                string serialized=Core5Policy.WriteMetadata(c);
                if(String.Equals(serialized,current,StringComparison.Ordinal))return true;
                Directory.CreateDirectory(Path.GetDirectoryName(_sidecarPath));
                staging=_sidecarPath+"."+Guid.NewGuid().ToString("N")+".tmp";
                using(FileStream stream=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    byte[] bytes=new UTF8Encoding(false).GetBytes(serialized);
                    stream.Write(bytes,0,bytes.Length);stream.Flush(true);
                }
                if(current!=null) File.Replace(staging,_sidecarPath,_sidecarPath+".bak");
                else File.Move(staging,_sidecarPath);
                string persisted=File.ReadAllText(_sidecarPath,Encoding.UTF8);
                if(!String.Equals(persisted,serialized,StringComparison.Ordinal) || !Core5Policy.SameCollection(c,Core5Policy.ReadMetadata(persisted,_loadedScope)))
                    throw new IOException("Persisted label metadata readback mismatch");
                _sidecarOriginal=persisted;
                Logger.LogInfo("BLABELS_RULES_DURABLE: scope="+_loadedScope+";count="+c.Records.Count+";path="+_sidecarPath);
                return true;
            }
            catch(Exception ex){_persistenceReady=false;Logger.LogError("BLABELS_RULES_WRITE_FAILED: "+ex);return false;}
            finally { if(staging!=null)try{File.Delete(staging);}catch{} }
        }
        private static object GetProp(object obj, string name)
        {
            if(obj==null || (name!="ReferenceId" && name!="PrefabId" && name!="CraftingType" &&
                name!="AttributeType" && name!="InteractiveType" && name!="LoadState"))return null;
            try
            {
                PropertyInfo p=obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                if(p!=null)return p.GetValue(obj,null);
                if(name=="AttributeType" || name=="InteractiveType")
                {
                    FieldInfo f=obj.GetType().GetField(name=="AttributeType"?"AttributeType":"InteractiveType",BindingFlags.Instance|BindingFlags.Public);
                    if(f!=null)return f.GetValue(obj);
                }
                if(name=="ReferenceId")
                {
                    FieldInfo f=obj.GetType().GetField("ReferenceId",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                    if(f==null)f=obj.GetType().GetField("_referenceId",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                    if(f!=null)return f.GetValue(obj);
                }
            }
            catch{}
            return null;
        }
        private string NativeCrateId(Interactive_STORAGE crate)
        {
            if(!IsVanillaCrate(crate))return null;
            object id=GetProp(crate,"ReferenceId");
            string value=id==null?null:id.ToString();
            return Core5Policy.ValidId(value)?value:null;
        }
        private bool IsVanillaCrate(Interactive_STORAGE crate)
        {
            try
            {
                if(crate==null || crate.gameObject==null || !crate.gameObject.activeInHierarchy || crate.GetType()!=typeof(Interactive_STORAGE))return false;
                object prefab=GetProp(crate,"PrefabId");
                if(prefab==null)return false;
                List<string> hierarchy=new List<string>();
                for(Transform t=crate.transform;t!=null;t=t.parent) hierarchy.Add(t.name??"");
                if(!Core5Policy.SupportedCrate(Convert.ToUInt32(prefab),hierarchy) || !HasNativeZoneParent(crate.transform))return false;
                object storage=crate.GetSlotStorage();
                return storage!=null && storage.GetType()==typeof(SlotStorage);
            }
            catch{return false;}
        }
        private static bool HasNativeZoneParent(Transform root)
        {
            // Positive native owner check. This only reads the actual Zone.SaveContainer field;
            // no zone lifecycle callbacks, streaming operations or world traversal.
            if(root==null || root.parent==null || root.parent.parent==null)return false;
            foreach(UnityEngine.Component component in root.parent.parent.GetComponents<UnityEngine.Component>())
            {
                if(component==null)continue;
                Type type=component.GetType();
                if(type.Name!="Zone" || type.Assembly!=typeof(Interactive_STORAGE).Assembly)continue;
                FieldInfo field=type.GetField("SaveContainer",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                return field!=null && System.Object.ReferenceEquals(field.GetValue(component),root.parent);
            }
            return false;
        }
        private static object GetCraftingType(IPickupable item)
        {
            if(item==null)return null;
            try
            {
                // Explicit interface implementation is possible; do not inspect localized display names for matching.
                foreach(Type iface in item.GetType().GetInterfaces())
                {
                    if(iface.Name=="IHasCraftingType")
                    {
                        PropertyInfo p=iface.GetProperty("CraftingType");if(p!=null)return p.GetValue(item,null);
                    }
                }
                return GetProp(item,"CraftingType");
            }
            catch{return null;}
        }
        private static string TypeKey(IPickupable item,bool allowProvider,uint resourcePrefab)
        {
            try
            {
                string externalName;
                string external=allowProvider?ProviderIdentity(item,"en",out externalName):null;
                if(external!=null)return external;
                object ct=GetCraftingType(item);
                if(ct==null)return null;
                object a=GetProp(ct,"AttributeType");object i=GetProp(ct,"InteractiveType");
                if(a==null||i==null)return null;
                // Stable across UI languages; game-version-scoped enum symbols for debugging.
                object pid=resourcePrefab!=0?(object)resourcePrefab:GetProp(item,"PrefabId");
                if(pid==null)return null;
                return Core5Policy.NativeTypeKey(Convert.ToUInt32(pid),Convert.ToInt32(a),Convert.ToInt32(i));
            }
            catch{return null;}
        }
        private string DisplayItem(IPickupable item,bool allowProvider)
        {
            if(item==null)return "";
            string raw="";
            try
            {
                string frameworkName;
                string language=UiLanguage()==1?"ru":UiLanguage()==2?"de":"en";
                if(allowProvider && ProviderIdentity(item,language,out frameworkName)!=null)return frameworkName;
                BaseObject b=item as BaseObject;
                if(b!=null)raw=b.DisplayName;
                if(String.IsNullOrEmpty(raw)){object ct=GetCraftingType(item);if(ct!=null)raw=ct.ToString();}
                if(String.IsNullOrEmpty(raw))return "";
                return Beam.Language.LocalizationHandlerExtensions.LocalizeMany(Beam.Language.Localization.GetLanguageHandler(),raw,' ');
            }
            catch{return raw;}
        }
        private static bool StorageIsReady(object storage)
        {
            try
            {
                object state=GetProp(storage,"LoadState");
                if(state==null)return false;
                Type ext=Type.GetType("Beam.LoadState_Ext, Assembly-CSharp");
                if(ext==null)
                    foreach(System.Reflection.Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        ext=asm.GetType("Beam.LoadState_Ext",false);
                        if(ext!=null)break;
                    }
                if(ext==null)return false;
                MethodInfo m=ext.GetMethod("IsLoaded",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
                return m!=null && (bool)m.Invoke(null,new object[]{state});
            }
            catch{return false;}
        }
        private sealed class ItemObservation
        {
            internal IPickupable Item;
            internal string Key;
        }
        private static List<ItemObservation> UnknownContents(string code,out string reason)
        {
            reason="UNKNOWN_"+code;
            return new List<ItemObservation>();
        }
        private List<ItemObservation> ReadContentsWithoutOpening(Interactive_STORAGE crate, out string reason)
        {
            List<ItemObservation> result=new List<ItemObservation>();
            reason="UNKNOWN";
            try
            {
                if(NativeCrateId(crate)==null)return UnknownContents("OWNER",out reason);
                SlotStorage slot=crate.GetSlotStorage() as SlotStorage;
                if(slot==null)return UnknownContents("SLOT",out reason);
                bool live=StorageIsReady(slot);
                if(slot.Modified && !live)return UnknownContents("MODIFIED_NOT_READY",out reason);
                FieldInfo field=AccessTools.Field(typeof(Interactive_STORAGE),"_storageData");
                if(field==null)return UnknownContents("CACHE_FIELD",out reason);
                Beam.Serialization.Json.JObject data=field.GetValue(crate) as Beam.Serialization.Json.JObject;
                Dictionary<string,uint> expected=new Dictionary<string,uint>(StringComparer.OrdinalIgnoreCase);
                bool compareCache=!slot.Modified && data!=null && !data.IsNull();
                if(compareCache)
                {
                    Beam.Serialization.Json.JObject slots=data.GetField("Slots");
                    if(slots==null || slots.IsNull() || slots.Children==null)return UnknownContents("SLOTS",out reason);
                    int groups=0, inspected=0;
                    foreach(Beam.Serialization.Json.JObject group in slots.Children)
                    {
                        if(++groups>5)return UnknownContents("GROUP_COUNT",out reason);
                        if(group==null || group.IsNull())continue; // Native sparse null group means no entries.
                        if(group.Children==null)return UnknownContents("GROUP_CHILDREN",out reason);
                        foreach(Beam.Serialization.Json.JObject itemData in group.Children)
                        {
                            string detail;
                            if(!ReadSavedLeaf(itemData,0,ref inspected,expected,result,live,out detail))return UnknownContents(detail,out reason);
                        }
                    }
                    if(!live){reason="SERIALIZED";return result;}
                }
                else if(!live)return UnknownContents("NO_CACHE_NOT_READY",out reason);
                HashSet<string> actual=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(IPickupable item in slot.GetStored())
                {
                    object idObj=GetProp(item,"ReferenceId");
                    string id=idObj==null?null:idObj.ToString();
                    if(item==null || !Core5Policy.ValidId(id) || !actual.Add(id) || actual.Count>128)return UnknownContents("LIVE_ID",out reason);
                    string key=TypeKey(item,true,0);
                    if(String.IsNullOrEmpty(key))return UnknownContents("LIVE_TYPE",out reason);
                    if(compareCache)
                    {
                        uint savedPrefab;object livePrefab=GetProp(item,"PrefabId");
                        if(livePrefab==null || !expected.TryGetValue(id,out savedPrefab) || Convert.ToUInt32(livePrefab)!=savedPrefab)return UnknownContents("LIVE_PREFAB_MISMATCH",out reason);
                    }
                    result.Add(new ItemObservation{Item=item,Key=key});
                }
                if(compareCache && !actual.SetEquals(expected.Keys))return UnknownContents("LIVE_ID_SET_MISMATCH",out reason);
                reason="LIVE";return result;
            }
            catch(Exception ex){Logger.LogWarning("BLABELS_AUTO_UNKNOWN: "+ex.Message);return UnknownContents("EXCEPTION",out reason);}
        }

        private bool ReadSavedLeaf(Beam.Serialization.Json.JObject node,int depth,ref int inspected,
            Dictionary<string,uint> expected,List<ItemObservation> result,bool live,out string detail)
        {
            detail="LEAF_STRUCTURE";
            if(node==null || node.IsNull() || depth>4 || ++inspected>512)return false;
            Beam.Serialization.Json.JObject idNode=null,prefabNode=null;
            try { idNode=node.GetField("reference");prefabNode=node.GetField("prefab"); } catch { }
            bool hasId=idNode!=null&&!idNode.IsNull(), hasPrefab=prefabNode!=null&&!prefabNode.IsNull();
            if(hasId||hasPrefab)
            {
                if(!hasId||!hasPrefab||expected.Count>=128)return false;
                string id=Beam.Serialization.Json.ExtensionMethods.GetValue<string>(idNode);
                uint prefab=Beam.Serialization.Prefabs.GetPrefabId(node);
                detail="SAVED_ID_OR_PREFAB_"+prefab;
                if(!Core5Policy.ValidId(id)||prefab==0||expected.ContainsKey(id))return false;
                expected.Add(id,prefab);
                if(!live)
                {
                    detail="UNRECOGNIZED_PREFAB_"+prefab;
                    if(!Core5Policy.KnownNativeItem(prefab))return false;
                    IPickupable pickup=Beam.Serialization.Prefabs.GetPrefab(prefab) as IPickupable;
                    if(pickup==null){detail="NO_TEMPLATE_"+prefab;return false;}
                    string key=TypeKey(pickup,false,prefab);
                    if(String.IsNullOrEmpty(key)){detail="TEMPLATE_TYPE_"+prefab;return false;}
                    result.Add(new ItemObservation{Item=pickup,Key=key});
                }
                return true;
            }
            if(node.Children==null)return false;
            bool found=false;
            foreach(Beam.Serialization.Json.JObject child in node.Children)
            { found=true;if(!ReadSavedLeaf(child,depth+1,ref inspected,expected,result,live,out detail))return false; }
            return found;
        }

        private static LabelBinding MakeItemRule(string key,string title)
        {
            LabelBinding b=new LabelBinding();b.Kind="types";b.Keys.Add(key);b.Title=title;b.Auto=true;return b;
        }
        private LabelBinding MakeTemplateRule(BSTemplate t)
        {
            LabelBinding b=new LabelBinding();b.Kind="template";b.TemplateId=t.Id;b.Title=TemplateName(t);b.Auto=true;return b;
        }
        private LabelBinding MakeCategoryRule(string path)
        {
            LabelBinding b=new LabelBinding();b.Kind="category";b.TemplateId=path;
            b.Title=CategoryShortName(path);b.Auto=true;return b;
        }
        private static bool CategoryPrefix(string path, string parent)
        {
            if(String.IsNullOrEmpty(path)||String.IsNullOrEmpty(parent))return false;
            return String.Equals(path,parent,StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(parent+"/",StringComparison.OrdinalIgnoreCase);
        }
        private static bool IsWoodTemplateId(string id)
        {
            foreach(string known in _woodTemplateIds)
                if(String.Equals(id,known,StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        private static bool TemplateBelongsToCategory(BSTemplate t,string path)
        {
            if(t==null||String.IsNullOrEmpty(path))return false;
            // Old on-disk templates.json (v0.1.0/1) used flat categories. Keep their
            // stable IDs but let the new tree match them without editing user files.
            string legacy="";
            switch((t.Id??"").ToLowerInvariant())
            {
                case "wood": case "planks": case "sticks": case "logs": legacy="materials/wood";break;
                case "stones": case "clay": legacy="materials/minerals";break;
                case "lashings": legacy="materials/fibres";break;
                case "plants": legacy="plants/leaves";break;
            }
            return (!String.IsNullOrEmpty(legacy) && CategoryPrefix(legacy,path)) || CategoryPrefix(t.Category,path);
        }
        private static string CategoryParent(string path)
        {
            if(String.IsNullOrEmpty(path))return "";
            int cut=path.LastIndexOf('/');
            return cut<0?"":path.Substring(0,cut);
        }
        private string CategoryShortName(string path)
        {
            BSCategoryDefinition def;
            if(path!=null && _categoryDefinitions.TryGetValue(path,out def))
            {
                string translated=UiLanguage()==1?def.RU:UiLanguage()==2?def.DE:def.EN;
                if(String.IsNullOrEmpty(translated))translated=def.EN;
                if(!String.IsNullOrEmpty(translated))return translated;
            }
            if(String.Equals(path,"materials/wood",StringComparison.OrdinalIgnoreCase))return T("Древесина","Wood","Holz");
            if(String.Equals(path,"materials",StringComparison.OrdinalIgnoreCase))return T("Материалы","Materials","Materialien");
            if(String.Equals(path,"plants",StringComparison.OrdinalIgnoreCase))return T("Растения","Plants","Pflanzen");
            string[] bits=(path??"").Split('/');
            return bits.Length>0?bits[bits.Length-1]:path;
        }
        private void CreateCategoryChoices(Session s)
        {
            s.Choices.Clear();s.Notice="";
            Interactive_STORAGE crate=s.Target as Interactive_STORAGE;
            if(!IsVanillaCrate(crate))
            {
                s.Notice=T("Категории доступны только для ванильных ящиков.",
                    "Categories currently require a vanilla crate.","Kategorien nur für Standardkisten.");
                return;
            }
            // Full catalog, not contents of the current crate. Browse one hierarchy
            // level at a time so both controllers can navigate the complete list.
            string parent=s.CategoryPath??"";
            if(parent.Length>0)
            {
                s.Choices.Add(new LabelChoice{
                    Label=T("◀ НАЗАД","◀ BACK","◀ ZURÜCK"),
                    OpensSubcategory=true,CategoryPath=CategoryParent(parent)});
                s.Choices.Add(new LabelChoice{
                    Label=T("✓ ВСЯ КАТЕГОРИЯ: ","✓ ALL: ","✓ ALLE: ")+CategoryShortName(parent),
                    InsertText=CategoryShortName(parent),Rule=MakeCategoryRule(parent)});
            }
            List<string> children=new List<string>();
            foreach(string path in _categoryDefinitions.Keys)
                if(!String.IsNullOrEmpty(path) &&
                   String.Equals(CategoryParent(path),parent,StringComparison.OrdinalIgnoreCase))
                    children.Add(path);
            children.Sort(delegate(string a,string b) {
                return StringComparer.CurrentCultureIgnoreCase.Compare(CategoryShortName(a),CategoryShortName(b));
            });
            foreach(string path in children)
            {
                bool nested=false;
                foreach(string candidate in _categoryDefinitions.Keys)
                    if(!String.Equals(candidate,path,StringComparison.OrdinalIgnoreCase) &&
                       String.Equals(CategoryParent(candidate),path,StringComparison.OrdinalIgnoreCase))
                    { nested=true;break; }
                s.Choices.Add(new LabelChoice{
                    Label=CategoryShortName(path)+(nested?"  ▶":""),
                    InsertText=CategoryShortName(path),
                    OpensSubcategory=nested,CategoryPath=path,
                    Rule=MakeCategoryRule(path)});
            }
            Logger.LogInfo("BLABELS_CATEGORY_MENU: playerId="+s.PlayerId+
                ";path="+(parent.Length>0?parent:"ROOT")+";choices="+s.Choices.Count);
            if(s.Choices.Count==0)s.Notice=T("Нет категорий.","No categories available.","Keine Kategorien verfügbar.");
        }
        private string TemplateName(BSTemplate t)
        {
            int language=UiLanguage();return language==1&&!String.IsNullOrEmpty(t.RU)?t.RU:language==2&&!String.IsNullOrEmpty(t.DE)?t.DE:!String.IsNullOrEmpty(t.EN)?t.EN:t.Id;
        }
        private void CreateSuggestions(Session s)
        {
            s.Choices.Clear();
            s.Notice = "";
            Interactive_STORAGE crate = s.Target as Interactive_STORAGE;
            if (!IsVanillaCrate(crate))
            {
                s.Notice = T("Автомаркировка доступна для ванильных ящиков.",
                    "Automatic labels support vanilla crates.", "Auto-Etiketten nur für Standardkisten.");
                return;
            }
            string reason;
            List<ItemObservation> contents = ReadContentsWithoutOpening(crate, out reason);
            if (reason != "LIVE" && reason != "SERIALIZED")
            {
                s.Notice = T("Не удалось прочитать содержимое без открытия. Выберите категорию или откройте ящик обычным способом.",
                    "Cannot read contents without opening. Choose a category or open the crate normally.",
                    "Inhalt nicht lesbar. Kategorie wählen oder Kiste normal öffnen.");
                Logger.LogInfo("BLABELS_AUTO_CONTENT_UNAVAILABLE: reason=" + reason + "; playerId=" + s.PlayerId+";ref="+s.TargetId);
                return;
            }
            Logger.LogInfo("BLABELS_AUTO_CONTENT_READY: reason="+reason+";count="+contents.Count+";ref="+s.TargetId);
            HashSet<string> seen = new HashSet<string>();
            foreach (ItemObservation item in contents)
            {
                string key = item.Key;
                if (String.IsNullOrEmpty(key)) { s.Choices.Clear(); return; }
                if (!seen.Add(key)) continue;
                LabelChoice c = new LabelChoice();
                c.Label = DisplayItem(item.Item,reason=="LIVE");
                c.InsertText = c.Label;
                if (String.IsNullOrWhiteSpace(c.InsertText)) { s.Choices.Clear(); s.Notice=T("Название предмета неизвестно.","Item name unknown.","Gegenstandsname unbekannt."); return; }
                c.Rule = MakeItemRule(key, c.InsertText);
                s.Choices.Add(c);
            }
            if (s.Choices.Count == 0)
            {
                s.Notice = T("В ящике нет распознаваемых предметов. Можно выбрать Категории.",
                    "No identifiable items. Choose Categories.", "Keine erkennbaren Gegenstände. Kategorien wählen.");
            }
        }
        private void ChooseLabel(Session s,LabelChoice choice)
        {
            if(choice==null||choice.Rule==null)return;
            s.Buffer=String.IsNullOrEmpty(choice.InsertText)?choice.Label:choice.InsertText;
            s.PendingBinding=choice.Rule;
            s.Edited=true;
            s.Notice=Core5Policy.ValidName(s.Buffer)?T("Название и метка выбраны.","Name and label selected.","Name und Etikett ausgewählt."):
                T("Сократите или исправьте название перед подтверждением.","Edit the name before confirming.","Name vor Bestätigung bearbeiten.");
        }
        private void DoAutoName(Session s)
        {
            CreateSuggestions(s);
            Interactive_STORAGE crate = s.Target as Interactive_STORAGE;
            if (s.Choices.Count > 0 && IsVanillaCrate(crate))
            {
                string id = NativeCrateId(crate);
                BSRecord r;
                if (id != null && _records.TryGetValue(id, out r) && r.Binding != null &&
                    String.Equals(r.LastNativeName, crate.DisplayName, StringComparison.Ordinal))
                {
                    LabelBinding binding = FromStored(r.Binding);
                    if (binding.Kind == "template")
                    {
                        foreach (BSTemplate t in _templates)
                            if (t.Id == binding.TemplateId)
                            { ChooseLabel(s, new LabelChoice { Label = TemplateName(t), InsertText = TemplateName(t), Rule = binding }); return; }
                    }
                    if (binding.Kind == "category")
                    {
                        ChooseLabel(s, new LabelChoice { Label = CategoryName(binding.TemplateId),
                            InsertText = CategoryShortName(binding.TemplateId), Rule = binding });
                        return;
                    }
                }
            }
            // Only an unambiguous single type can be applied automatically.
            // In a mixed crate, show all discovered types and let the player choose.
            if (s.Choices.Count == 1)
            {
                LabelChoice chosen = s.Choices[0];
                // Prefer a proper plural label from known templates, but keep its exact type key.
                foreach (BSTemplate t in _templates)
                {
                    // Matching purely by displayed text is not sufficient to bind a storage rule.
                    if (String.Equals(TemplateName(t), chosen.InsertText, StringComparison.OrdinalIgnoreCase))
                    { chosen.InsertText = TemplateName(t); break; }
                }
                ChooseLabel(s, chosen);
                s.ChooserOpen = false;
                s.Focus = "auto";
            }
            else
            {
                s.ChooserMode = "content";
                s.ChoicePage = 0;
                s.ChooserOpen = s.Choices.Count > 1;
                s.Focus = s.ChooserOpen ? "choice:0" : "auto";
            }
        }
        private string CategoryName(string key)
        {
            if(String.IsNullOrEmpty(key))return T("Другое","Other","Sonstiges");
            string prefix="";
            List<string> names=new List<string>();
            foreach(string part in key.Split('/'))
            {
                if(String.IsNullOrEmpty(part))continue;
                prefix=prefix.Length==0?part:prefix+"/"+part;
                names.Add(CategoryShortName(prefix));
            }
            return String.Join(" / ",names.ToArray());
        }
        private static BSBinding ToStored(LabelBinding b)
        {
            BSBinding x=new BSBinding();x.Kind=b.Kind;x.TemplateId=b.TemplateId;x.ItemKeys=b.Keys.ToArray();x.Title=b.Title;x.IsAuto=b.Auto;return x;
        }
        private static LabelBinding FromStored(BSBinding b)
        {
            LabelBinding x=new LabelBinding();x.Kind=b.Kind;x.TemplateId=b.TemplateId;x.Title=b.Title;x.Auto=b.IsAuto;
            if(b.ItemKeys!=null)x.Keys.AddRange(b.ItemKeys);return x;
        }
        private static string Normalize(string text)
        {
            return (text??"").Trim().ToUpperInvariant().Replace('Ё','Е');
        }
        private LabelBinding RecognizeManual(Session s)
        {
            // Do not depend on whichever chooser the user most recently opened.
            // Match built-in templates and category names in each supported language;
            // ambiguous words deliberately remain free text, never an unsafe filter.
            List<LabelBinding> matches=new List<LabelBinding>();
            string query=Normalize(s.Buffer);
            foreach(BSTemplate t in _templates)
            {
                if(t==null)continue;
                if(Normalize(t.RU)==query || Normalize(t.EN)==query || Normalize(t.DE)==query)
                    matches.Add(MakeTemplateRule(t));
            }
            // Category names are recognized when typed manually, too.
            HashSet<string> paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(BSTemplate t in _templates)
            {
                if(t==null||String.IsNullOrEmpty(t.Category))continue;
                string[] bits=t.Category.Split('/');string prefix="";
                foreach(string bit in bits)
                {
                    if(String.IsNullOrEmpty(bit))continue;
                    prefix=prefix.Length==0?bit:prefix+"/"+bit;paths.Add(prefix);
                }
                if(IsWoodTemplateId(t.Id))paths.Add("materials/wood");
            }
            foreach(string path in paths)
            {
                string canonical=CategoryShortName(path);
                if(Normalize(canonical)==query)matches.Add(MakeCategoryRule(path));
            }
            return matches.Count==1?matches[0]:null;
        }
        private void CommitBinding(Session s)
        {
            Interactive_STORAGE crate=s.Target as Interactive_STORAGE;
            string id=NativeCrateId(crate);
            if(id==null)return;
            LabelBinding chosen=s.PendingBinding??RecognizeManual(s);
            BSRecord previous;
            bool hadPrevious=_records.TryGetValue(id,out previous);
            if(chosen==null)
            {
                if(!hadPrevious)return;
                _records.Remove(id);
                if(WriteRuleState())Logger.LogInfo("BLABELS_RULE_REMOVED_FOR_MANUAL_NAME: playerId="+s.PlayerId+";id="+id);
                else { _records[id]=previous; Logger.LogWarning("BLABELS_RULE_NOT_DURABLE: id="+id); }
                return;
            }
            BSRecord record=new BSRecord();record.CrateId=id;record.LastNativeName=crate.DisplayName;
            record.Binding=ToStored(chosen);
            if(hadPrevious && Core5Policy.SameRecord(previous,record) && _persistenceReady)return;
            _records[id]=record;
            if(WriteRuleState())Logger.LogInfo("BLABELS_RULE_COMMITTED: playerId="+s.PlayerId+";kind="+chosen.Kind+";id="+id);
            else
            {
                if(hadPrevious)_records[id]=previous;else _records.Remove(id);
                Logger.LogWarning("BLABELS_RULE_NOT_DURABLE: id="+id+";native name may have changed");
            }
        }
    }
}
