#if LOCAL_AURORA_SOURCE
using AuroraParser;

using HIPAAsuite.AuroraParser.CodeSets;
using HIPAAsuite.AuroraWinFormsControlsLibrary;
using HIPAAsuite.AuroraWinFormsControlsLibrary.FileSummaryControl;
using HIPAAsuite.AuroraWinFormsControlsLibrary.InformationPanelControl;
using HIPAAsuite.Data;
using HIPAAsuite.Licensing;

namespace Aurora.Samples.WinForms.FileNavigatorControl;

internal sealed class MainForm : Form
{
    private readonly FileNavigatorTreeView _fileNavigatorTreeView;
    private readonly InformationPanel _informationPanel;
    private readonly LoopInformationPanel _loopInformationPanel;
    private readonly SegmentInformationPanel _segmentInformationPanel;
    private readonly ErrorsDataGridViewPanel _errorsPanel;
    private readonly FileSummary _fileSummary;
    private readonly TextBox _goToLineTextBox;
    private readonly TextBox _callbackLineTextBox;
    private readonly TextBox _lineNumberTextBox;
    private readonly TextBox _lineTextBox;
    private readonly TextBox _nodeTypeTextBox;
    private readonly TextBox _nodeTagTextBox;
    private readonly TextBox _linesTextBox;
    private readonly Label _statusLabel;
    private readonly OpenFileDialog _openFileDialog;

    private CancellationTokenSource? _loadCts;
    private CommonEDIHandler? _handler;

    private string SamplePath => Path.Combine(Path.GetDirectoryName(typeof(MainForm).Assembly.Location)!, "SampleData", "claim-837p.deidentified.edi");

    public MainForm()
    {
        Text = "Aurora FileNavigatorControl Sample";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1400, 920);

        _fileNavigatorTreeView = new FileNavigatorTreeView
        {
            Dock = DockStyle.Fill,
            DisplayLoops = true,
            DisplaySegments = true,
            DisplaySpacers = true,
            DisplayValidationErrors = true,
            FlatCollapseLevel = 3,
            HierarchicalCollapseLevel = 5,
            ShowCollapseLevelTrackBar = true,
            ShowNavigationStyleToggle = true,
            NavigationStyle = NavigatorType.Flat
        };
        _informationPanel = new InformationPanel { Dock = DockStyle.Fill };
        _loopInformationPanel = new LoopInformationPanel { Dock = DockStyle.Fill };
        _segmentInformationPanel = new SegmentInformationPanel { Dock = DockStyle.Fill };
        _errorsPanel = new ErrorsDataGridViewPanel { Dock = DockStyle.Fill };
        _fileSummary = new FileSummary { Dock = DockStyle.Fill };

        _goToLineTextBox = new TextBox { Text = "1", Dock = DockStyle.Left, Width = 110 };
        _callbackLineTextBox = CreateReadOnlyTextBox();
        _lineNumberTextBox = CreateReadOnlyTextBox();
        _lineTextBox = CreateReadOnlyTextBox(multiline: true);
        _lineTextBox.Height = 40;
        _nodeTypeTextBox = CreateReadOnlyTextBox();
        _nodeTagTextBox = CreateReadOnlyTextBox(multiline: true);
        _linesTextBox = CreateReadOnlyTextBox(multiline: true);
        _statusLabel = new Label { Dock = DockStyle.Top, Height = 24, Padding = new Padding(12, 4, 12, 0) };

        _openFileDialog = new OpenFileDialog
        {
            Filter = "EDI files (*.edi;*.txt)|*.edi;*.txt|All files (*.*)|*.*",
            Title = "Open de-identified EDI sample"
        };

        _fileNavigatorTreeView.OnNodeChangeGetLineNumber += lineNumber => _callbackLineTextBox.Text = lineNumber.ToString();
        _fileNavigatorTreeView.OnNodeChange += node =>
        {
            if (node.Tag is NodeTagWrapper wrapper)
            {
                ApplyNodeSelection(wrapper);
            }
        };
        _fileNavigatorTreeView.ErrorsDataGridViewPanel = _errorsPanel;
        _fileNavigatorTreeView.InformationPanel = _informationPanel;
        _errorsPanel.CurrentLineNumberChanged += (_, lineNumber) =>
        {
            if (lineNumber.HasValue)
            {
                _fileNavigatorTreeView.GoToNodeAtLine(lineNumber.Value);
            }
        };

        Controls.Add(BuildRoot());
        Controls.Add(_statusLabel);
        Controls.Add(BuildToolbar());

        Shown += async (_, _) => await LoadSampleAsync(SamplePath);
    }

    private Control BuildToolbar()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(12, 8, 12, 0) };
        panel.Controls.Add(CreateButton("Load de-identified sample", async (_, _) => await LoadSampleAsync(SamplePath)));
        panel.Controls.Add(CreateButton("Open file...", async (_, _) =>
        {
            if (_openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                await LoadSampleAsync(_openFileDialog.FileName);
            }
        }));
        return panel;
    }

    private Control BuildRoot()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 305));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 28));

        var nav = Wrap("File Navigator", _fileNavigatorTreeView);
        root.Controls.Add(nav, 0, 0);
        root.SetRowSpan(nav, 2);
        root.Controls.Add(BuildControlsColumn(), 1, 0);
        root.Controls.Add(BuildDebugGroup(), 2, 0);
        root.Controls.Add(BuildTabs(), 3, 0);
        var errors = Wrap("Validation Errors", _errorsPanel);
        root.Controls.Add(errors, 1, 1);
        root.SetColumnSpan(errors, 3);
        return root;
    }

    private Control BuildControlsColumn()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(6, 0, 6, 0) };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 188));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        panel.Controls.Add(BuildGoToLineGroup(), 0, 0);
        panel.Controls.Add(Wrap("Navigation call back test", _callbackLineTextBox), 0, 1);
        panel.Controls.Add(CreateButton("Toggle file navigator view", (_, _) => _fileNavigatorTreeView.ToggleNavigation()), 0, 2);
        panel.Controls.Add(CreateButton("Toggle Trackbar", (_, _) => _fileNavigatorTreeView.ToggleTrackBarVisibility()), 0, 3);
        panel.Controls.Add(CreateButton("Toggle Navigation Style button", (_, _) => _fileNavigatorTreeView.ToggleNavigationBtnVisibility()), 0, 4);
        panel.Controls.Add(BuildTestsGroup(), 0, 5);
        panel.Controls.Add(Wrap("File Summary", _fileSummary), 0, 6);
        return panel;
    }

    private Control BuildTestsGroup()
    {
        var group = new GroupBox { Text = "Tests", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateButton("Reload current sample", async (_, _) => await LoadSampleAsync(SamplePath)), 0, 0);
        layout.Controls.Add(CreateButton("Open de-identified file...", async (_, _) =>
        {
            if (_openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                await LoadSampleAsync(_openFileDialog.FileName);
            }
        }), 0, 1);

        layout.Controls.Add(Wrap("Sample source", new Label
        {
            Dock = DockStyle.Fill,
            Text = "De-identified 837P sample copied from the public sample set.",
            TextAlign = ContentAlignment.MiddleLeft
        }), 0, 2);
        layout.Controls.Add(CreateButton("Select first line", (_, _) => _fileNavigatorTreeView.GoToNodeAtLine(1)), 0, 3);
        layout.Controls.Add(CreateButton("Return to root line", (_, _) => _fileNavigatorTreeView.GoToNodeAtLine(1)), 0, 4);

        group.Controls.Add(layout);
        return group;
    }

    private Control BuildGoToLineGroup()
    {
        var group = new GroupBox { Text = "Go to line test", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var button = new Button { Text = "Go", Dock = DockStyle.Right, Width = 64 };
        button.Click += (_, _) =>
        {
            if (int.TryParse(_goToLineTextBox.Text, out var lineNumber))
            {
                _fileNavigatorTreeView.GoToNodeAtLine(lineNumber);
            }
        };
        group.Controls.Add(button);
        group.Controls.Add(_goToLineTextBox);
        return group;
    }

    private Control BuildDebugGroup()
    {
        var group = new GroupBox { Text = "Segment Debug Information", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(CreateLabel("Line Number :"), 0, 0);
        layout.Controls.Add(_lineNumberTextBox, 1, 0);
        layout.Controls.Add(CreateLabel("Line :"), 0, 1);
        layout.Controls.Add(_lineTextBox, 1, 1);
        layout.Controls.Add(CreateLabel("Node Type :"), 0, 2);
        layout.Controls.Add(_nodeTypeTextBox, 1, 2);
        layout.Controls.Add(CreateLabel("Node Tag :"), 0, 3);
        layout.Controls.Add(_nodeTagTextBox, 1, 3);
        layout.Controls.Add(CreateLabel("Lines :"), 0, 4);
        layout.Controls.Add(_linesTextBox, 1, 4);
        group.Controls.Add(layout);
        return group;
    }

    private Control BuildTabs()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var infoTab = new TabPage("Information Panel");
        infoTab.Controls.Add(_informationPanel);
        var loopTab = new TabPage("Loop Information Panel");
        loopTab.Controls.Add(_loopInformationPanel);
        var segmentTab = new TabPage("Segment Information Panel");
        segmentTab.Controls.Add(_segmentInformationPanel);
        tabs.TabPages.Add(infoTab);
        tabs.TabPages.Add(loopTab);
        tabs.TabPages.Add(segmentTab);
        return tabs;
    }

    private async Task LoadSampleAsync(string samplePath)
    {
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var token = _loadCts.Token;
        UseWaitCursor = true;
        Enabled = false;
        _statusLabel.Text = $"Loading {Path.GetFileName(samplePath)}...";

        try
        {
            var session = await Task.Run(() => AuroraRuntimeLoader.Prepare(samplePath), token);
            token.ThrowIfCancellationRequested();

            _handler?.Dispose();
            _handler = session.Handler;
            _fileNavigatorTreeView.validator = session.Validator;
            _errorsPanel.validator = session.Validator;
            _fileSummary.interchanges = session.Handler.Interchanges;
            _statusLabel.Text = $"Loaded de-identified sample: {Path.GetFileName(samplePath)}";
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _statusLabel.Text = ex.Message;
            _nodeTagTextBox.Text = ex.ToString();
        }
        finally
        {
            Enabled = true;
            UseWaitCursor = false;
        }
    }

    private void ApplyNodeSelection(NodeTagWrapper wrapper)
    {
        _lineNumberTextBox.Text = wrapper.LineNumber.ToString();
        _lineTextBox.Text = wrapper.Line;
        _linesTextBox.Text = string.Join(Environment.NewLine, wrapper.Lines ?? new List<string>());
        _nodeTagTextBox.Text = ObjectInspector.InspectObject(wrapper.NodeTag);
        _nodeTypeTextBox.Text = wrapper.NodeType.ToString();

        if (wrapper.NodeTag is LoopStandard loop)
        {
            _loopInformationPanel.Loop = loop;
        }
        else if (wrapper.NodeTag is KeyValuePair<SegmentStandard, Segment> segmentPair)
        {
            _segmentInformationPanel.Segment = segmentPair.Key;
        }
    }

    private static GroupBox Wrap(string title, Control child)
    {
        var group = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(8) };
        child.Dock = DockStyle.Fill;
        group.Controls.Add(child);
        return group;
    }

    private static TextBox CreateReadOnlyTextBox(bool multiline = false)
        => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Both : ScrollBars.None,
            BackColor = Color.White,
            Font = multiline ? new Font("Consolas", 9F, FontStyle.Regular) : SystemFonts.DefaultFont
        };

    private static Button CreateButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        button.Click += handler;
        return button;
    }

    private static Label CreateLabel(string text)
        => new() { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
}

#else
namespace Aurora.Samples.WinForms.FileNavigatorControl;

internal sealed class MainForm : Form
{
    public MainForm()
    {
        Text = "Aurora FileNavigatorControl Sample";
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Local Aurora source repo was not found. This sample expects HIPAAsuiteAuroraParserRepublishFork beside Aurora-Samples.",
            TextAlign = ContentAlignment.MiddleCenter
        });
    }
}
#endif
