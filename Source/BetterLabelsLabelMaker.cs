// Better Labels 1.0.2: native language selection fix; input capture unchanged.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using Rewired;
using UnityEngine;
using Beam;
using Beam.UI;
using Beam.Crafting;

namespace Bamex.StrandedDeep.BetterLabels
{
    [BepInPlugin("com.bamex.strandeddeep.betterlabels", "Better Labels", "1.0.2")]
    [BepInDependency("com.bamex.strandeddeep.modsettings", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed partial class BetterLabelsPlugin : BaseUnityPlugin
    {
        private const string PatchId = "com.bamex.strandeddeep.betterlabels.patch";
        private const int CoopTwoGameMode = 1; // Verified in game IL for local Coop_2.
        private const int UiConfirm = 30;
        private const int UiCancel = 31;
        private const int UiHorizontal = 32;
        private const int UiVertical = 33;
        private const int UiEscape = 39;
        private const int MaximumUtf16Length = 20;

        private static BetterLabelsPlugin _instance;
        private static bool _duplicateDetected;
        private Harmony _harmony;
        private bool _armed;
        // Immutable runtime snapshot of the global flag. The UI may change the
        // configured value, but Harmony hooks change ONLY after a full restart.
        private bool _modActiveOnBoot;
        private float _nextAutoArmCheck;
        private bool _autoArmFaulted;
        private int _autoArmReadyChecks;
        private float _nextAutoArmDiagnostic;
        private readonly Dictionary<int, Session> _sessions = new Dictionary<int, Session>();
        // The hardware keyboard is shared; only the last selected player owns it.
        private int _physicalKeyboardOwner = -1;
        private readonly InputCapture<Rewired.Player> _inputCapture = new InputCapture<Rewired.Player>();

        private sealed class HitControl
        {
            internal string Id;
            internal Rect Rect;
            internal HitControl(string id, Rect rect) { Id = id; Rect = rect; }
        }

        private sealed class MapLease
        {
            internal ControllerMap Map;
            internal bool Previous;
            internal bool ChangedTo;
        }

        private sealed class Session
        {
            internal IPlayer Player;
            internal int PlayerId;
            internal string TargetId;
            internal int TargetInstance;
            internal bool SemanticCrate;
            internal Rewired.Player Input;
            internal BaseObject Target;
            internal string NameAtOpen;
            internal string Buffer;
            internal bool Edited;
            internal int Cursor;
            internal int Language;
            internal float NextDirection;
            internal readonly List<string> Keys = new List<string>();
            internal readonly List<HitControl> FocusControls = new List<HitControl>();
            internal string Focus = "auto";
            internal bool KeyboardExpanded;
            internal bool ChooserOpen;
            internal string ChooserMode = "content"; // content or categories
            internal string CategoryPath = ""; // root when empty; independent for each player
            internal int ChoicePage;
            internal readonly List<LabelChoice> Choices = new List<LabelChoice>();
            internal LabelBinding PendingBinding;
            internal string Notice = "";
            internal string InitialLocalized;
            internal bool NeedsFieldFocus;
            internal string CategoryHoldKey;
            internal float CategoryHoldStart;
            internal bool CategoryHoldTriggered;
            internal string MouseHoldKey;
            internal float MouseHoldStart;
            internal bool MouseHoldConsumed;

            internal readonly List<MapLease> Maps = new List<MapLease>();
        }

        private void Awake()
        {
            if (!System.Object.ReferenceEquals(_instance, null))
            {
                _duplicateDetected = true;
                Logger.LogError("BLABELS_CONFLICT: duplicate component; restart with one plugin");
                return;
            }
            try { AssertExclusive(); }
            catch (Exception ex) { Logger.LogError("BLABELS_CONFLICT: " + ex.Message); return; }
            _instance = this;
            InitConfig();
            _modActiveOnBoot = _modEnabledConfig.Value;
            Logger.LogInfo("BLABELS_AWAKE: deferred labels only; active=" + _modActiveOnBoot);
        }

        private void Update()
        {
            if (!System.Object.ReferenceEquals(_instance, this)) return;
            if (_duplicateDetected)
            {
                if (_armed) Disarm();
                RemoveLabelSettings();
                _modActiveOnBoot = false;
                _autoArmFaulted = true;
                return;
            }
            UpdateLabelSettings();
            if (!_modActiveOnBoot) return;
            if (_armed && !IsLocalTwoPlayerWorld())
            {
                Disarm();
                _autoArmReadyChecks = 0;
            }
            AutoArmWhenReady();
            if (_sessions.Count == 0) return;
            List<Session> active = new List<Session>(_sessions.Values);
            foreach (Session s in active)
            {
                if (!_sessions.ContainsKey(s.PlayerId)) continue;
                try { UpdateSession(s); }
                catch (Exception ex)
                {
                    Logger.LogError("BLABELS_SESSION_ERROR: playerId=" + s.PlayerId + "; " + ex.GetType().Name + ": " + ex.Message);
                    Finish(s, false);
                }
            }
        }

        // Two successive ready polls before explicit, bounded Harmony registration.
        private void AutoArmWhenReady()
        {
            if (_armed || _autoArmFaulted || _autoArm == null || !_autoArm.Value) return;
            if (Time.realtimeSinceStartup < _nextAutoArmCheck) return;
            _nextAutoArmCheck = Time.realtimeSinceStartup + 2.5f;
            try
            {
                UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (!scene.isLoaded || String.IsNullOrEmpty(scene.name))
                {
                    _autoArmReadyChecks = 0;
                    return;
                }
                if (scene.name.IndexOf("Boot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    scene.name.IndexOf("Loading", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _autoArmReadyChecks = 0;
                    return;
                }

                // IsLocalTwoPlayerWorld checks actual Game.Mode, PlayerRegistry,
                // both PlayerUI + cameras, and Rewired. Main Menu alone is NOT readiness.
                if (!IsLocalTwoPlayerWorld())
                {
                    _autoArmReadyChecks = 0;
                    if (Time.realtimeSinceStartup >= _nextAutoArmDiagnostic)
                    {
                        _nextAutoArmDiagnostic = Time.realtimeSinceStartup + 30f;
                        Logger.LogInfo("BLABELS_AUTOARM_WAIT_PLAYERS: activeScene=" + scene.name);
                    }
                    return;
                }

                _autoArmReadyChecks++;
                if (_autoArmReadyChecks < 2)
                {
                    Logger.LogInfo("BLABELS_AUTOARM_READY_CHECK: activeScene=" + scene.name + ";checks=1/2");
                    return;
                }
                Logger.LogInfo("BLABELS_AUTOARM_WORLD_READY: activeScene=" + scene.name + ";checks=2/2");
                Arm();
            }
            catch (Exception ex)
            {
                _autoArmReadyChecks = 0;
                _autoArmFaulted = true;
                Logger.LogError("BLABELS_AUTOARM_CHECK_FAILED: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private bool IsLocalTwoPlayerWorld()
        {
            try
            {
                if ((int)Game.Mode != CoopTwoGameMode) return false;
                if (PlayerRegistry.AllPlayers == null || PlayerRegistry.AllPlayers.Count != 2) return false;
                bool seenP1=false,seenP2=false;
                Rewired.Player firstInput=null;
                if (!ReInput.isReady) return false;
                foreach (IPlayer player in PlayerRegistry.AllPlayers)
                {
                    if (player == null || player.PlayerUI == null || player.Input == null ||
                        player.PlayerCamera == null || player.PlayerCamera.Camera == null) return false;
                    if (player.Id==0 && !seenP1) seenP1=true;
                    else if(player.Id==1 && !seenP2) seenP2=true;
                    else return false;
                    if(firstInput==null) firstInput=player.Input;
                    else if(System.Object.ReferenceEquals(firstInput,player.Input)) return false;
                }
                return seenP1 && seenP2;
            }
            catch { return false; }
        }

        // Chainloader catches GUID conflicts even after a legacy assembly is renamed.
        // Loaded assembly identity/type checks cover unregistered legacy or duplicate copies.
        private void AssertExclusive()
        {
            if (_duplicateDetected || BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("bamex.strandeddeep.betterstorage.preview"))
                throw new InvalidOperationException("Legacy or duplicate label plugin detected; exclusive replacement required");
            if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.bamex.strandeddeep.betterlabels"))
            {
                BaseUnityPlugin registered = BepInEx.Bootstrap.Chainloader.PluginInfos["com.bamex.strandeddeep.betterlabels"].Instance;
                if (!System.Object.ReferenceEquals(registered, null) && !System.Object.ReferenceEquals(registered, this))
                    throw new InvalidOperationException("Another instance owns the Better Labels GUID");
            }
            Assembly own = typeof(BetterLabelsPlugin).Assembly;
            foreach (Assembly other in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (other == own) continue;
                string name = other.GetName().Name;
                if (Core5Policy.ConflictingAssemblyName(name) ||
                    other.GetType("Bamex.StrandedDeep.Research.BetterStoragePreview", false) != null ||
                    other.GetType(typeof(BetterLabelsPlugin).FullName, false) != null)
                    throw new InvalidOperationException("Conflicting label assembly: " + name);
            }
        }

        private void Arm()
        {
            if (!_modActiveOnBoot)
            {
                Logger.LogWarning("BLABELS_ARM_REFUSED: globally disabled until next restart");
                return;
            }
            if (_armed) { Logger.LogInfo("BLABELS_ALREADY_ARMED"); return; }
            if (!IsLocalTwoPlayerWorld())
            {
                Logger.LogWarning("BLABELS_ARM_REFUSED: load local split-screen world with both players first");
                return;
            }
            try
            {
                MethodInfo target = AccessTools.Method(typeof(LabelmakerController), "Show", new Type[] { typeof(IBase) });
                MethodInfo prefix = AccessTools.Method(typeof(BetterLabelsPlugin), "ShowPrefix");
                if (target == null || prefix == null) throw new InvalidOperationException("Show/Prefix method not found");
                AssertExclusive();
                LoadRuleState();
                _harmony = new Harmony(PatchId);
                _harmony.Patch(target, new HarmonyMethod(prefix));
                InstallInputGate("GetButton", typeof(int), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetButton", typeof(string), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetButtonDown", typeof(int), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetButtonDown", typeof(string), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetButtonUp", typeof(int), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetButtonUp", typeof(string), "InputButtonPrefix", typeof(bool));
                InstallInputGate("GetAxis", typeof(int), "InputAxisPrefix", typeof(float));
                InstallInputGate("GetAxis", typeof(string), "InputAxisPrefix", typeof(float));
                _armed = true;
                Logger.LogInfo("BLABELS_INPUT_GATE_READY: eight action getter overloads");
                Logger.LogInfo("BLABELS_ARMED: Show(IBase) prefix installed after world readiness");
            }
            catch (Exception ex)
            {
                Logger.LogError("BLABELS_ARM_FAILED: " + ex);
                if (_harmony != null) { try { _harmony.UnpatchSelf(); } catch { } }
                _harmony = null;
                _armed = false;
                _autoArmFaulted = true;
            }
        }

        private void Disarm()
        {
            FinishAll(false);
            _inputCapture.Clear();
            if (_harmony != null)
            {
                try { _harmony.UnpatchSelf(); }
                catch (Exception ex) { Logger.LogWarning("BLABELS_UNPATCH_WARNING: " + ex.Message); }
            }
            _harmony = null;
            _armed = false;
            Logger.LogInfo("BLABELS_DISARMED");
        }

        // true = run vanilla Show; false = suppress it for our isolated local-coop session.
        private static bool ShowPrefix(LabelmakerController __instance, IBase __0)
        {
            BetterLabelsPlugin plugin = _instance;
            if (plugin == null || !plugin._armed) return true;
            bool local = false;
            try
            {
                if (!plugin.IsLocalTwoPlayerWorld()) return true;
                local = true;
                IPlayer owner = __instance == null ? null : __instance.Player;
                if (owner == null || (owner.Id != 0 && owner.Id != 1)) return false;
                BaseObject target = __0 as BaseObject;
                if (target == null || target.gameObject == null || !target.gameObject.activeInHierarchy) return false;
                string targetId = RenameTargetId(target);
                if (!plugin.IsCurrentPlayer(owner, owner.Input)) return false;

                if (plugin._sessions.ContainsKey(owner.Id))
                {
                    plugin.Logger.LogWarning("BLABELS_ALREADY_EDITING: playerId=" + owner.Id);
                    return false;
                }
                foreach (Session opened in plugin._sessions.Values)
                {
                    if (Core5Policy.SameTarget(opened.TargetId, targetId) || System.Object.ReferenceEquals(opened.Target, target) ||
                        (opened.Target != null && opened.Target.GetInstanceID() == target.GetInstanceID()))
                    {
                        plugin.Logger.LogWarning("BLABELS_TARGET_BUSY: playerId=" + owner.Id + "; another session edits this target");
                        return false;
                    }
                }
                if (plugin.BeginSession(owner, target)) return false;
                // Once armed in local coop, never fall back to the vanilla global dialogue.
                // If our session fails, keep the player free and log; Disarm restores vanilla behaviour.
                plugin.Logger.LogWarning("BLABELS_SESSION_OPEN_REFUSED: playerId=" + owner.Id);
                return false;
            }
            catch (Exception ex)
            {
                plugin.Logger.LogError("BLABELS_PREFIX_ERROR: " + ex);
                // Do not disrupt existing independent sessions or open native global dialogue.
                return !local;
            }
        }

        private bool IsCurrentPlayer(IPlayer owner, Rewired.Player input)
        {
            if (owner == null || input == null || PlayerRegistry.AllPlayers == null) return false;
            foreach (IPlayer player in PlayerRegistry.AllPlayers)
                if (System.Object.ReferenceEquals(player, owner) && System.Object.ReferenceEquals(player.Input, input)) return true;
            return false;
        }

        // Native Show already determines whether a target can be renamed. Manual editing is
        // presentation only, independent of physical storage ownership. A runtime identity
        // is sufficient for a non-saveable target; a known persistent identity must remain stable.
        private static string RenameTargetId(BaseObject target)
        {
            object id=GetProp(target,"ReferenceId");
            string value=id==null?null:id.ToString();
            return Core5Policy.ValidId(value)?value:null;
        }
        private static bool TargetStillCurrent(Session s)
        {
            return s.Target!=null && s.Target.gameObject!=null && s.Target.gameObject.activeInHierarchy &&
                s.Target.GetInstanceID()==s.TargetInstance &&
                String.Equals(RenameTargetId(s.Target),s.TargetId,StringComparison.OrdinalIgnoreCase);
        }
        private bool BeginSession(IPlayer owner, BaseObject target)
        {
            if (owner == null || target == null || _sessions.ContainsKey(owner.Id)) return false;
            if (MainMenuPresenter.Instance == null || MainMenuPresenter.Instance.IsGamePaused) return false;
            Rewired.Player rw = owner.Input;
            if (rw == null || !ReInput.isReady || owner.PlayerUI == null) return false;

            Session next = new Session();
            next.Player = owner;
            next.PlayerId = owner.Id;
            next.TargetId = RenameTargetId(target);
            next.TargetInstance = target.GetInstanceID();
            next.SemanticCrate = NativeCrateId(target as Interactive_STORAGE)!=null;
            if (!IsCurrentPlayer(owner, rw)) return false;
            next.Input = rw;
            next.Target = target;
            next.NameAtOpen = target.DisplayName ?? "";
            string presentation = next.NameAtOpen;
            try
            {
                presentation = Beam.Language.LocalizationHandlerExtensions.LocalizeMany(
                    Beam.Language.Localization.GetLanguageHandler(), presentation, ' ');
            }
            catch { /* Name is still editable if localization service is unavailable. */ }
            if (presentation == null) presentation = "";
            next.Buffer = presentation; // Do not silently truncate existing names; validation applies only to new input.
            next.Language = StoredLanguage(owner.Id);
            next.KeyboardExpanded = StoredKeyboardExpanded(owner.Id);
            next.Cursor = 0;
            next.InitialLocalized = next.Buffer;
            next.Focus = next.SemanticCrate ? "auto" : "keyboard";
            next.NeedsFieldFocus = true;
            int previousKeyboardOwner = _physicalKeyboardOwner;
            try
            {
                // Keep the donor UI map categories, but use an independent action-read gate.
                MaintainMaps(next);
                RebuildKeys(next);
                // Delay serialized prefab preview until player explicitly presses Auto.
                next.NextDirection = Time.realtimeSinceStartup + 0.20f;
                if (!_inputCapture.Acquire(next.PlayerId, rw)) throw new InvalidOperationException("Input capture unavailable");
                _sessions.Add(owner.Id, next);
                _physicalKeyboardOwner = owner.Id;
                Logger.LogInfo("BLABELS_SESSION_OPEN: playerId=" + owner.Id + "; target=" + target.GetInstanceID()
                    + "; ref=" + next.TargetId + "; semantic=" + next.SemanticCrate + "; changedOwnerMaps=" + next.Maps.Count);
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError("BLABELS_SESSION_OPEN_FAILED: " + ex);
                _sessions.Remove(next.PlayerId);
                _inputCapture.Release(next.PlayerId, rw, Time.frameCount);
                _physicalKeyboardOwner = previousKeyboardOwner;
                RestoreMaps(next);
                return false;
            }
        }

        private void UpdateSession(Session s)
        {
            if (s == null) return;
            if (s.Player == null || s.Target == null || !IsLocalTwoPlayerWorld() || !IsCurrentPlayer(s.Player, s.Input) ||
                !TargetStillCurrent(s)) { Finish(s,false); return; }
            if(s.SemanticCrate && NativeCrateId(s.Target as Interactive_STORAGE)==null) { Finish(s,false); return; }
            if (MainMenuPresenter.Instance == null || MainMenuPresenter.Instance.IsGamePaused) { Finish(s,false); return; }
            Rewired.Player p = s.Input;
            if (p == null || !ReInput.isReady) { Finish(s,false); return; }
            MaintainMaps(s);
            if (ReadEditorButton(p, UiCancel, 1) || ReadEditorButton(p, UiEscape, 1))
            {
                if (s.ChooserOpen) { s.ChooserOpen=false; s.Focus=s.ChooserMode=="categories"?"categories":"auto"; }
                else if (s.KeyboardExpanded && s.Focus.StartsWith("key:")) { s.KeyboardExpanded=false; SaveUiPrefs(s); s.Focus="keyboard"; }
                else Finish(s,false);
                return;
            }
            // In the category chooser: tap confirms a whole category, long-press drills in.
            // Delay category selection until release so the long press never also renames.
            if (ReadEditorButton(p, UiConfirm, 1))
            {
                if (s.ChooserOpen && s.ChooserMode == "categories" && s.Focus.StartsWith("choice:"))
                {
                    s.CategoryHoldKey = s.Focus;
                    s.CategoryHoldStart = Time.realtimeSinceStartup;
                    s.CategoryHoldTriggered = false;
                }
                else ActivateFocus(s, s.Focus);
                return;
            }
            if (!String.IsNullOrEmpty(s.CategoryHoldKey))
            {
                if (ReadEditorButton(p, UiConfirm, 0))
                {
                    if (!s.CategoryHoldTriggered && Time.realtimeSinceStartup - s.CategoryHoldStart >= 0.55f)
                        s.CategoryHoldTriggered = DrillCategoryChoice(s, s.CategoryHoldKey);
                    return; // Don't move the selection while the button is held.
                }
                if (ReadEditorButton(p, UiConfirm, 2))
                {
                    string held = s.CategoryHoldKey;
                    bool drilled = s.CategoryHoldTriggered;
                    s.CategoryHoldKey = null;
                    s.CategoryHoldTriggered = false;
                    if (!drilled) ActivateFocus(s, held);
                    return;
                }
                // A controller disconnect or focus loss must not retain a stale hold.
                s.CategoryHoldKey = null;
                s.CategoryHoldTriggered = false;
            }
            if (Time.realtimeSinceStartup >= s.NextDirection)
            {
                float x = ReadEditorAxis(p, UiHorizontal);
                float y = ReadEditorAxis(p, UiVertical);
                int dx = x > 0.55f ? 1 : x < -0.55f ? -1 : 0;
                int dy = y > 0.55f ? -1 : y < -0.55f ? 1 : 0;
                if (dx != 0 || dy != 0) { MoveFocus(s,dx,dy); s.NextDirection=Time.realtimeSinceStartup+0.16f; }
            }
        }

        private void MoveFocus(Session s, int dx, int dy)
        {
            HitControl from=null;
            foreach (HitControl h in s.FocusControls) if (h.Id == s.Focus) { from=h;break; }
            if (from==null) { if(s.FocusControls.Count>0)s.Focus=s.FocusControls[0].Id;return; }
            float sx=from.Rect.center.x, sy=from.Rect.center.y;
            HitControl chosen=null;
            float best=float.MaxValue;
            foreach(HitControl h in s.FocusControls)
            {
                if(h==from)continue;
                float vx=h.Rect.center.x-sx, vy=h.Rect.center.y-sy;
                if(dx>0&&vx<=1 || dx<0&&vx>=-1 || dy>0&&vy<=1 || dy<0&&vy>=-1)continue;
                float primary=(dx!=0?Mathf.Abs(vx):Mathf.Abs(vy));
                float secondary=(dx!=0?Mathf.Abs(vy):Mathf.Abs(vx));
                float cost=primary+secondary*2.3f;
                if(cost<best){best=cost;chosen=h;}
            }
            if(chosen!=null)s.Focus=chosen.Id;
        }

        private void RebuildKeys(Session s)
        {
            s.Keys.Clear();
            string letters = s.Language == 1
                ? "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ"
                : s.Language == 2 ? "ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÜß" : "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            foreach (char ch in letters) s.Keys.Add(ch.ToString());
            foreach (char ch in "0123456789") s.Keys.Add(ch.ToString());
            s.Keys.Add("SPACE");
            s.Keys.Add("DEL");
            s.Keys.Add("LANG");
            s.Keys.Add("OK");
            s.Keys.Add("CANCEL");
            if (s.Cursor >= s.Keys.Count) s.Cursor = 0;
        }

        private void ActivateKey(Session s, int index)
        {
            if (s == null || index < 0 || index >= s.Keys.Count) return;
            string key = s.Keys[index];
            if (key == "OK") { Finish(s, true); return; }
            if (key == "CANCEL") { Finish(s, false); return; }
            if (key == "LANG")
            {
                s.Language = (s.Language + 1) % 3;
                SaveUiPrefs(s);
                s.Cursor = 0;
                RebuildKeys(s);
                return;
            }
            if (key == "DEL")
            {
                if (s.Buffer.Length > 0) { s.Buffer = Core5Policy.DeleteLast(s.Buffer); s.Edited = true; s.PendingBinding=null; }
                return;
            }
            if (key == "SPACE") key = " ";
            if (s.Buffer.Length + key.Length <= MaximumUtf16Length) { s.Buffer += key; s.Edited = true; s.PendingBinding=null; }
        }

        private static bool ValidName(string value)
        {
            return Core5Policy.ValidName(value);
        }

        private void Finish(Session s, bool requestedCommit)
        {
            if (s == null) return;
            Session current;
            if (!_sessions.TryGetValue(s.PlayerId, out current) || !System.Object.ReferenceEquals(current, s)) return;
            bool willCommit = false;
            if (requestedCommit && s.Edited && !ValidName(s.Buffer))
            {
                s.Notice="Invalid name or more than 20 UTF-16 characters. Edit before confirming.";
                return;
            }
            int blockedReads = _inputCapture.BlockedReads(s.PlayerId);
            _inputCapture.Release(s.PlayerId, s.Input, Time.frameCount);
            _sessions.Remove(s.PlayerId);
            // Always release the input lease, including exceptions in native readback.
            try
            {
                if (requestedCommit && s.Edited && s.Target != null)
                {
                    bool supported = TargetStillCurrent(s) && (!s.SemanticCrate || NativeCrateId(s.Target as Interactive_STORAGE)!=null);
                    bool ownerCurrent = IsLocalTwoPlayerWorld() && IsCurrentPlayer(s.Player, s.Input);
                    willCommit = Core5Policy.ShouldCommit(requestedCommit,s.Edited,supported,ownerCurrent,
                        s.NameAtOpen,s.Target.DisplayName??"",s.InitialLocalized,s.Buffer,s.PendingBinding!=null);
                }
                if (willCommit)
                {
                    if (!String.Equals(s.Target.DisplayName, s.Buffer, StringComparison.Ordinal))
                        LabelmakerController.RenameAction(s.Target, s.Buffer);
                    Logger.LogInfo("BLABELS_COMMIT_REQUESTED: playerId=" + s.PlayerId + "; target=" + s.Target.GetInstanceID());
                    if (String.Equals(s.Target.DisplayName, s.Buffer, StringComparison.Ordinal))
                    {
                        Logger.LogInfo("BLABELS_RENAME_CONFIRMED: playerId="+s.PlayerId+";ref="+s.TargetId+";semantic="+s.SemanticCrate);
                        if(s.SemanticCrate) CommitBinding(s);
                    }
                    else { willCommit=false; Logger.LogWarning("BLABELS_RENAME_READBACK_UNKNOWN: metadata not written"); }
                }
            }
            catch (Exception ex) { willCommit=false; Logger.LogError("BLABELS_COMMIT_ERROR: " + ex); }
            finally
            {
                RestoreMaps(s);
                if (_physicalKeyboardOwner == s.PlayerId)
                {
                    _physicalKeyboardOwner = -1;
                    foreach (Session other in _sessions.Values) { _physicalKeyboardOwner = other.PlayerId; other.NeedsFieldFocus = true; break; }
                }
            }
            Logger.LogInfo("BLABELS_INPUT_GATE_RELEASED: playerId=" + s.PlayerId + "; blockedReads=" + blockedReads);
            Logger.LogInfo(willCommit ? "BLABELS_SESSION_CLOSED_AFTER_COMMIT: playerId=" + s.PlayerId :
                "BLABELS_SESSION_CANCELLED: playerId=" + s.PlayerId);
        }

        private void FinishAll(bool requestedCommit)
        {
            List<Session> active = new List<Session>(_sessions.Values);
            foreach (Session s in active) { try { Finish(s, requestedCommit); } catch { _inputCapture.Release(s.PlayerId, s.Input, Time.frameCount); RestoreMaps(s); } }
            _sessions.Clear();
            _physicalKeyboardOwner = -1;
        }

        // Never patch raw device APIs or global Unity keyboard state. The same Rewired.Player
        // instance is the authority for native action ownership, not a viewport or controller index.
        private void InstallInputGate(string name, Type argument, string prefixName, Type returnType)
        {
            MethodInfo target = AccessTools.Method(typeof(Rewired.Player), name, new Type[] { argument });
            MethodInfo prefix = AccessTools.Method(typeof(BetterLabelsPlugin), prefixName);
            if (target == null || target.IsStatic || target.ReturnType != returnType || prefix == null)
                throw new InvalidOperationException("Input gate method unavailable: " + name);
            _harmony.Patch(target, new HarmonyMethod(prefix));
        }

        private static bool InputButtonPrefix(Rewired.Player __instance, ref bool __result)
        {
            if (!ShouldSuppressInput(__instance)) return true;
            __result = false;
            return false;
        }

        private static bool InputAxisPrefix(Rewired.Player __instance, ref float __result)
        {
            if (!ShouldSuppressInput(__instance)) return true;
            __result = 0f;
            return false;
        }

        private static bool ShouldSuppressInput(Rewired.Player input)
        {
            BetterLabelsPlugin plugin = _instance;
            return plugin != null && plugin._inputCapture.HasOwner(input) &&
                plugin._inputCapture.Blocks(input, Time.frameCount);
        }

        // Optional read-only interop for mods using raw controllers, not a hard dependency.
        public static bool IsInputCaptured(Rewired.Player input)
        {
            BetterLabelsPlugin plugin = _instance;
            return plugin != null && plugin._inputCapture.HasOwner(input) &&
                plugin._inputCapture.IsCaptured(input, Time.frameCount);
        }

        private bool ReadEditorButton(Rewired.Player p, int action, int mode)
        {
            Rewired.Player previous = _inputCapture.BeginRead(p);
            try
            {
                if (mode == 0) return p.GetButton(action);
                if (mode == 1) return p.GetButtonDown(action);
                return p.GetButtonUp(action);
            }
            finally { _inputCapture.EndRead(previous); }
        }

        private float ReadEditorAxis(Rewired.Player p, int action)
        {
            Rewired.Player previous = _inputCapture.BeginRead(p);
            try { return p.GetAxis(action); }
            finally { _inputCapture.EndRead(previous); }
        }

        private void MaintainMaps(Session s)
        {
            // No global RewiredUtilities cache. Restore only the concrete maps we changed.
            // If another owner changes a map while the editor is open, preserve that latest
            // observed intention as the restoration value before reasserting our local lease.
            foreach (ControllerMap map in s.Input.controllers.maps.GetAllMaps())
            {
                if (map == null) continue;
                int cat = map.categoryId;
                if (cat != 0 && cat != 6 && cat != 16) continue;
                bool desired = cat != 0;
                if (map.enabled == desired) continue;
                MapLease lease = null;
                foreach (MapLease existing in s.Maps)
                    if (System.Object.ReferenceEquals(existing.Map, map)) { lease = existing; break; }
                if (lease == null)
                {
                    lease = new MapLease();
                    lease.Map = map;
                    s.Maps.Add(lease);
                }
                lease.Previous = map.enabled;
                lease.ChangedTo = desired;
                map.enabled = desired;
            }
        }

        private void RestoreMaps(Session s)
        {
            if (s == null) return;
            for (int i = s.Maps.Count - 1; i >= 0; i--)
            {
                MapLease lease = s.Maps[i];
                try
                {
                    // Do not overwrite an external change that differs from the value we set.
                    if (lease.Map != null && Core5Policy.ShouldRestoreMap(lease.Map.enabled, lease.ChangedTo))
                        lease.Map.enabled = lease.Previous;
                }
                catch (Exception ex) { Logger.LogWarning("BLABELS_RESTORE_MAP_WARNING: " + ex.Message); }
            }
            s.Maps.Clear();
        }

        // Phase 6 UI is implemented separately to keep the tested split-screen lifecycle intact.
        private void OnGUI()
        {
            if (!_modActiveOnBoot) return;
            if(_sessions.Count==0)return;
            foreach(Session s in new List<Session>(_sessions.Values))
            {
                if(s==null||s.Player==null||!_sessions.ContainsKey(s.PlayerId))continue;
                try{DrawModernSession(s);}catch(Exception ex){Logger.LogError("BLABELS_GUI_ERROR: "+ex);Finish(s,false);}
            }
        }

        private void OnDestroy()
        {
            if (!System.Object.ReferenceEquals(_instance, this)) return;
            RemoveLabelSettings();
            Disarm();
            _instance = null;
        }
    }
}
