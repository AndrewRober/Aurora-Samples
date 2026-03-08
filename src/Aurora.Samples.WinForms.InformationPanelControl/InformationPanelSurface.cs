using System.Reflection;

namespace Aurora.Samples.WinForms.InformationPanelControl;

internal sealed class InformationPanelSurface : UserControl
{
    private readonly Label _modeLabel;
    private readonly Panel _hostPanel;
    private readonly PublicSafeInformationPanel _fallbackPanel;
    private readonly AuroraInformationPanelBridge _auroraBridge;

    public InformationPanelSurface()
    {
        Dock = DockStyle.Fill;

        _modeLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(8, 6, 8, 0),
            ForeColor = Color.FromArgb(75, 85, 99),
            Text = "Public-safe metadata panel",
        };

        _hostPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0)
        };

        _fallbackPanel = new PublicSafeInformationPanel { Dock = DockStyle.Fill };
        _auroraBridge = new AuroraInformationPanelBridge();

        Controls.Add(_hostPanel);
        Controls.Add(_modeLabel);

        ShowFallback("Public-safe metadata panel");
    }

    public void RefreshSelection(LoopSelection? loop, SegmentSelection? segment)
    {
        if (loop is not null &&
            _auroraBridge.TryEnsureControl() &&
            _auroraBridge.TryRefresh(loop.AuroraLoopStandard, segment?.AuroraSegmentStandard))
        {
            if (_auroraBridge.Control?.Parent != _hostPanel)
            {
                _hostPanel.Controls.Clear();
                _hostPanel.Controls.Add(_auroraBridge.Control!);
            }

            _modeLabel.Text = "Aurora InformationPanel";
            return;
        }

        ShowFallback("Public-safe metadata panel");
        _fallbackPanel.RefreshDisplay(loop, segment);
    }

    private void ShowFallback(string label)
    {
        if (_fallbackPanel.Parent != _hostPanel)
        {
            _hostPanel.Controls.Clear();
            _hostPanel.Controls.Add(_fallbackPanel);
        }

        _modeLabel.Text = label;
    }

    private sealed class AuroraInformationPanelBridge
    {
        private const string ControlAssemblyName = "HIPAAsuite.AuroraWinFormsControlsLibrary";
        private const string ControlTypeName = "HIPAAsuite.AuroraWinFormsControlsLibrary.InformationPanelControl.InformationPanel";

        private object? _instance;
        private MethodInfo? _refreshDisplayMethod;

        public Control? Control => _instance as Control;

        public bool TryEnsureControl()
        {
            if (_instance is not null && _refreshDisplayMethod is not null)
            {
                return true;
            }

            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(static candidate => string.Equals(
                        candidate.GetName().Name,
                        ControlAssemblyName,
                        StringComparison.OrdinalIgnoreCase))
                    ?? Assembly.Load(ControlAssemblyName);

                var controlType = assembly.GetType(ControlTypeName, throwOnError: false);
                if (controlType is null)
                {
                    return false;
                }

                _instance = Activator.CreateInstance(controlType);
                _refreshDisplayMethod = controlType.GetMethod("RefreshDisplay");

                if (_instance is Control control)
                {
                    control.Dock = DockStyle.Fill;
                }

                return _instance is Control && _refreshDisplayMethod is not null;
            }
            catch
            {
                _instance = null;
                _refreshDisplayMethod = null;
                return false;
            }
        }

        public bool TryRefresh(object? loopStandard, object? segmentStandard)
        {
            if (!TryEnsureControl() || _instance is null || _refreshDisplayMethod is null)
            {
                return false;
            }

            var parameters = _refreshDisplayMethod.GetParameters();
            if (parameters.Length != 2)
            {
                return false;
            }

            if (!IsCompatible(parameters[0].ParameterType, loopStandard) ||
                !IsCompatible(parameters[1].ParameterType, segmentStandard))
            {
                return false;
            }

            _refreshDisplayMethod.Invoke(_instance, [loopStandard, segmentStandard]);
            return true;
        }

        private static bool IsCompatible(Type parameterType, object? value)
            => value is null || parameterType.IsInstanceOfType(value);
    }
}

internal sealed class PublicSafeInformationPanel : UserControl
{
    private readonly Button _loopButton;
    private readonly Button _segmentButton;
    private readonly Panel _contentPanel;
    private readonly DetailListPanel _loopPanel;
    private readonly DetailListPanel _segmentPanel;
    private LoopSelection? _currentLoop;
    private SegmentSelection? _currentSegment;

    public PublicSafeInformationPanel()
    {
        Dock = DockStyle.Fill;

        _loopButton = new Button
        {
            Text = "Loop",
            AutoSize = true,
            Margin = new Padding(0, 0, 8, 0)
        };
        _loopButton.Click += (_, _) => ShowLoop();

        _segmentButton = new Button
        {
            Text = "Segment",
            AutoSize = true,
        };
        _segmentButton.Click += (_, _) => ShowSegment();

        var buttonRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8, 8, 8, 0)
        };
        buttonRow.Controls.Add(_loopButton);
        buttonRow.Controls.Add(_segmentButton);

        _contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 4, 8, 8)
        };

        _loopPanel = new DetailListPanel("Loop metadata");
        _segmentPanel = new DetailListPanel("Segment metadata");

        Controls.Add(_contentPanel);
        Controls.Add(buttonRow);
    }

    public void RefreshDisplay(LoopSelection? loop, SegmentSelection? segment)
    {
        _currentLoop = loop;
        _currentSegment = segment;

        _loopPanel.UpdateValues(loop?.Metadata, loop?.Segments.Select(static item => item.Id));

        IReadOnlyDictionary<string, string>? segmentMetadata = segment?.Metadata;
        IEnumerable<string>? elementLines = segment?.Elements
            .Select((value, index) => index == 0 ? $"ID = {value}" : $"E{index:00} = {value}");

        _segmentPanel.UpdateValues(segmentMetadata, elementLines);

        _loopButton.Enabled = loop is not null;
        _segmentButton.Enabled = segment is not null;

        if (segment is not null)
        {
            ShowSegment();
            return;
        }

        ShowLoop();
    }

    private void ShowLoop()
    {
        if (_currentLoop is null)
        {
            _loopPanel.UpdateValues(
                new Dictionary<string, string> { ["Selection"] = "Choose a loop or segment from the tree." },
                null);
        }

        ReplaceContent(_loopPanel);
    }

    private void ShowSegment()
    {
        if (_currentSegment is null)
        {
            ShowLoop();
            return;
        }

        ReplaceContent(_segmentPanel);
    }

    private void ReplaceContent(Control control)
    {
        if (control.Parent == _contentPanel)
        {
            return;
        }

        _contentPanel.Controls.Clear();
        control.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(control);
    }
}

internal sealed class DetailListPanel : UserControl
{
    private readonly GroupBox _metadataGroup;
    private readonly ListView _metadataList;
    private readonly GroupBox _detailGroup;
    private readonly ListBox _detailList;

    public DetailListPanel(string title)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        _metadataList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        _metadataList.Columns.Add("Field", 170);
        _metadataList.Columns.Add("Value", 360);

        _metadataGroup = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill
        };
        _metadataGroup.Controls.Add(_metadataList);

        _detailList = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false
        };

        _detailGroup = new GroupBox
        {
            Text = "Details",
            Dock = DockStyle.Fill
        };
        _detailGroup.Controls.Add(_detailList);

        layout.Controls.Add(_metadataGroup, 0, 0);
        layout.Controls.Add(_detailGroup, 0, 1);
        Controls.Add(layout);
    }

    public void UpdateValues(IReadOnlyDictionary<string, string>? metadata, IEnumerable<string>? details)
    {
        _metadataList.BeginUpdate();
        _metadataList.Items.Clear();

        if (metadata is not null)
        {
            foreach (var pair in metadata)
            {
                var item = new ListViewItem(pair.Key);
                item.SubItems.Add(pair.Value);
                _metadataList.Items.Add(item);
            }
        }

        _metadataList.AutoResizeColumns(ColumnHeaderAutoResizeStyle.ColumnContent);
        _metadataList.EndUpdate();

        _detailList.BeginUpdate();
        _detailList.Items.Clear();
        if (details is not null)
        {
            foreach (var line in details)
            {
                _detailList.Items.Add(line);
            }
        }
        _detailList.EndUpdate();
    }
}
