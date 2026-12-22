using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using GB3SaveEditor.Core;

namespace GB3SaveEditor.App;

public partial class MainWindow : Window
{
    private static readonly string[] PlasticNames =
        ["Plastic Low", "Plastic Med", "Plastic High", "HP Plastic Low", "HP Plastic Med", "HP Plastic High"];

    private SaveDocument? _doc;
    private string _fileName = "save.bin";
    private bool _suppress; // ignore control changes while refreshing from the model

    private readonly NumericUpDown[] _plasticControls = [];
    private readonly AutoCompleteBox[] _abilityPicks = new AutoCompleteBox[Part.AbilityCount];
    private readonly TextBox[] _abilityIdBoxes = new TextBox[Part.AbilityCount];
    private readonly Button[] _abilityClearButtons = new Button[Part.AbilityCount];
    private readonly TextBox[] _abilityValueBoxes = new TextBox[Part.AbilityCount];
    private TextBlock _abilityIdHeader = new();

    public MainWindow()
    {
        InitializeComponent();
        _plasticControls = [NumPlasticLow, NumPlasticMed, NumPlasticHigh, NumHpPlasticLow, NumHpPlasticMed, NumHpPlasticHigh];
        CmbRarity.ItemsSource = Enum.GetValues<PartRarity>();

        BuildAbilityGrid();
        WireHandlers();
    }

    private Part? CurrentPart =>
        _doc is not null && CmbParts.SelectedIndex >= 0 && CmbParts.SelectedIndex < _doc.Parts.Count
            ? _doc.Parts[CmbParts.SelectedIndex]
            : null;

    // ---------- file dialogs ----------

    private async void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        var picker = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (picker is null)
            return;

        var files = await picker.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open SAVEDATA.DAT / save.bin",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("All files") { Patterns = ["*"] }],
        });

        if (files.Count == 0)
            return;

        using var stream = new MemoryStream();
        await using (var file = await files[0].OpenReadAsync())
            await file.CopyToAsync(stream);

        try
        {
            _doc = SaveDocument.Load(stream.ToArray());
            _fileName = files[0].Name;
            BtnSave.IsEnabled = true;
            Editor.IsEnabled = true;
            RefreshFromDoc();
            SetStatus($"Loaded '{_fileName}' ({_doc.Parts.Count} parts).", false);
        }
        catch (InvalidDataException ex)
        {
            _doc = null;
            BtnSave.IsEnabled = false;
            Editor.IsEnabled = false;
            SetStatus(ex.Message, true);
        }
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        if (_doc is null)
            return;

        var picker = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (picker is null)
            return;

        var target = await picker.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save save.bin",
            SuggestedFileName = _fileName,
            DefaultExtension = "bin",
        });

        if (target is null)
            return;

        await using var stream = await target.OpenWriteAsync();
        await stream.WriteAsync(_doc.ToFileBytes());
        SetStatus($"Saved to '{target.Name}'.", false);
    }

    // ---------- model → controls ----------

    private void RefreshFromDoc()
    {
        if (_doc is null)
            return;

        _suppress = true;
        try
        {
            TxtCredits.Text = _doc.Credits.ToString(CultureInfo.InvariantCulture);
            TxtExperience.Text = _doc.Experience.ToString(CultureInfo.InvariantCulture);
            TxtRank.Text = _doc.Rank.ToString(CultureInfo.InvariantCulture);

            for (int i = 0; i < SaveDocument.PlasticCount; i++)
                _plasticControls[i].Value = _doc.GetPlastic(i);

            CmbParts.ItemsSource = _doc.Parts
                .Select((p, i) => $"{PartNames.GetDisplayName(p.Id)} (part {i + 1})")
                .ToList();
            TxtPartCount.Text = $"{_doc.Parts.Count} parts";

            CmbParts.SelectedIndex = _doc.Parts.Count > 0 ? 0 : -1;
            RefreshPartFields();
            RefreshProficiency();
            BuildEquipped();
        }
        finally
        {
            _suppress = false;
        }
    }

    private const double ProficiencyBarMax = 1650; // estimated bar maximum, measured from screenshots

    private void BuildEquipped()
    {
        var panels = new Dictionary<string, StackPanel>
        {
            ["Arms"] = EquipArmsPanel,
            ["Head"] = EquipHeadPanel,
            ["Legs"] = EquipLegsPanel,
            ["Body"] = EquipBodyPanel,
            ["Backpack"] = EquipBackPanel,
            ["Shield"] = EquipShieldPanel,
        };
        foreach (var panel in panels.Values)
            panel.Children.Clear();
        EquipMeleePanel.Children.Clear();
        EquipLongPanel.Children.Clear();

        foreach (EquippedPart slot in _doc!.GetEquippedParts())
        {
            if (slot.Category.StartsWith("Option equipment"))
                continue; // option long-range equipment has no part stats; hidden by design

            StackPanel target = slot.Category switch
            {
                "Weapon melee" => EquipMeleePanel,
                "Weapon long range" => EquipLongPanel,
                _ => panels[slot.Category],
            };

            bool hasPart = slot.Part is not null;
            string text = slot.IsEmpty
                ? $"{slot.Category}: (empty)"
                : hasPart
                    ? slot.Category
                    : $"{slot.Category}: {PartNames.GetDisplayName(slot.PartId)}  (not in part list)";

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, MinWidth = 120 });

            int partIndex = -1;
            if (slot.Part is { } part)
            {
                for (int i = 0; i < _doc.Parts.Count; i++)
                {
                    if (ReferenceEquals(_doc.Parts[i], part))
                    {
                        partIndex = i;
                        break;
                    }
                }

                row.Children.Add(new TextBlock { Text = "Level", VerticalAlignment = VerticalAlignment.Center });
                var levelBox = new ComboBox { Width = 70 };
                for (int lvl = 1; lvl <= 30; lvl++)
                    levelBox.Items.Add((byte)lvl);
                levelBox.SelectedItem = part.Level;
                if (levelBox.SelectedItem is null)
                    levelBox.SelectedIndex = 0;
                levelBox.SelectionChanged += (_, _) =>
                {
                    if (levelBox.SelectedItem is byte chosen)
                        part.Level = chosen;
                };
                row.Children.Add(levelBox);

                row.Children.Add(new TextBlock { Text = "Rarity", VerticalAlignment = VerticalAlignment.Center });
                var rarityBox = new ComboBox { Width = 110 };
                foreach (PartRarity rarity in Enum.GetValues<PartRarity>())
                    rarityBox.Items.Add(rarity);
                rarityBox.SelectedItem = part.Rarity;
                rarityBox.SelectionChanged += (_, _) =>
                {
                    if (rarityBox.SelectedItem is PartRarity chosen)
                        part.Rarity = chosen;
                };
                row.Children.Add(rarityBox);

                if (slot.Category is "Weapon melee" or "Weapon long range")
                {
                    row.Children.Add(new TextBlock { Text = "Bonus Damage", VerticalAlignment = VerticalAlignment.Center });
                    var dpsBox = new NumericUpDown
                    {
                        Minimum = 0,
                        Maximum = 32767,
                        Value = part.WeaponDps,
                        Width = 90,
                    };
                    dpsBox.ValueChanged += (_, _) =>
                    {
                        if (dpsBox.Value is { } val)
                            part.WeaponDps = (short)Math.Clamp((int)Math.Round(val), 0, 32767);
                    };
                    row.Children.Add(dpsBox);

                    row.Children.Add(new TextBlock { Text = "Damage label", VerticalAlignment = VerticalAlignment.Center });
                    var typeBox = new ComboBox { Width = 170 };
                    typeBox.Items.Add(("Bonus Damage", Part.DamageTypeBonus));
                    typeBox.Items.Add(("Prominence Damage", Part.DamageTypeProminence));
                    typeBox.Items.Add(("Brinicle Damage", Part.DamageTypeBrinicle));
                    typeBox.Items.Add(("Pulse Damage", Part.DamageTypePulse));
                    typeBox.Items.Add(("Dissolve Damage", Part.DamageTypeDissolve));
                    foreach (var item in typeBox.Items)
                        if (item is ValueTuple<string, byte> tuple && tuple.Item2 == part.DamageTypeLabel)
                            typeBox.SelectedItem = item;
                    if (typeBox.SelectedItem is null)
                        typeBox.SelectedIndex = 0;
                    typeBox.SelectionChanged += (_, _) =>
                    {
                        if (typeBox.SelectedItem is ValueTuple<string, byte> chosen)
                            part.DamageTypeLabel = chosen.Item2;
                    };
                    row.Children.Add(typeBox);
                }

                var editButton = new Button { Content = "Edit" };
                editButton.Click += (_, _) => CmbParts.SelectedIndex = partIndex;
                row.Children.Add(editButton);
            }

            var candidates = _doc.GetEquipCandidates(slot.Category);
            var copyTotals = candidates.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.Count());
            var copyNumber = new Dictionary<int, int>();
            var pickBox = new ComboBox { Width = 360 };
            pickBox.Items.Add((-1, (short)-1, "(empty)"));
            foreach (var candidate in candidates)
            {
                copyNumber[candidate.Id] = copyNumber.TryGetValue(candidate.Id, out var prev) ? prev + 1 : 1;
                string suffix = copyTotals[candidate.Id] > 1 ? $" · copy {copyNumber[candidate.Id]}/{copyTotals[candidate.Id]}" : "";
                pickBox.Items.Add((candidate.Id, candidate.Slot, $"{PartNames.GetDisplayName(candidate.Id)} (Lv {candidate.Level}{suffix})"));
            }
            foreach (var item in pickBox.Items)
                if (item is ValueTuple<int, short, string> choice && slot.Part is not null
                    && choice.Item1 == slot.Part.Id && choice.Item2 == slot.Part.Slot)
                    pickBox.SelectedItem = item;
            pickBox.SelectionChanged += (_, _) =>
            {
                if (pickBox.SelectedItem is not ValueTuple<int, short, string> chosen)
                    return;
                Part? toEquip = chosen.Item1 == -1
                    ? null
                    : candidates.FirstOrDefault(c => c.Id == chosen.Item1 && c.Slot == chosen.Item2);
                if (toEquip is not null && slot.Part is not null && ReferenceEquals(toEquip, slot.Part))
                    return;
                if (_doc.TrySetEquipped(slot.Category, toEquip))
                {
                    if (toEquip is not null)
                    {
                        for (int i = 0; i < _doc.Parts.Count; i++)
                        {
                            if (ReferenceEquals(_doc.Parts[i], toEquip))
                            {
                                CmbParts.SelectedIndex = i; // auto-load into part editor
                                break;
                            }
                        }
                    }
                    BuildEquipped();
                }
            };
            row.Children.Add(new TextBlock { Text = "Equip:", VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(pickBox);

            target.Children.Add(row);
        }
    }

    private void RefreshProficiency()
    {
        ProficiencyRows.Children.Clear();
        if (_doc is null)
        {
            TxtProfSummary.Text = "No file loaded.";
            return;
        }

        var inProgress = new List<(int Index, int Value)>();
        int mastered = 0;
        for (int i = 0; i < SaveDocument.ProficiencyCount; i++)
        {
            int value = _doc.GetProficiency(i);
            if (value == -1)
                mastered++;
            else if (value > 0)
                inProgress.Add((i, value));
        }

        TxtProfSummary.Text = $"Mastered: {mastered}    In progress: {inProgress.Count}";

        foreach ((int index, int value) in inProgress)
        {
            int entry = index;
            int capturedValue = value;
            int percent = (int)Math.Round(100.0 * value / ProficiencyBarMax);

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("110,180,150,Auto") };

            var label = new TextBlock { Text = ProficiencyNames.GetName(entry) is { } profName ? $"{profName} (#{entry + 1})" : $"Skill #{entry + 1}", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            Grid.SetColumn(label, 0);

            var bar = new ProgressBar
            {
                Value = 100.0 * value / ProficiencyBarMax,
                Maximum = 100,
                Width = 170,
                Height = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(bar, 1);

            var readout = new TextBlock
            {
                Text = $"{value} (~{percent}% full)",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0),
            };
            Grid.SetColumn(readout, 2);

            var button = new Button { Content = "Mark mastered", Padding = new Thickness(8, 2) };
            button.Click += (_, _) =>
            {
                if (_doc is null)
                    return;
                _doc.MarkProficiencyMastered(entry);
                RefreshProficiency();
                SetStatus($"Marked skill #{entry + 1} (was {capturedValue}, ~{percent}%) as mastered. Save as... to write it out.", false);
            };
            Grid.SetColumn(button, 3);

            row.Children.Add(label);
            row.Children.Add(bar);
            row.Children.Add(readout);
            row.Children.Add(button);
            ProficiencyRows.Children.Add(row);
        }
    }

    private void RefreshPartFields()
    {
        var part = CurrentPart;
        if (part is null)
            return;

        _suppress = true;
        try
        {
            TxtPartId.Text = part.Id.ToString(CultureInfo.InvariantCulture);
            TxtPartDps.Text = part.WeaponDps.ToString(CultureInfo.InvariantCulture);
            bool weaponDps = PartCategories.For(part.Id) is "Weapon melee" or "Weapon long range";
            LblPartDps.IsVisible = weaponDps;
            TxtPartDps.IsVisible = weaponDps;
            NumLevel.Value = part.Level;
            CmbRarity.SelectedItem = part.Rarity;

            for (int i = 0; i < Part.AbilityCount; i++)
            {
                _abilityPicks[i].SelectedItem = null;
                _abilityPicks[i].Text = AbilitySkillText(part.GetAbilityId(i));
                _abilityIdBoxes[i].Text = part.GetAbilityId(i).ToString(CultureInfo.InvariantCulture);
                _abilityValueBoxes[i].Text = part.GetAbilityValue(i).ToString(CultureInfo.InvariantCulture);
            }

            TxtPartName.Text = PartNames.GetDisplayName(part.Id);
        }
        finally
        {
            _suppress = false;
        }
    }

    // ---------- control wiring ----------

    private static string AbilitySkillText(int abilityId)
    {
        if (abilityId == 0 || abilityId == -1)
            return string.Empty;
        return AbilityNames.GetName(abilityId) ?? $"Ability {abilityId}";
    }

    private void BuildAbilityGrid()
    {
        AddCell(new TextBlock { Text = "#", Margin = new Thickness(4), FontWeight = FontWeight.Bold }, 0, null);
        AddCell(new TextBlock { Text = "Skill", Margin = new Thickness(4), FontWeight = FontWeight.Bold }, 1, null);
        AddCell(new TextBlock { Text = "Value", Margin = new Thickness(4), FontWeight = FontWeight.Bold }, 2, null);
        _abilityIdHeader = new TextBlock { Text = "ID", Margin = new Thickness(4), FontWeight = FontWeight.Bold, IsVisible = false };
        AddCell(_abilityIdHeader, 5, null);

        var skillNames = AbilityNames.All.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();

        for (int i = 0; i < Part.AbilityCount; i++)
        {
            int row = i + 1;
            AbilityGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            AddCell(new TextBlock { Text = (i + 1).ToString(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) }, 0, row);

            _abilityPicks[i] = new AutoCompleteBox
            {
                Margin = new Thickness(4),
                Watermark = "Search skill name…",
                ItemsSource = skillNames,
                MinimumPrefixLength = 1,
                FilterMode = AutoCompleteFilterMode.Contains,
            };
            AddCell(_abilityPicks[i], 1, row);

            _abilityValueBoxes[i] = new TextBox { Margin = new Thickness(4) };
            AddCell(_abilityValueBoxes[i], 2, row);

            _abilityClearButtons[i] = new Button { Margin = new Thickness(4), Content = "clear" };
            AddCell(_abilityClearButtons[i], 3, row);

            _abilityIdBoxes[i] = new TextBox { Margin = new Thickness(4), IsVisible = false };
            AddCell(_abilityIdBoxes[i], 5, row);
        }
    }

    private void AddCell(Control control, int? column, int? row)
    {
        if (column is int col)
            control.SetValue(Grid.ColumnProperty, col);
        if (row is int r)
            control.SetValue(Grid.RowProperty, r);

        AbilityGrid.Children.Add(control);
    }

    private void WireHandlers()
    {
        CmbParts.SelectionChanged += (_, _) => RefreshPartFields();

        HookText(TxtCredits, v => { if (TryInt(v, out var p)) _doc!.Credits = p; });
        HookText(TxtExperience, v => { if (TryInt(v, out var p)) _doc!.Experience = p; });
        HookText(TxtRank, v =>
        {
            if (TryInt(v, out var p))
            {
                _doc!.Rank = p;
                TxtRank.Text = _doc.Rank.ToString(CultureInfo.InvariantCulture); // show clamp
            }
        });
        HookText(TxtPartId, v => { if (CurrentPart is { } part && TryInt(v, out var p)) part.Id = p; });
        HookText(TxtPartDps, v => { if (CurrentPart is { } part && TryShort(v, out var p)) part.WeaponDps = p; });

        for (int i = 0; i < SaveDocument.PlasticCount; i++)
        {
            int index = i;
            foreach (var control in new NumericUpDown[] { _plasticControls[i] })
                control.GetObservable(NumericUpDown.ValueProperty).Subscribe(new LambdaObserver<decimal?>((decimal? value) =>
                {
                    if (_suppress || _doc is null || value is null)
                        return;
                    _doc.SetPlastic(index, (short)decimal.Clamp(value.Value, short.MinValue, short.MaxValue));
                }));
        }

        for (int i = 0; i < Part.AbilityCount; i++)
        {
            int index = i;

            _abilityPicks[index].GetObservable(AutoCompleteBox.SelectedItemProperty)
                .Subscribe(new LambdaObserver<object?>((object? item) =>
                {
                    if (!_suppress && item is string selected)
                        CommitSkillText(index, selected);
                }));

            _abilityPicks[index].LostFocus += (_, _) =>
            {
                if (!_suppress)
                    CommitSkillText(index, _abilityPicks[index].Text);
            };

            _abilityClearButtons[index].Click += (_, _) =>
            {
                if (CurrentPart is { } part)
                {
                    part.SetAbilityId(index, -1);
                    _abilityIdBoxes[index].Text = "-1";
                    _abilityPicks[index].Text = string.Empty;
                    SetStatus($"Slot {index + 1} cleared (no skill)", false);
                }
            };

            HookText(_abilityIdBoxes[index], v =>
            {
                if (CurrentPart is { } part && TryShort(v, out var p))
                {
                    part.SetAbilityId(index, p);
                    _abilityPicks[index].Text = AbilitySkillText(p);
                }
            });
            HookText(_abilityValueBoxes[index], v => { if (CurrentPart is { } part && TryFloat(v, out var p)) part.SetAbilityValue(index, p); });
        }

        ChkShowIds.IsCheckedChanged += (_, _) =>
        {
            bool show = ChkShowIds.IsChecked == true;
            LblPartId.IsVisible = show;
            TxtPartId.IsVisible = show;
            _abilityIdHeader.IsVisible = show;
            foreach (TextBox box in _abilityIdBoxes)
                box.IsVisible = show;
        };


        CmbRarity.SelectionChanged += (_, _) =>
        {
            if (!_suppress && CurrentPart is { } part && CmbRarity.SelectedItem is PartRarity rarity)
                part.Rarity = rarity;
        };

        NumLevel.GetObservable(NumericUpDown.ValueProperty).Subscribe(new LambdaObserver<decimal?>((decimal? value) =>
        {
            if (!_suppress && CurrentPart is { } part && value is not null)
                part.Level = (byte)decimal.Clamp(value.Value, byte.MinValue, byte.MaxValue);
        }));
    }

    private void CommitSkillText(int index, string? text)
    {
        Part? part = CurrentPart;
        if (part is null || _suppress)
            return;

        if (string.IsNullOrWhiteSpace(text))
        {
            part.SetAbilityId(index, -1);
            _abilityIdBoxes[index].Text = "-1";
            SetStatus($"Slot {index + 1} cleared (no skill)", false);
            return;
        }

        int? abilityId = AbilityNames.FindId(text);
        if (abilityId is null)
        {
            _abilityPicks[index].Text = AbilitySkillText(part.GetAbilityId(index));
            SetStatus($"No skill named '{text}'; use the suggestion list (IDs available via 'Show numeric IDs').", true);
            return;
        }

        part.SetAbilityId(index, (short)abilityId.Value);
        _abilityIdBoxes[index].Text = abilityId.Value.ToString(CultureInfo.InvariantCulture);
        _abilityPicks[index].Text = AbilitySkillText(abilityId.Value);
        SetStatus($"Slot {index + 1}: {AbilitySkillText(abilityId.Value)}", false);
    }

    private void OnApplyLevelClick(object? sender, RoutedEventArgs e)
    {
        if (_doc is null || NumLevel.Value is not { } level)
            return;

        foreach (var part in _doc.Parts)
            part.Level = (byte)decimal.Clamp(level, 1, 30);

        RefreshPartFields();
        SetStatus($"Applied level {(int)level} to all {_doc.Parts.Count} parts.", false);
    }

    private void OnApplyRarityClick(object? sender, RoutedEventArgs e)
    {
        if (_doc is null || CmbRarity.SelectedItem is not PartRarity rarity)
            return;

        foreach (var part in _doc.Parts)
            part.Rarity = rarity;

        RefreshPartFields();
        SetStatus($"Applied rarity {rarity} to all {_doc.Parts.Count} parts.", false);
    }

    private void HookText(TextBox box, Action<string> onChange) =>
        box.GetObservable(TextBox.TextProperty).Subscribe(new LambdaObserver<string?>((string? text) =>
        {
            if (!_suppress && text is not null)
                onChange(text);
        }));

    // ---------- parsing / status ----------

    private static bool TryInt(string? text, out int value) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    private static bool TryShort(string? text, out short value) =>
        short.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    private static bool TryFloat(string? text, out float value) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private void SetStatus(string message, bool isError)
    {
        Status.Text = message;
        Status.Foreground = isError
            ? Avalonia.Media.Brushes.Firebrick
            : Avalonia.Media.Brushes.SeaGreen;
    }
}

/// <summary>Minimal IObserver adapter so Avalonia property observables can take lambdas.</summary>
internal sealed class LambdaObserver<T>(Action<T> onNext) : IObserver<T>
{
    public void OnCompleted() { }

    public void OnError(Exception error) { }

    public void OnNext(T value) => onNext(value);
}
