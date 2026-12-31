#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using B = Soulvail.Core.Content.ArenaBalance;

namespace Soulvail.Game.Authoring
{
    public sealed partial class ModeDefinition
    {
        [CustomEditor(typeof(ModeDefinition))]
        private sealed class ModeInspector : UnityEditor.Editor
        {
            private readonly B.Settings _defaults = B.Initial();
            // The UI can offer at most the initial candidates admitted by Core on a slab floor.
            private readonly B _admitted = new(B.Initial(), true);
            private readonly List<Action<B>> _previews = new();
            private HelpBox _status;

            public override VisualElement CreateInspectorGUI()
            {
                var root = new VisualElement();
                var balance = new VisualElement { name = "balance" };
                root.Add(balance);
                InspectorElement.FillDefaultInspector(root, serializedObject, this);
                DrawBalance(balance);
                void OnUndo()
                {
                    serializedObject.Update();
                    DrawBalance(balance);
                }
                root.RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += OnUndo);
                root.RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= OnUndo);
                var count = serializedObject.FindProperty("_arenaBalance.Array.size");
                var interval = serializedObject.FindProperty("_arenaBossEveryNWaves");
                root.TrackPropertyValue(count, _ => DrawBalance(balance));
                root.TrackPropertyValue(interval, _ => DrawBalance(balance));
                root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
                // Refresh the diagnostics in the same edit, including after an Undo rebind.
                balance.RegisterCallback<ChangeEvent<int>>(_ => Refresh());
                balance.RegisterCallback<ChangeEvent<float>>(_ => Refresh());
                balance.RegisterCallback<ChangeEvent<string>>(_ => Refresh());
                balance.RegisterCallback<ChangeEvent<bool>>(e =>
                {
                    if (e.target is Toggle)
                        Refresh();
                });
                return root;
            }

            private void DrawBalance(VisualElement panel)
            {
                panel.Unbind();
                panel.Clear();
                _previews.Clear();
                _status = null;
                var mode = (ModeDefinition)target;
                if (mode._arenaBossEveryNWaves == 0 && mode._arenaBalance.Length == 0 && mode.Id != "mode.arena")
                    return;

                var section = Group(panel, "Arena Balance Settings", "arena", true);
                Note(section, $"Boss every {B.BossEveryNWaves} waves   •   {B.BodyLimit} bodies   •   {B.ProjectileLimit} projectiles");
                Note(section, "G3 authoring only. Live draws and accepted openings still use the legacy rules.");
                _status = new HelpBox("", HelpBoxMessageType.None);
                section.Add(_status);
                if (mode._arenaBalance.Length == 0)
                {
                    var initialize = new Button(() =>
                    {
                        var rules = mode.ToSpec().Arena;
                        Undo.RecordObject(mode, "Initialize Arena Balance Settings");
                        mode._arenaBalance = new[] { new BalanceBlock(B.Initial(), rules.HasDuneclaw) };
                        mode._arenaSoloBosses = Array.Empty<string>();
                        mode._arenaSlabs = false;
                        EditorUtility.SetDirty(mode);
                        serializedObject.Update();
                        DrawBalance(panel);
                    }) { text = "Initialize from legacy layout and Core defaults" };
                    section.Add(initialize);
                    _previews.Add(b => initialize.SetEnabled(b != null));
                }
                else if (mode._arenaBalance.Length == 1)
                {
                    var block = serializedObject.FindProperty("_arenaBalance").GetArrayElementAtIndex(0);
                    ProgressionGroup(section, block, false);
                    ProgressionGroup(section, block, true);
                    Pressure(section, block);
                    Modifiers(section, block);
                    Solos(section, block);
                    Pairs(section, block);
                    Boundaries(section, block);
                }
                panel.Bind(serializedObject);
                Refresh();
            }

            private void Refresh()
            {
                if (_status == null)
                    return;
                B balance = null;
                try
                {
                    var mode = (ModeDefinition)target;
                    balance = mode.ToSpec().Balance;
                    _status.messageType = HelpBoxMessageType.None;
                    _status.text = mode._arenaBalance.Length == 0
                        ? "Legacy fallback • no inline settings"
                        : $"Valid   •   Solos {balance.Solos.Count(s => s.Gate.Enabled)}   •   " +
                          $"Pairs {balance.Pairs.Count(p => p.Gate.Enabled)}   •   " +
                          $"Modifiers {balance.Modifiers.Count(m => m.Gate.Enabled)}";
                }
                catch (ArgumentException error)
                {
                    _status.messageType = HelpBoxMessageType.Error;
                    _status.text = error.Message;
                }
                foreach (var update in _previews)
                    update(balance);
            }

            private static Foldout Group(VisualElement parent, string title, string key, bool open = false)
            {
                var foldout = new Foldout { text = title, name = key, viewDataKey = key, value = open };
                foldout.style.marginTop = 4;
                foldout.style.paddingBottom = 3;
                foldout.Q<Toggle>().style.unityFontStyleAndWeight = FontStyle.Bold;
                foldout.Q<Toggle>().style.backgroundColor = new Color(.5f, .5f, .5f, .16f);
                foldout.Q<Toggle>().style.height = 22;
                parent.Add(foldout);
                return foldout;
            }

            private static Label Note(VisualElement parent, string text)
            {
                var label = new Label(text);
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.marginTop = 3;
                label.style.marginBottom = 3;
                parent.Add(label);
                return label;
            }

            private static VisualElement Field(VisualElement parent, SerializedProperty source, string name,
                string title, string tip)
            {
                var property = source.FindPropertyRelative(name);
                VisualElement field = property.propertyType switch
                {
                    SerializedPropertyType.Boolean => new Toggle(title),
                    SerializedPropertyType.Integer => new IntegerField(title),
                    SerializedPropertyType.Float => new FloatField(title),
                    _ => new PropertyField(property, title)
                };
                ((IBindable)field).bindingPath = property.propertyPath;
                field.tooltip = tip;
                field.name = name;
                field.AddToClassList(BaseField<int>.alignedFieldUssClassName);
                parent.Add(field);
                return field;
            }

            private void ProgressionGroup(VisualElement parent, SerializedProperty block, bool boss)
            {
                string key = boss ? "_boss" : "_regular";
                var table = block.FindPropertyRelative(key);
                var group = Group(parent, boss ? "Boss progression" : "Regular progression", key);
                Note(group, boss ? "Approved starts • bonuses over unpaired Arena stats. Cut applies to repeat cooldowns."
                    : "Approved starts • bonuses over authored stats. Last start at or before the wave wins.");
                Preview(group, boss, b => boss ? b.Boss : b.Regular);
                Rows(group, table.FindPropertyRelative("_rows"), boss);
                Note(group, "Trial late growth • HP / damage / " + (boss ? "cut" : "move") + " in percentage points");
                Field(group, table, "_interval", "Interval (waves)", "Positive wave count per step. Default 5.");
                Triple(group, table, "_increment", "Add per step", boss);
                Triple(group, table, "_ceiling", "Ceilings", boss);
                if (!boss)
                {
                    Note(group, $"Elite trial • up to {B.EliteLimit} live. Combined movement includes all positive bonuses.");
                    Field(group, block, "_eliteFactor", "Elite HP (× wave)", "Trial 1.20× ordinary HP. Range 1–10.");
                    Field(group, block, "_eliteCeiling", "Elite cap (× base)", "Trial 2.40× base. Must cover the ordinary cap times the Elite factor.");
                    Field(group, block, "_combinedMovePercent", "Combined move (%)", "Approved maximum +30% over base, before slows.");
                }
            }

            private void Preview(VisualElement parent, bool boss, Func<B, B.Curve> select)
            {
                var label = Note(parent, "");
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                _previews.Add(balance =>
                {
                    if (balance == null)
                    {
                        label.text = "Preview unavailable until valid";
                        return;
                    }
                    var curve = select(balance);
                    // Find the first stable tail sample through the Core resolver, even for flat
                    // increments or a ceiling beyond the last representable wave.
                    int low = curve.Anchor, high = int.MaxValue;
                    var final = curve.At(high);
                    while (low < high)
                    {
                        int mid = low + (high - low) / 2;
                        if (curve.At(mid) == final)
                            high = mid;
                        else
                            low = mid + 1;
                    }
                    string At(int w)
                    {
                        var v = curve.At(w);
                        return $"W{w}   {v.Hp * 100:0.##} / {v.Damage * 100:0.##} / {v.MoveOrCut * 100:0.##}%";
                    }
                    label.text = $"First  {At(boss ? B.BossEveryNWaves : 1)}     Final  {At(low)}";
                });
            }

            private static VisualElement Line(VisualElement parent)
            {
                var line = new VisualElement();
                line.style.flexDirection = FlexDirection.Row;
                parent.Add(line);
                return line;
            }

            private static void Stretch(VisualElement element)
            {
                element.style.flexBasis = 0;
                element.style.flexGrow = 1;
                element.style.minWidth = 0;
            }

            private static void Triple(VisualElement parent, SerializedProperty table, string key, string title, bool boss)
            {
                var values = table.FindPropertyRelative(key);
                var line = Line(parent);
                var label = new Label(title);
                label.style.width = 98;
                line.Add(label);
                bool cap = key == "_ceiling";
                string defaults = cap ? (boss ? "175 / 30 / 30" : "100 / 30 / 15") : (boss ? "10 / 1 / 1" : "5 / 1 / 1");
                foreach (string name in new[] { "_hp", "_damage", "_moveOrCut" })
                {
                    string caption = name == "_hp" ? "HP" : name == "_damage" ? "DMG" : boss ? "Cut" : "Move";
                    var cell = Field(line, values, name, null, $"{caption} %. Default HP / damage / {(boss ? "cut" : "move")} = {defaults}.");
                    Stretch(cell);
                    cell.RemoveFromClassList(BaseField<int>.alignedFieldUssClassName);
                }
            }

            private void Rows(VisualElement parent, SerializedProperty rows, bool boss, bool bands = false)
            {
                string path = rows.propertyPath;
                var grid = new VisualElement { name = path };
                parent.Add(grid);
                var headers = bands ? new[] { "Wave", "Roll %", "Limit" }
                    : new[] { "Wave", "HP %", "DMG %", boss ? "Cut %" : "Move %" };
                var fields = bands ? new[] { "_start", "_chancePercent", "_limit" }
                    : new[] { "_start", "_hp", "_damage", "_moveOrCut" };
                void Draw()
                {
                    grid.Unbind();
                    grid.Clear();
                    var list = serializedObject.FindProperty(path);
                    var header = Line(grid);
                    header.style.marginRight = 75;
                    foreach (string title in headers)
                    {
                        var label = new Label(title);
                        Stretch(label);
                        header.Add(label);
                    }
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        int index = i;
                        var line = Line(grid);
                        var entry = list.GetArrayElementAtIndex(i);
                        for (int j = 0; j < fields.Length; j++)
                        {
                            var cell = Field(line, entry, fields[j], null, j == 0
                                ? boss ? "Unique fifth wave. W5 required." : "Unique start. W1 required."
                                : headers[j] + (bands ? " per qualifying ordinal, bounded by the whole plan." : " over baseline, within ceiling."));
                            cell.RemoveFromClassList(BaseField<int>.alignedFieldUssClassName);
                            Stretch(cell);
                        }

                        void ActionButton(string caption, string tip, int? destination = null)
                        {
                            var button = new Button(() =>
                            {
                                var array = serializedObject.FindProperty(path);
                                if (!destination.HasValue)
                                    array.DeleteArrayElementAtIndex(index);
                                else
                                    array.MoveArrayElement(index, destination.Value);
                                serializedObject.ApplyModifiedProperties();
                                Draw();
                                Refresh();
                            }) { text = caption, tooltip = tip };
                            button.SetEnabled(!destination.HasValue || destination >= 0 && destination < list.arraySize);
                            button.style.width = 21;
                            line.Add(button);
                        }
                        ActionButton("↑", "Move up", index - 1);
                        ActionButton("↓", "Move down", index + 1);
                        ActionButton("×", "Delete row");
                    }
                    grid.Bind(serializedObject);
                }
                Draw();
                parent.TrackPropertyValue(rows.FindPropertyRelative("Array.size"), _ => Draw());
                parent.Add(new Button(() =>
                {
                    var array = serializedObject.FindProperty(path);
                    int last = -1, wave = 0;
                    for (int i = 0; i < array.arraySize; i++)
                    {
                        int start = array.GetArrayElementAtIndex(i).FindPropertyRelative("_start").intValue;
                        if (start > wave)
                            (wave, last) = (start, i);
                    }
                    int step = B.BossEveryNWaves;
                    if (last < 0)
                        array.arraySize++;
                    else
                    {
                        array.InsertArrayElementAtIndex(last);
                        array.MoveArrayElement(last, array.arraySize - 1);
                    }
                    var added = array.GetArrayElementAtIndex(array.arraySize - 1);
                    added.FindPropertyRelative("_start").intValue = last < 0 ? (boss ? step : 1)
                        : wave <= int.MaxValue - step ? wave + step : wave;
                    serializedObject.ApplyModifiedProperties();
                    Draw();
                    Refresh();
                }) { text = bands ? "+ Add band" : "+ Add row", tooltip = "Copy the latest start. Edit its wave to insert anywhere." });
            }

            private void Pressure(VisualElement parent, SerializedProperty block)
            {
                var group = Group(parent, "Roll bands and pressure limits", "pressure");
                Note(group, $"Trial • from W11, up to {B.DirectLimitPerBody} direct modifier per regular non-Elite Required body. No summons or split families.");
                Rows(group, block.FindPropertyRelative("_bands"), false, true);
                var limits = block.FindPropertyRelative("_limits");
                Field(group, limits, "_simultaneousLimit", "Simultaneous", "Whole-plan maximum 1–18. Trial 3.");
                Field(group, limits, "_sustainLimit", "Sustain", "Armored, Shielded or Regeneration. Trial 1.");
                Field(group, limits, "_offensiveLimit", "Offense", "Commander, Enraged or Berserker. Trial 1.");
                Note(group, "Trial exclusions • all on by default");
                foreach (var (key, title) in new[]
                {
                    ("_excludeMarked", "Marked targets"),
                    ("_excludeRegenerationWithHealer", "Regen with healer"),
                    ("_excludeOffenseOnHazard", "Offense on Hazard"),
                    ("_excludeBlastOnHazard", "Blast on Hazard"),
                    ("_separateBlastFromOffense", "Blast with offense"),
                    ("_excludeBlastWithDisplacement", "Blast with displacement")
                })
                    Field(group, limits, key, title, "Exclude " + title + " from direct rolls.");
            }

            private static void Gate(VisualElement parent, SerializedProperty row, B.Gate initial, bool vetted)
            {
                var gate = row.FindPropertyRelative("_gate");
                var flag = Field(parent, gate, "_enabled", vetted ? "Enabled • vetted" : "Off • unverified",
                    "Requested for future draws. Core independently enforces implementation and layout requirements.");
                var enabled = gate.FindPropertyRelative("_enabled");
                flag.SetEnabled(vetted || enabled.boolValue);
                if (!vetted)
                    flag.TrackPropertyValue(enabled, p => flag.SetEnabled(p.boolValue));
                Field(parent, gate, "_firstWave", "First wave", $"Earliest W{initial.FirstWave}. Boss gates require a fifth wave.");
                Field(parent, gate, "_weight", "Relative weight", $"Trial {initial.Weight}. Integer 1–100 when enabled, 0–100 when off.");
            }

            private void Modifiers(VisualElement parent, SerializedProperty block)
            {
                var group = Group(parent, "Modifiers", "modifiers");
                Note(group, "Trial gates and direct eligibility • all eight await implementation checks. Effect values are approved starting points.");
                var rows = block.FindPropertyRelative("_modifiers");
                var effects = block.FindPropertyRelative("_effects");
                for (int i = 0; i < rows.arraySize; i++)
                {
                    var row = rows.GetArrayElementAtIndex(i);
                    string id = row.FindPropertyRelative("_id").stringValue;
                    var initial = Array.Find(_defaults.Modifiers, m => m.Id.Value == id);
                    var item = Group(group, id, id);
                    Gate(item, row, initial.Gate, _admitted.Modifiers.Any(m => m.Id.Value == id && m.Gate.Enabled));
                    Field(item, row, "_limit", "Per wave", $"Trial {initial.Limit}. At least 1, within simultaneous limit.");
                    string allowed = string.Join(", ", (initial.Eligible ?? Array.Empty<B.Eligibility>()).Select(e => e.Enemy.Value));
                    Note(item, "Allowed IDs • " + allowed);
                    Field(item, row, "_eligible", "Eligible targets", "Unique enemy IDs. Weight is a percentage of the modifier weight.");
                    void Effect(string key, string title, string tip) => Field(item, effects, key, title, tip);
                    switch (id)
                    {
                        case "modifier.armored":
                            Effect("_armorReduction", "Reduction (%)", "25% of incoming damage. Maximum 99%.");
                            Effect("_armorBreakHp", "Break HP (%)", "Break once at or below 50% max HP.");
                            break;
                        case "modifier.haste":
                            Effect("_hasteMove", "Movement (%)", "+15% over same-wave speed. Maximum 30%.");
                            break;
                        case "modifier.shielded":
                            Effect("_shieldHp", "Shield HP (%)", "40% of max HP at spawn. Maximum 100%.");
                            break;
                        case "modifier.regeneration":
                            Effect("_regenDelaySeconds", "Hit delay (s)", "2 s since last hit.");
                            Effect("_regenHpPerSecond", "Max HP (%/s)", "5% of max HP each second.");
                            Effect("_regenLifetimeHp", "Lifetime HP (%)", "40% of max HP across all periods.");
                            break;
                        case "modifier.berserker":
                            Effect("_berserkerTriggerHp", "Trigger HP (%)", "30% of max HP. Below armor break.");
                            Effect("_berserkerDamage", "Damage (%)", "+30% from next attack. Maximum 30%.");
                            Effect("_berserkerMove", "Movement (%)", "+20% before combined cap.");
                            Effect("_protectionSeconds", "Unyielding (s)", "3 s of protection against death.");
                            Effect("_lethalFloorHp", "Lethal floor (HP)", "1 HP maximum. Absolute HP.");
                            break;
                        case "modifier.commander":
                            Effect("_commanderRadiusMetres", "Aura radius (m)", "6 m around source. Maximum 18 m.");
                            Effect("_commanderDamage", "Ally damage (%)", "+25% maximum. No stacking.");
                            Effect("_commanderMove", "Ally movement (%)", "+15% before combined cap.");
                            break;
                        case "modifier.enraged":
                            Effect("_enragedRadiusMetres", "Death radius (m)", "8 m around recipient. Maximum 18 m.");
                            Effect("_damagePerStack", "Damage / stack (%)", "+10% each, up to +50% total.");
                            Effect("_movePerStack", "Move / stack (%)", "+5% each, up to +25% total.");
                            Effect("_stackLimit", "Stack limit", "1–5 stacks. Default 5.");
                            Effect("_stackSeconds", "Shared timer (s)", "8 s after the latest stack.");
                            break;
                        case "modifier.explosive":
                            Effect("_blastWarningSeconds", "Warning (s)", "At least 1.5 s and enough for escape.");
                            Effect("_blastRadiusMetres", "Blast radius (m)", "2.5 m from death location.");
                            Effect("_blastBaseDamage", "Base damage (%)", "150% of raw base damage at most.");
                            Effect("_blastReactionSeconds", "Trial reaction (s)", "Open-floor probe. Minimum 0.40 s.");
                            Effect("_blastWalkMetresPerSecond", "Trial walk (m/s)", "Open-floor probe. Maximum 3 m/s.");
                            break;
                    }
                }
            }

            private void Solos(VisualElement parent, SerializedProperty block)
            {
                var group = Group(parent, "Solo bosses and overrides", "solos");
                Field(group, block, "_slabs", "Duneclaw slabs", "Vetted Arena layout. Off suppresses Duneclaw and its pairs.");
                Note(group, "At least one vetted W5 solo is required. Only selected repeat timers can shorten.");
                var rows = block.FindPropertyRelative("_solos");
                for (int i = 0; i < rows.arraySize; i++)
                {
                    var row = rows.GetArrayElementAtIndex(i);
                    string id = row.FindPropertyRelative("_id").stringValue;
                    var item = Group(group, id, id);
                    var initial = Array.Find(_defaults.Solos, s => s.Id.Value == id);
                    Gate(item, row, initial.Gate, _admitted.Solos.Any(s => s.Id.Value == id && s.Gate.Enabled));
                    if (initial.RepeatAttacks is { Length: > 0 })
                        Note(item, "Allowed IDs • " + string.Join(", ", initial.RepeatAttacks));
                    Field(item, row, "_repeatAttacks", "Eligible cooldowns", "Only listed attack IDs. Empty preserves all timers.");
                    var edit = row.FindPropertyRelative("_override");
                    var changes = Group(item, "Progression overrides", id + ".override");
                    Note(changes, "Unchecked values inherit the common boss table. Preview shows HP / damage / cooldown cut.");
                    Preview(changes, true, b => b.Solos.First(s => s.Id.Value == id).Growth);
                    void Option(string key, string title, Action<VisualElement> draw)
                    {
                        var toggle = (Toggle)Field(changes, edit, key, title, "Off inherits the current common value.");
                        var content = new VisualElement();
                        changes.Add(content);
                        void Show(bool active) => content.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
                        Show(edit.FindPropertyRelative(key).boolValue);
                        toggle.RegisterValueChangedCallback(e => Show(e.newValue));
                        draw(content);
                    }
                    Option("_replaceRows", "Replace rows", v => Rows(v, edit.FindPropertyRelative("_rows"), true));
                    Option("_replaceInterval", "Replace interval", v => Field(v, edit, "_interval", "Interval (waves)", "Positive wave count."));
                    Option("_replaceIncrement", "Replace steps", v => Triple(v, edit, "_increment", "HP / DMG / Cut", true));
                    Option("_replaceHp", "Replace HP cap", v => Field(v, edit, "_hp", "HP ceiling (%)", "Bonus over unpaired HP."));
                    Option("_replaceDamage", "Replace DMG cap", v => Field(v, edit, "_damage", "Damage ceiling (%)", "Bonus over solo damage."));
                    Option("_replaceCut", "Replace cut cap", v => Field(v, edit, "_cut", "Cut ceiling (%)", "Maximum 30% of repeat interval."));
                }
            }

            private void Pairs(VisualElement parent, SerializedProperty block)
            {
                var group = Group(parent, "Boss pairs", "pairs");
                Field(group, block, "_pairChancePercent", "Pair chance (%)", "40% from W20 after a solo. Range 0–100.");
                Field(group, block, "_pairedHpPercent", "Paired HP (%)", "70% of each scaled solo HP. Positive, up to 100%.");
                Note(group, "Both members must qualify. Croaker + Duneclaw is the reference pair pending G3 recheck.");
                var rows = block.FindPropertyRelative("_pairs");
                for (int i = 0; i < rows.arraySize; i++)
                {
                    var row = rows.GetArrayElementAtIndex(i);
                    string a = row.FindPropertyRelative("_first").stringValue;
                    string b = row.FindPropertyRelative("_second").stringValue;
                    var pair = Array.Find(_defaults.Pairs, p => p.First.Value == a && p.Second.Value == b
                        || p.Second.Value == a && p.First.Value == b);
                    var item = Group(group, a + " + " + b, a + "/" + b);
                    Gate(item, row, pair.Gate, _admitted.Pairs.Any(p => p.Gate.Enabled &&
                        (p.First.Value == a && p.Second.Value == b || p.Second.Value == a && p.First.Value == b)));
                    var resolved = Note(item, "");
                    _previews.Add(model =>
                    {
                        if (model == null)
                        {
                            resolved.text = "";
                            return;
                        }
                        var gate = model.Pairs.First(p => p.First.Value == a && p.Second.Value == b
                            || p.Second.Value == a && p.First.Value == b).Gate;
                        resolved.text = gate.Enabled ? $"Effective from W{gate.FirstWave}" : "Inactive";
                    });
                }
            }

            private void Boundaries(VisualElement parent, SerializedProperty block)
            {
                var group = Group(parent, "Warnings, recovery and safety", "safety");
                var timing = block.FindPropertyRelative("_timing");
                Field(group, timing, "_regularWarningSeconds", "Regular warning (s)", "Minimum 1.0 s.");
                Field(group, timing, "_bossWarningSeconds", "Boss warning (s)", "Minimum 1.4 s.");
                Field(group, timing, "_regularRestSeconds", "Regular rest (s)", "2.5 s after ordinary clear.");
                Field(group, timing, "_bossRestSeconds", "Boss rest (s)", "6 s once after all appointed bosses die.");
                Field(group, block, "_bossHealPercent", "Boss heal (%)", "15% of max HP once on living clear, capped at full.");
                Note(group, "Paired Croaker • gather plus fixed clip travel. Solo timing and earned openings are preserved.");
                Field(group, timing, "_gatherSeconds", "Gather (s)", "At least 1.25 s. Warning must reach 2.15 s.");
                var warning = Note(group, "");
                _previews.Add(b => warning.text = $"Travel {B.HopTravelSeconds:0.00} s   •   " +
                    (b == null ? "Check settings" : $"Paired warning {b.Clocks.PairedWarningSeconds:0.00} s"));
                Field(group, timing, "_ringRadiusMetres", "Cue and impact (m)", "One 6 m radius for cue and shockwave. Maximum 18 m.");
                Field(group, timing, "_handoffSeconds", "Shared recovery (s)", "At least 1.25 s from major impact to next commitment while both live.");
                Field(group, timing, "_reactionSeconds", "Trial reaction (s)", "Open-floor probe. Minimum 0.30 s.");
                Field(group, timing, "_walkMetresPerSecond", "Trial walk (m/s)", "Open-floor probe. Maximum 3.1 m/s.");
                Note(group, "Probe checks assume open ground. Preserve tells, animation, phase beats, summons and slab-break recovery.");
            }
        }
    }
}
#endif
