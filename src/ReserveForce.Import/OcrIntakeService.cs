using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ReserveForce.Data;

namespace ReserveForce.Import;

public interface IOcrDocumentAnalyzer
{
    Task<OcrSidecarResponse> AnalyzeAsync(OcrSidecarRequest request, CancellationToken cancellationToken = default);
}

public sealed class OcrSidecarProcessAnalyzer(
    string? pythonExecutable = null,
    string scriptPath = "tools/ocr-sidecar/ocr_sidecar.py") : IOcrDocumentAnalyzer
{
    public async Task<OcrSidecarResponse> AnalyzeAsync(OcrSidecarRequest request, CancellationToken cancellationToken = default)
    {
        var resolvedScriptPath = Path.GetFullPath(scriptPath);
        if (!File.Exists(resolvedScriptPath))
        {
            throw new FileNotFoundException("Không tìm thấy OCR sidecar.", resolvedScriptPath);
        }

        var repoRoot = FindRepoRoot(resolvedScriptPath);
        var autoConfigureBackend = string.IsNullOrWhiteSpace(pythonExecutable);
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = ResolvePythonExecutable(pythonExecutable, repoRoot),
                WorkingDirectory = repoRoot,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };
        process.StartInfo.ArgumentList.Add(resolvedScriptPath);
        process.StartInfo.ArgumentList.Add("run");
        if (autoConfigureBackend)
        {
            ConfigureLocalBackendEnvironment(process.StartInfo.Environment, repoRoot);
        }

        process.Start();
        await process.StandardInput.WriteAsync(JsonSerializer.Serialize(request, OcrJson.Options));
        await process.StandardInput.FlushAsync(cancellationToken);
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr)
                ? "OCR sidecar lỗi."
                : stderr.Trim());
        }

        return OcrSidecarResponse.Parse(stdout);
    }

    private static string ResolvePythonExecutable(string? configuredExecutable, string repoRoot)
    {
        if (!string.IsNullOrWhiteSpace(configuredExecutable))
        {
            return configuredExecutable;
        }

        var localPython = Path.Combine(repoRoot, ".ocr-venv", "bin", "python");
        return File.Exists(localPython) ? localPython : "python3";
    }

    private static string FindRepoRoot(string resolvedScriptPath)
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(resolvedScriptPath)!);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ReserveForce.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    private static void ConfigureLocalBackendEnvironment(IDictionary<string, string?> environment, string repoRoot)
    {
        var ragflowRoot = Path.Combine(repoRoot, ".ocr-backends", "ragflow");
        if (Directory.Exists(ragflowRoot) && !environment.ContainsKey("RAGFLOW_DEEPDOC_ROOT"))
        {
            environment["RAGFLOW_DEEPDOC_ROOT"] = ragflowRoot;
        }

        if (Directory.Exists(ragflowRoot))
        {
            var currentPythonPath = environment.TryGetValue("PYTHONPATH", out var value) ? value : null;
            environment["PYTHONPATH"] = string.IsNullOrWhiteSpace(currentPythonPath)
                ? ragflowRoot
                : $"{ragflowRoot}{Path.PathSeparator}{currentPythonPath}";
        }

        var vietOcrConfig = Path.Combine(repoRoot, ".ocr-backends", "vietocr", "config.yml");
        if (File.Exists(vietOcrConfig) && !environment.ContainsKey("VIETOCR_CONFIG_PATH"))
        {
            environment["VIETOCR_CONFIG_PATH"] = vietOcrConfig;
        }

        var vietOcrWeights = Path.Combine(repoRoot, ".ocr-backends", "vietocr", "vgg_transformer.pth");
        if (File.Exists(vietOcrWeights) && !environment.ContainsKey("VIETOCR_WEIGHTS_PATH"))
        {
            environment["VIETOCR_WEIGHTS_PATH"] = vietOcrWeights;
        }
    }
}

public sealed class OcrIntakeService(ReserveForceDbContext dbContext, IOcrDocumentAnalyzer analyzer)
{
    public async Task<OcrSidecarResponse> AnalyzeAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Không tìm thấy file OCR.", sourcePath);
        }

        var response = await analyzer.AnalyzeAsync(new OcrSidecarRequest(sourcePath), cancellationToken);
        if (!response.IsOk)
        {
            throw new InvalidOperationException(response.ErrorMessage);
        }

        if (response.DraftRows.Count > 200)
        {
            throw new InvalidOperationException("OCR vượt giới hạn 200 dòng.");
        }

        return response;
    }

    public static IReadOnlyList<LegacyExcelDraftRow> ToDraftRows(OcrSidecarResponse response)
    {
        return response.DraftRows
            .Select((row, index) => ToDraftRow(row, index + 1))
            .ToArray();
    }

    public async Task<ImportBatch> StageAsync(
        string sourcePath,
        OcrSidecarResponse response,
        IEnumerable<LegacyExcelDraftRow> editedRows,
        CancellationToken cancellationToken = default)
    {
        if (!response.IsOk)
        {
            throw new InvalidOperationException(response.ErrorMessage);
        }

        var sourceRows = response.DraftRows
            .Select((row, index) => new { Row = row, RowNumber = row.RowNumberHint ?? index + 1 })
            .ToDictionary(item => item.RowNumber, item => item.Row);

        var batch = new ImportBatch
        {
            SourceType = "OCR",
            Status = "PENDING"
        };
        dbContext.ImportBatches.Add(batch);

        foreach (var row in editedRows)
        {
            sourceRows.TryGetValue(row.RowNumber, out var sourceRow);
            batch.Rows.Add(new ImportRow
            {
                ImportBatchId = batch.Id,
                SheetName = "1.Thông tin chung",
                RowNumber = row.RowNumber,
                Stt = Clean(row.Stt),
                CitizenIdNormalized = QuanNhan.NormalizeCitizenId(row.CitizenId),
                RawJson = BuildRawJson(sourcePath, response, sourceRow, row)
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await new StagedCccdQualityScanner(dbContext).ScanAsync(batch.Id, cancellationToken);
        await AddOcrWarningsAsync(batch.Id, sourceRows, cancellationToken);
        await new LegacySoftDuplicateDetector(dbContext).DetectAsync(batch.Id, cancellationToken);
        await new ImportBatchSummaryRefresher(dbContext).RefreshAsync(batch.Id, cancellationToken);
        return batch;
    }

    private static LegacyExcelDraftRow ToDraftRow(OcrDraftRow row, int fallbackRowNumber)
    {
        var rowNumber = row.RowNumberHint ?? fallbackRowNumber;
        return new LegacyExcelDraftRow(
            rowNumber,
            rowNumber.ToString(),
            Clean(row.FullNameRaw) ?? string.Empty,
            Clean(row.CitizenIdRaw),
            Clean(row.LegacyBirthRaw),
            Clean(row.LegacyCurrentAddressRaw),
            Clean(row.LegacyPhoneRaw),
            Clean(row.LegacyRankRaw),
            Clean(row.LegacyTitleRaw),
            Clean(row.LegacyFormerUnitRaw),
            [
                new LegacyExcelCell(1, "A", "STT", "stt", rowNumber.ToString()),
                new LegacyExcelCell(2, "B", "CCCD", "citizen_id", row.CitizenIdRaw),
                new LegacyExcelCell(3, "C", "Năm sinh", "birth", row.LegacyBirthRaw),
                new LegacyExcelCell(4, "D", "Cấp bậc", "rank", row.LegacyRankRaw),
                new LegacyExcelCell(5, "E", "Chức vụ", "title", row.LegacyTitleRaw),
                new LegacyExcelCell(6, "F", "Đơn vị cũ", "former_unit", row.LegacyFormerUnitRaw),
                new LegacyExcelCell(7, "G", "Địa chỉ", "current_address", row.LegacyCurrentAddressRaw),
                new LegacyExcelCell(8, "H", "Số điện thoại", "phone", row.LegacyPhoneRaw),
                new LegacyExcelCell(9, "I", "Họ và tên", "full_name", row.FullNameRaw)
            ]);
    }

    private async Task AddOcrWarningsAsync(
        string importBatchId,
        IReadOnlyDictionary<int, OcrDraftRow> sourceRows,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.ImportRows
            .Where(row => row.ImportBatchId == importBatchId)
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            if (!sourceRows.TryGetValue(row.RowNumber, out var sourceRow))
            {
                continue;
            }

            foreach (var warning in sourceRow.Warnings.Where(item => !string.IsNullOrWhiteSpace(item)))
            {
                dbContext.DataQualityIssues.Add(new DataQualityIssue
                {
                    ImportBatchId = row.ImportBatchId,
                    ImportRowId = row.Id,
                    Severity = "WARNING",
                    IssueCode = "OCR_WARNING",
                    FieldName = "ocr",
                    Message = warning
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string BuildRawJson(
        string sourcePath,
        OcrSidecarResponse response,
        OcrDraftRow? sourceRow,
        LegacyExcelDraftRow row)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["source_type"] = "OCR",
            ["source_file"] = Path.GetFileName(sourcePath),
            ["source_kind"] = response.SourceKind,
            ["row_number"] = row.RowNumber,
            ["stt"] = row.Stt,
            ["citizen_id_raw"] = Clean(row.CitizenId),
            ["full_name_raw"] = Clean(row.FullName),
            ["legacy_birth_raw"] = Clean(row.Birth),
            ["legacy_current_address_raw"] = Clean(row.CurrentAddress),
            ["legacy_phone_raw"] = Clean(row.Phone),
            ["legacy_rank_raw"] = Clean(row.Rank),
            ["legacy_title_raw"] = Clean(row.Title),
            ["legacy_former_unit_raw"] = Clean(row.FormerUnit),
            ["source_page"] = sourceRow?.OcrMeta?.PageNumber,
            ["source_text"] = Clean(sourceRow?.SourceText) ?? FindPageText(response, sourceRow?.OcrMeta?.PageNumber),
            ["parser_version"] = response.Engine.SidecarVersion,
            ["ocr_engine"] = response.Engine,
            ["ocr_meta"] = sourceRow?.OcrMeta,
            ["ocr_warnings"] = sourceRow?.Warnings ?? [],
            ["sheet1_cells"] = ImportSourceJson.BuildSheet1Cells(
                row.CitizenId,
                row.Birth,
                row.FullName,
                row.CurrentAddress,
                row.Rank,
                row.Title,
                row.FormerUnit),
            ["legacy_cells"] = row.Cells.Select(cell => new
            {
                column_number = cell.ColumnNumber,
                column_letter = cell.ColumnLetter,
                header = cell.Header,
                mapped_field = cell.MappedField,
                value = Clean(cell.Value)
            }).ToArray()
        }, OcrJson.Options);
    }

    private static string? FindPageText(OcrSidecarResponse response, int? pageNumber)
    {
        return pageNumber is null
            ? response.Pages.FirstOrDefault()?.PlainText
            : response.Pages.FirstOrDefault(page => page.PageNumber == pageNumber)?.PlainText;
    }

    private static string? Clean(string? value)
    {
        var clean = (value ?? string.Empty).Trim();
        return clean.Length == 0 ? null : clean;
    }
}

public sealed class OcrSidecarRequest(string sourcePath)
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; init; } = Guid.NewGuid().ToString();

    [JsonPropertyName("source_path")]
    public string SourcePath { get; init; } = sourcePath;

    [JsonPropertyName("mode")]
    public string Mode { get; init; } = "auto";

    [JsonPropertyName("max_pages")]
    public int MaxPages { get; init; } = 20;

    [JsonPropertyName("max_rows")]
    public int MaxRows { get; init; } = 200;

    [JsonPropertyName("lang")]
    public string Lang { get; init; } = "vi";

    [JsonPropertyName("prefer_gpu")]
    public bool PreferGpu { get; init; }

    [JsonPropertyName("emit_debug_artifacts")]
    public bool EmitDebugArtifacts { get; init; }
}

public sealed class OcrSidecarResponse
{
    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = "error";

    [JsonPropertyName("source_kind")]
    public string? SourceKind { get; init; }

    [JsonPropertyName("engine")]
    public OcrEngineInfo Engine { get; init; } = new();

    [JsonPropertyName("pages")]
    public IReadOnlyList<OcrPage> Pages { get; init; } = [];

    [JsonPropertyName("draft_rows")]
    public IReadOnlyList<OcrDraftRow> DraftRows { get; init; } = [];

    [JsonPropertyName("warnings")]
    public IReadOnlyList<string> Warnings { get; init; } = [];

    [JsonPropertyName("errors")]
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool IsOk => string.Equals(Status, "ok", StringComparison.OrdinalIgnoreCase);

    public string ErrorMessage => Errors.Count == 0
        ? "OCR không trả về kết quả hợp lệ."
        : string.Join("; ", Errors);

    public static OcrSidecarResponse Parse(string json)
    {
        return JsonSerializer.Deserialize<OcrSidecarResponse>(json, OcrJson.Options)
            ?? new OcrSidecarResponse { Errors = ["OCR không trả về JSON hợp lệ."] };
    }
}

public sealed class OcrEngineInfo
{
    [JsonPropertyName("sidecar_version")]
    public string? SidecarVersion { get; init; }

    [JsonPropertyName("ocr_recognizer")]
    public string? OcrRecognizer { get; init; }

    [JsonPropertyName("layout_engine")]
    public string? LayoutEngine { get; init; }

    [JsonPropertyName("table_engine")]
    public string? TableEngine { get; init; }
}

public sealed class OcrPage
{
    [JsonPropertyName("page_number")]
    public int PageNumber { get; init; }

    [JsonPropertyName("parse_mode")]
    public string? ParseMode { get; init; }

    [JsonPropertyName("plain_text")]
    public string? PlainText { get; init; }

    [JsonPropertyName("warnings")]
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed class OcrDraftRow
{
    [JsonPropertyName("row_number_hint")]
    public int? RowNumberHint { get; init; }

    [JsonPropertyName("full_name_raw")]
    public string? FullNameRaw { get; init; }

    [JsonPropertyName("citizen_id_raw")]
    public string? CitizenIdRaw { get; init; }

    [JsonPropertyName("legacy_birth_raw")]
    public string? LegacyBirthRaw { get; init; }

    [JsonPropertyName("legacy_current_address_raw")]
    public string? LegacyCurrentAddressRaw { get; init; }

    [JsonPropertyName("legacy_phone_raw")]
    public string? LegacyPhoneRaw { get; init; }

    [JsonPropertyName("legacy_rank_raw")]
    public string? LegacyRankRaw { get; init; }

    [JsonPropertyName("legacy_title_raw")]
    public string? LegacyTitleRaw { get; init; }

    [JsonPropertyName("legacy_former_unit_raw")]
    public string? LegacyFormerUnitRaw { get; init; }

    [JsonPropertyName("ocr_meta")]
    public OcrRowMeta? OcrMeta { get; init; }

    [JsonPropertyName("warnings")]
    public IReadOnlyList<string> Warnings { get; init; } = [];

    [JsonPropertyName("source_text")]
    public string? SourceText { get; init; }
}

public sealed class OcrRowMeta
{
    [JsonPropertyName("page_number")]
    public int? PageNumber { get; init; }

    [JsonPropertyName("table_id")]
    public string? TableId { get; init; }

    [JsonPropertyName("bbox")]
    public IReadOnlyList<double> Bbox { get; init; } = [];

    [JsonPropertyName("confidence")]
    public double? Confidence { get; init; }

    [JsonPropertyName("candidates")]
    public JsonElement? Candidates { get; init; }
}

internal static class OcrJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
}
