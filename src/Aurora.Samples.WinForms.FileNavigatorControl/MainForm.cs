using System.Reflection;

namespace Aurora.Samples.WinForms.FileNavigatorControl;

internal sealed class MainForm : Form
{
    private readonly Label _status = new() { Dock = DockStyle.Top, Height = 48, TextAlign = ContentAlignment.MiddleLeft };
    private readonly TreeView _fallbackTree = new() { Dock = DockStyle.Fill };

    public MainForm()
    {
        Text = "Aurora FileNavigatorControl Sample";
        Width = 960;
        Height = 640;

        var openButton = new Button { Text = "Open Sample EDI", Dock = DockStyle.Top, Height = 36 };
        openButton.Click += (_, _) => PopulateFallbackTree();

        Controls.Add(_fallbackTree);
        Controls.Add(openButton);
        Controls.Add(_status);

        Load += (_, _) => InitializeNavigator();
    }

    private void InitializeNavigator()
    {
        var assembly = TryLoadAuroraAssembly();
        if (assembly is null)
        {
            _status.Text = "Aurora WinForms package not loaded. Fallback tree shows the hosting pattern.";
            PopulateFallbackTree();
            return;
        }

        var navigatorType = assembly.GetType("HIPAAsuite.AuroraWinFormsControlsLibrary.FileNavigatorTreeView");
        if (navigatorType is null)
        {
            _status.Text = "Aurora assembly loaded, but FileNavigatorTreeView was not found.";
            PopulateFallbackTree();
            return;
        }

        if (Activator.CreateInstance(navigatorType) is not Control navigator)
        {
            _status.Text = "FileNavigatorTreeView could not be instantiated.";
            PopulateFallbackTree();
            return;
        }

        navigator.Dock = DockStyle.Fill;
        Controls.Remove(_fallbackTree);
        Controls.Add(navigator);
        navigator.BringToFront();
        _status.Text = "Aurora FileNavigatorTreeView loaded. Wire your validator and line-navigation callback here.";
    }

    private void PopulateFallbackTree()
    {
        _fallbackTree.Nodes.Clear();
        var interchange = _fallbackTree.Nodes.Add("Interchange ISA/IEA");
        var group = interchange.Nodes.Add("Functional Group GS/GE");
        var transaction = group.Nodes.Add("Transaction Set ST/SE");
        transaction.Nodes.Add("NM1 Submitter");
        transaction.Nodes.Add("HL Billing Provider");
        transaction.Nodes.Add("CLM Claim");
        interchange.ExpandAll();
    }

    private static Assembly? TryLoadAuroraAssembly()
    {
        try
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(assembly => string.Equals(assembly.GetName().Name, "HIPAAsuite.AuroraWinFormsControlsLibrary", StringComparison.OrdinalIgnoreCase))
                ?? Assembly.Load("HIPAAsuite.AuroraWinFormsControlsLibrary");
        }
        catch
        {
            return null;
        }
    }
}
