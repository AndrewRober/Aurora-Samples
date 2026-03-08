namespace Aurora.Samples.WinForms.InformationPanelControl;

internal sealed class MainForm : Form
{
    private readonly TreeView _selectionTree;
    private readonly ListBox _issuesList;
    private readonly Label _sourceLabel;
    private readonly Label _summaryLabel;
    private readonly Label _selectionLabel;
    private readonly TextBox _rawSegmentTextBox;
    private readonly InformationPanelSurface _informationPanelSurface;
    private readonly OpenFileDialog _openFileDialog;

    private string SamplePath => Path.Combine(AppContext.BaseDirectory, "Samples", "sample-837.synthetic.edi");

    public MainForm()
    {
        Text = "Aurora InformationPanel Sample";
        Width = 1240;
        Height = 760;
        MinimumSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterScreen;

        _openFileDialog = new OpenFileDialog
        {
            Filter = "EDI files (*.edi;*.txt)|*.edi;*.txt|All files (*.*)|*.*",
            Title = "Open EDI File"
        };

        var loadSampleButton = new Button
        {
            Text = "Load bundled sample",
            AutoSize = true
        };
        loadSampleButton.Click += (_, _) => LoadDocument(SamplePath);

        var openFileButton = new Button
        {
            Text = "Open EDI file...",
            AutoSize = true
        };
        openFileButton.Click += (_, _) => OpenDocument();

        _sourceLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(55, 65, 81),
            Margin = new Padding(20, 8, 0, 0)
        };

        _summaryLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 8, 8, 0),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
        };

        var headerPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 8, 8, 0)
        };
        headerPanel.Controls.Add(loadSampleButton);
        headerPanel.Controls.Add(openFileButton);
        headerPanel.Controls.Add(_sourceLabel);

        _selectionTree = new TreeView
        {
            Dock = DockStyle.Fill,
            HideSelection = false
        };
        _selectionTree.AfterSelect += OnSelectionChanged;

        _issuesList = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false
        };

        var leftTabs = new TabControl
        {
            Dock = DockStyle.Fill
        };
        var nodesTab = new TabPage("Selections");
        nodesTab.Controls.Add(_selectionTree);
        var issuesTab = new TabPage("Validation");
        issuesTab.Controls.Add(_issuesList);
        leftTabs.TabPages.Add(nodesTab);
        leftTabs.TabPages.Add(issuesTab);

        _selectionLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(8, 8, 8, 0),
            ForeColor = Color.FromArgb(31, 41, 55)
        };

        _informationPanelSurface = new InformationPanelSurface
        {
            Dock = DockStyle.Fill
        };

        _rawSegmentTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9.5F, FontStyle.Regular),
            BackColor = Color.White
        };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 70));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 30));

        rightLayout.Controls.Add(_selectionLabel, 0, 0);
        rightLayout.Controls.Add(_informationPanelSurface, 0, 1);
        rightLayout.Controls.Add(CreateRawGroup(), 0, 2);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 360
        };
        split.Panel1.Controls.Add(leftTabs);
        split.Panel2.Controls.Add(rightLayout);

        Controls.Add(split);
        Controls.Add(_summaryLabel);
        Controls.Add(headerPanel);

        Load += (_, _) => LoadDocument(SamplePath);
    }

    private GroupBox CreateRawGroup()
    {
        var group = new GroupBox
        {
            Text = "Raw segment preview",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        group.Controls.Add(_rawSegmentTextBox);
        return group;
    }

    private void OpenDocument()
    {
        if (_openFileDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        LoadDocument(_openFileDialog.FileName);
    }

    private void LoadDocument(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            var document = SampleEdiLoader.Load(fullPath);
            BindDocument(document);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Unable to load EDI file", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BindDocument(SampleEdiDocument document)
    {
        _sourceLabel.Text = document.SourcePath;
        _summaryLabel.Text =
            $"Mode: {document.Mode}   Segments: {document.SegmentCount}   Loops: {document.Loops.Count}   " +
            $"Validation issues: {document.Issues.Count}";

        _issuesList.BeginUpdate();
        _issuesList.Items.Clear();
        foreach (var issue in document.Issues)
        {
            _issuesList.Items.Add(issue);
        }
        if (document.Issues.Count == 0)
        {
            _issuesList.Items.Add("No validation issues.");
        }
        _issuesList.EndUpdate();

        _selectionTree.BeginUpdate();
        _selectionTree.Nodes.Clear();
        foreach (var loop in document.Loops)
        {
            var loopNode = new TreeNode($"{loop.Id} {loop.Name}")
            {
                Tag = new SelectionItem(loop, null)
            };

            foreach (var segment in loop.Segments)
            {
                loopNode.Nodes.Add(new TreeNode($"{segment.Id}  line {segment.LineNumber}  {segment.Description}")
                {
                    Tag = new SelectionItem(loop, segment)
                });
            }

            _selectionTree.Nodes.Add(loopNode);
        }
        _selectionTree.ExpandAll();
        _selectionTree.EndUpdate();

        if (_selectionTree.Nodes.Count > 0)
        {
            _selectionTree.SelectedNode = _selectionTree.Nodes[0];
        }
        else
        {
            UpdateSelection(null);
        }
    }

    private void OnSelectionChanged(object? sender, TreeViewEventArgs e)
        => UpdateSelection(e.Node?.Tag as SelectionItem);

    private void UpdateSelection(SelectionItem? item)
    {
        if (item is null)
        {
            _selectionLabel.Text = "Selection: none";
            _rawSegmentTextBox.Text = string.Empty;
            _informationPanelSurface.RefreshSelection(null, null);
            return;
        }

        var loop = item.Loop;
        var segment = item.Segment;

        _selectionLabel.Text = segment is null
            ? $"Selection: loop {loop.Id} at line {loop.StartLineNumber}"
            : $"Selection: segment {segment.Id} at line {segment.LineNumber} in {loop.Id}";

        _rawSegmentTextBox.Text = segment?.RawText ?? string.Join(Environment.NewLine, loop.Segments.Select(static selection => selection.RawText));
        _informationPanelSurface.RefreshSelection(loop, segment);
    }
}
