#if LOCAL_AURORA_SOURCE
using AuroraParser;

using HIPAAsuite.AuroraParser.CodeSets;
using HIPAAsuite.Data;
using HIPAAsuite.Licensing;

namespace Aurora.Samples.WinForms.InformationPanelControl;

internal static class AuroraRuntimeLoader
{
    private static readonly object Sync = new();
    private static bool _initialized;

    public static AuroraSession Prepare(string samplePath)
    {
        EnsureInitialized();

        var handler = new CommonEDIHandler();
        var parser = new LazyParserLite(handler);
        parser.ParseAsync(samplePath).GetAwaiter().GetResult();

        var interchange = handler.Interchanges.FirstOrDefault()
            ?? throw new InvalidOperationException("The de-identified sample did not produce an interchange.");

        var validator = Validator.GetValidator(interchange);
        validator.ValidateInterchange();
        return new AuroraSession(handler, validator);
    }

    private static void EnsureInitialized()
    {
        lock (Sync)
        {
            if (_initialized)
            {
                return;
            }

            LicenseManager.Authenticate(Environment.GetEnvironmentVariable("AURORA_LICENSE_TOKEN") ?? "HIPAAsuite@2024!..");
            APFFactory.Initialize(APFFileEnum.Claim_5010x222A1);

            CsvLoader.Instance.StartLoading(new Dictionary<string, CsvLoader.CsvLoadRequest>
            {
                { CsvFileEnum.ICM9_Diags.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
                { CsvFileEnum.ICM9_Procs.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
                { CsvFileEnum.ICD10_Diags.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
                { CsvFileEnum.ICD10_Procs.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
                { CsvFileEnum.States.ToString(), new CsvLoader.CsvLoadRequest(1, hasHeader: false) },
                { CsvFileEnum.ZipCodes.ToString(), new CsvLoader.CsvLoadRequest(2, hasHeader: false) },
                { CsvFileEnum.CountryCodes_ISO_3166_1.ToString(), new CsvLoader.CsvLoadRequest(0, hasHeader: false) },
                { CsvFileEnum.Subdivisions_ISO_3166_2.ToString(), new CsvLoader.CsvLoadRequest(1, hasHeader: false) }
            });
            CsvLoader.Instance.WaitUntilLoadedAsync().GetAwaiter().GetResult();
            _initialized = true;
        }
    }
}

internal sealed record AuroraSession(CommonEDIHandler Handler, Validator Validator);
#endif
