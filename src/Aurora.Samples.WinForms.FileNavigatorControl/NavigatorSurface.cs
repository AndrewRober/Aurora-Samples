using System.Reflection;

namespace Aurora.Samples.WinForms.FileNavigatorControl;

internal sealed class NavigatorSurface
{
    private readonly TreeView _fallbackTreeView;
    private Control? _activeControl;
    private object? _auroraControl;

    public NavigatorSurface()
    {
        _fallbackTreeView = new TreeView
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            HideSelection = false
        };

        _fallbackTreeView.AfterSelect += (_, args) =>
        {
            if (args.Node?.Tag is EdiNavigationNode node)
            {
                LineNumberRequested?.Invoke(this, node.LineNumber);
                SelectionChanged?.Invoke(this, $"{node.Label} selected.");
            }
        };

        _fallbackTreeView.NodeMouseDoubleClick += (_, args) =>
        {
            if (args.Node?.Tag is EdiNavigationNode node)
            {
                LineNumberRequested?.Invoke(this, node.LineNumber);
            }
        };
    }

    public event EventHandler<int>? LineNumberRequested;

    public event EventHandler<string>? SelectionChanged;

    public string StatusText { get; private set; } = "Using sample fallback navigation.";

    public Control CreateControl()
    {
        if (_activeControl is not null)
        {
            return _activeControl;
        }

        if (TryCreateAuroraControl(out var control, out var status))
        {
            _activeControl = control;
            StatusText = status;
        }
        else
        {
            _activeControl = _fallbackTreeView;
            StatusText = status;
        }

        return _activeControl;
    }

    public Control LoadDocument(ParsedEdiDocument document, bool hierarchical)
    {
        if (_auroraControl is not null && TryBindAuroraControl(document, hierarchical, out var liveStatus))
        {
            StatusText = liveStatus;
            return (Control)_auroraControl;
        }

        StatusText = _auroraControl is null
            ? "Aurora FileNavigatorTreeView not available. Showing the public-safe fallback tree."
            : "Aurora FileNavigatorTreeView loaded, but a live validator could not be assigned. Showing the public-safe fallback tree.";

        LoadFallbackTree(document, hierarchical);
        _activeControl = _fallbackTreeView;
        return _fallbackTreeView;
    }

    private void LoadFallbackTree(ParsedEdiDocument document, bool hierarchical)
    {
        _fallbackTreeView.BeginUpdate();
        _fallbackTreeView.Nodes.Clear();

        foreach (var node in hierarchical ? document.HierarchicalNodes : document.FlatNodes)
        {
            _fallbackTreeView.Nodes.Add(CreateNode(node));
        }

        _fallbackTreeView.ExpandAll();
        _fallbackTreeView.EndUpdate();
    }

    private static TreeNode CreateNode(EdiNavigationNode source)
    {
        var node = new TreeNode(source.Label) { Tag = source };
        foreach (var child in source.Children)
        {
            node.Nodes.Add(CreateNode(child));
        }

        return node;
    }

    private bool TryCreateAuroraControl(out Control control, out string status)
    {
        control = _fallbackTreeView;
        status = "Aurora FileNavigatorTreeView not available. Showing the public-safe fallback tree.";

        var assembly = ReflectionHelpers.TryLoadAssembly("HIPAAsuite.AuroraWinFormsControlsLibrary");
        if (assembly is null)
        {
            return false;
        }

        var controlType = assembly
            .GetTypes()
            .FirstOrDefault(type => string.Equals(type.Name, "FileNavigatorTreeView", StringComparison.OrdinalIgnoreCase));

        if (controlType is null)
        {
            status = "AuroraWinFormsControlsLibrary loaded, but FileNavigatorTreeView was not found. Showing the public-safe fallback tree.";
            return false;
        }

        if (Activator.CreateInstance(controlType) is not Control liveControl)
        {
            status = "FileNavigatorTreeView could not be instantiated. Showing the public-safe fallback tree.";
            return false;
        }

        liveControl.Dock = DockStyle.Fill;
        _auroraControl = liveControl;
        HookAuroraEvents(liveControl);
        control = liveControl;
        status = "Aurora FileNavigatorTreeView loaded. Waiting for a live Aurora validator.";
        return true;
    }

    private void HookAuroraEvents(object liveControl)
    {
        foreach (var eventInfo in liveControl.GetType().GetEvents(BindingFlags.Instance | BindingFlags.Public))
        {
            if (eventInfo.EventHandlerType is null)
            {
                continue;
            }

            if (eventInfo.Name.Contains("select", StringComparison.OrdinalIgnoreCase))
            {
                var handler = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, nameof(HandleAuroraSelectionChanged), false);
                if (handler is not null)
                {
                    eventInfo.AddEventHandler(liveControl, handler);
                }
            }
            else if (eventInfo.Name.Contains("line", StringComparison.OrdinalIgnoreCase)
                || eventInfo.Name.Contains("navigate", StringComparison.OrdinalIgnoreCase))
            {
                var handler = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, nameof(HandleAuroraLineNavigation), false);
                if (handler is not null)
                {
                    eventInfo.AddEventHandler(liveControl, handler);
                }
            }
        }
    }

    private void HandleAuroraSelectionChanged(object? sender, EventArgs args)
    {
        var detail = ReadInterestingValue(args, "LineNumber")
            ?? ReadInterestingValue(args, "Message")
            ?? ReadInterestingValue(args, "Text")
            ?? "Aurora selection changed.";

        SelectionChanged?.Invoke(this, detail);

        if (TryConvertLineNumber(detail, out var lineNumber))
        {
            LineNumberRequested?.Invoke(this, lineNumber);
        }
    }

    private void HandleAuroraLineNavigation(object? sender, EventArgs args)
    {
        var candidate = ReadInterestingValue(args, "LineNumber")
            ?? ReadInterestingValue(args, "Line")
            ?? ReadInterestingValue(args, "TargetLineNumber")
            ?? args.ToString();

        if (TryConvertLineNumber(candidate, out var lineNumber))
        {
            LineNumberRequested?.Invoke(this, lineNumber);
        }
    }

    private static string? ReadInterestingValue(object? instance, string propertyName)
    {
        if (instance is null)
        {
            return null;
        }

        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        return property?.GetValue(instance)?.ToString();
    }

    private bool TryBindAuroraControl(ParsedEdiDocument document, bool hierarchical, out string status)
    {
        status = "Aurora FileNavigatorTreeView loaded. Waiting for a live Aurora validator.";
        if (_auroraControl is null)
        {
            return false;
        }

        if (!TryCreateAuroraValidator(document, out var validator, out var validatorStatus))
        {
            status = validatorStatus;
            return false;
        }

        var validatorProperty = _auroraControl
            .GetType()
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(property => string.Equals(property.Name, "Validator", StringComparison.OrdinalIgnoreCase));

        if (validatorProperty is null || !validatorProperty.CanWrite)
        {
            status = "Aurora FileNavigatorTreeView loaded, but no writable Validator property was found.";
            return false;
        }

        if (!validatorProperty.PropertyType.IsInstanceOfType(validator))
        {
            status = $"Aurora FileNavigatorTreeView expected validator type {validatorProperty.PropertyType.Name}, but the sample produced {validator.GetType().Name}.";
            return false;
        }

        validatorProperty.SetValue(_auroraControl, validator);
        SetAuroraNavigationMode(hierarchical);
        status = "Aurora FileNavigatorTreeView is displaying the live Aurora validator.";
        SelectionChanged?.Invoke(this, "Aurora validator assigned to FileNavigatorTreeView.");
        return true;
    }

    private void SetAuroraNavigationMode(bool hierarchical)
    {
        if (_auroraControl is null)
        {
            return;
        }

        var boolValue = !hierarchical;
        var candidates = _auroraControl.GetType()
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanWrite && property.PropertyType == typeof(bool))
            .ToList();

        foreach (var property in candidates)
        {
            if (property.Name.Contains("Flat", StringComparison.OrdinalIgnoreCase))
            {
                property.SetValue(_auroraControl, boolValue);
                return;
            }

            if (property.Name.Contains("Hier", StringComparison.OrdinalIgnoreCase))
            {
                property.SetValue(_auroraControl, hierarchical);
                return;
            }
        }
    }

    private static bool TryCreateAuroraValidator(ParsedEdiDocument document, out object validator, out string status)
    {
        validator = new object();
        status = "Aurora parser assembly was not available, so the sample cannot create a live validator.";

        var parserAssembly = ReflectionHelpers.TryLoadAssembly("HIPAAsuite.AuroraParser");
        if (parserAssembly is null)
        {
            return false;
        }

        var candidateTypes = parserAssembly.GetTypes()
            .Where(type => type.IsPublic)
            .ToList();

        var parserType = candidateTypes.FirstOrDefault(type => string.Equals(type.Name, "LazyParserLite", StringComparison.OrdinalIgnoreCase))
            ?? candidateTypes.FirstOrDefault(type => string.Equals(type.Name, "CommonEDIHandler", StringComparison.OrdinalIgnoreCase));

        if (parserType is null)
        {
            status = "Aurora parser assembly loaded, but the sample could not locate LazyParserLite or CommonEDIHandler.";
            return false;
        }

        object? parserInstance;

        try
        {
            parserInstance = Activator.CreateInstance(parserType);
        }
        catch (Exception ex)
        {
            status = $"Aurora parser type {parserType.Name} could not be instantiated: {ex.Message}";
            return false;
        }

        if (parserInstance is null)
        {
            status = $"Aurora parser type {parserType.Name} returned a null instance.";
            return false;
        }

        var invocationTargets = parserType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(method => method.Name.Contains("parse", StringComparison.OrdinalIgnoreCase)
                || method.Name.Contains("load", StringComparison.OrdinalIgnoreCase))
            .OrderBy(method => method.GetParameters().Length)
            .ToList();

        foreach (var method in invocationTargets)
        {
            var parameters = method.GetParameters();
            object?[]? args = parameters.Length switch
            {
                1 when parameters[0].ParameterType == typeof(string) && File.Exists(document.SourcePath) => [document.SourcePath],
                1 when parameters[0].ParameterType == typeof(string) => [document.SourceText],
                _ => null
            };

            if (args is null)
            {
                continue;
            }

            try
            {
                var result = method.Invoke(parserInstance, args);
                if (TryFindValidator(result, out validator) || TryFindValidator(parserInstance, out validator))
                {
                    status = $"Aurora parser method {parserType.Name}.{method.Name} produced a validator instance.";
                    return true;
                }
            }
            catch
            {
                // The sample only needs a best-effort reflective handoff and should not fail the demo path here.
            }
        }

        status = "Aurora parser assembly loaded, but the sample could not discover a validator instance from the public entry points.";
        return false;
    }

    private static bool TryFindValidator(object? source, out object validator)
    {
        validator = new object();
        if (source is null)
        {
            return false;
        }

        var sourceType = source.GetType();
        if (sourceType.Name.Contains("Validator", StringComparison.OrdinalIgnoreCase))
        {
            validator = source;
            return true;
        }

        foreach (var property in sourceType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!property.CanRead)
            {
                continue;
            }

            if (!property.Name.Contains("Validator", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = property.GetValue(source);
            if (value is not null)
            {
                validator = value;
                return true;
            }
        }

        return false;
    }

    private static bool TryConvertLineNumber(string? candidate, out int lineNumber)
    {
        if (int.TryParse(candidate, out lineNumber))
        {
            return true;
        }

        lineNumber = 0;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        var digits = new string(candidate.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out lineNumber);
    }
}
