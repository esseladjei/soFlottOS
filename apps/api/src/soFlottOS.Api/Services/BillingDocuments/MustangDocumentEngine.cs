using System.ComponentModel;
using System.Diagnostics;
using System.Xml;
using System.Xml.Linq;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services.BillingDocuments;

public sealed class BillingDocumentOptions
{
    public string JavaPath { get; set; } = "java";
    public string MustangJarPath { get; set; } = "/opt/billing/Mustang-CLI-2.26.0.jar";
    public int TimeoutSeconds { get; set; } = 120;
}

public sealed record ValidatedInvoiceFiles(byte[] Xml, byte[] Pdf, string XmlReport, string PdfReport);

public interface IInvoiceDocumentEngine
{
    Task<ValidatedInvoiceFiles> GenerateAsync(InvoiceDocumentData data, CancellationToken ct);
}

/// <summary>Runs a pinned, local validator. Invoice data never leaves the API host.</summary>
public sealed class MustangDocumentEngine(BillingDocumentOptions options, ILogger<MustangDocumentEngine> logger)
    : IInvoiceDocumentEngine
{
    private static readonly SemaphoreSlim Capacity = new(2);

    public async Task<ValidatedInvoiceFiles> GenerateAsync(InvoiceDocumentData data, CancellationToken ct)
    {
        if (!File.Exists(options.MustangJarPath))
            throw new ConflictException(
                "Invoice document engine is not installed. Configure BillingDocuments:MustangJarPath before issuing invoices.");
        if (options.TimeoutSeconds is < 1 or > 600)
            throw new InvalidOperationException("BillingDocuments:TimeoutSeconds must be between 1 and 600.");
        await Capacity.WaitAsync(ct);
        var directory = Path.Combine(Path.GetTempPath(), $"soflott-invoice-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(directory);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(directory,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var xrechnung = Path.Combine(directory, "xrechnung.xml");
            var facturX = Path.Combine(directory, "factur-x.xml");
            var visual = Path.Combine(directory, "visual.pdf");
            var pdf = Path.Combine(directory, "invoice.pdf");
            var layout = Path.Combine(directory, "invoice.fo");
            var configuration = Path.Combine(directory, "fop.xml");
            var xml = CiiInvoiceWriter.Write(data, true);
            await File.WriteAllBytesAsync(xrechnung, xml, ct);
            await File.WriteAllBytesAsync(facturX, CiiInvoiceWriter.Write(data, false), ct);
            var xmlReport = await ValidateAsync(directory, xrechnung, ct);
            await ValidateAsync(directory, facturX, ct);
            InvoiceFoWriter.Write(data).Save(layout);
            InvoiceFoWriter.Configuration(options.MustangJarPath).Save(configuration);
            await RunAsync(directory, ["-c", configuration, "-fo", layout, "-pdf", visual], ct,
                "org.apache.fop.cli.Main");
            if (!File.Exists(visual))
                throw new InvalidOperationException("The invoice engine did not generate the invoice visualization.");
            await RunAsync(directory, [
                "--action", "combine", "--source", visual, "--source-xml", facturX,
                "--out", pdf, "--format", "fx", "--version", "1", "--profile", "E", "--no-additional-attachments"
            ], ct);
            if (!File.Exists(pdf))
                throw new InvalidOperationException("The invoice engine did not generate the hybrid invoice.");
            var pdfReport = await ValidateAsync(directory, pdf, ct);
            var bytes = await File.ReadAllBytesAsync(pdf, ct);
            if (bytes.Length < 100 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
                throw new InvalidOperationException("The invoice engine did not generate a PDF.");
            return new(xml, bytes, xmlReport, pdfReport);
        }
        finally
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Could not remove temporary invoice directory {Directory}.", directory);
            }

            Capacity.Release();
        }
    }

    private async Task<string> ValidateAsync(string directory, string source, CancellationToken ct)
    {
        var output = await RunAsync(directory, ["--no-notices", "--action", "validate", "--source", source], ct);
        RequireValidReport(output);
        return output;
    }

    internal static void RequireValidReport(string output)
    {
        var start = output.IndexOf("<?xml", StringComparison.Ordinal);
        if (start < 0)
            start = output.IndexOf("<validation", StringComparison.Ordinal);
        if (start < 0)
            throw new InvalidOperationException("The invoice validator did not return a validation report.");
        using var reader = XmlReader.Create(new StringReader(output[start..]),
            new XmlReaderSettings
                { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2_000_000 });
        var report = XDocument.Load(reader);
        if (report.Root?.Name.LocalName != "validation" ||
            report.Root.Element("summary")?.Attribute("status")?.Value != "valid")
        {
            var detail = string.Join(" ", report.Descendants("error").Take(4).Select(e => e.Value));
            if (detail.Length > 2000)
                detail = detail[..2000];
            throw new ConflictException($"The generated invoice failed validation. {detail}".Trim());
        }

        if (report.Descendants().Any(e => e.Name.LocalName == "validationReport" &&
                                          e.Attribute("isCompliant")?.Value != "true"))
            throw new ConflictException("The generated invoice failed PDF/A validation.");
    }

    private async Task<string> RunAsync(string directory, string[] arguments, CancellationToken ct,
        string? mainClass = null)
    {
        var start = new ProcessStartInfo(options.JavaPath)
        {
            WorkingDirectory = directory, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        var launch = new[]
        {
            "-Xmx384m", "-Djava.awt.headless=true", "-Dfile.encoding=UTF-8",
            "-Dorg.slf4j.simpleLogger.defaultLogLevel=warn"
        }.Concat(mainClass is null
            ? ["-jar", options.MustangJarPath]
            : new[] { "-cp", options.MustangJarPath, mainClass });
        foreach (var argument in launch.Concat(arguments))
            start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException("The invoice document engine could not be started.");
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException("Java could not be started. Configure BillingDocuments:JavaPath.", ex);
        }

        process.StandardInput.Close();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
        var stdout = process.StandardOutput.ReadToEndAsync(deadline.Token);
        var stderr = process.StandardError.ReadToEndAsync(deadline.Token);
        try
        {
            await process.WaitForExitAsync(deadline.Token);
            var result = await stdout;
            await stderr;
            if (process.ExitCode != 0)
            {
                // Reports contain customer data; do not write them to application logs.
                logger.LogWarning("Invoice engine action {Action} failed with exit code {ExitCode}.", arguments[1],
                    process.ExitCode);
                if (arguments.Contains("validate") && result.Contains("<validation", StringComparison.Ordinal))
                    RequireValidReport(result);
                throw new ConflictException(
                    "Invoice document generation or validation failed. Check the billing details and installed validator version.");
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None);
            if (ct.IsCancellationRequested)
                throw;
            throw new InvalidOperationException("Invoice document generation timed out. No invoice was issued.");
        }
    }
}