using System.Text.Json;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OcrSidecarContractTests
{
    [Fact]
    public void ParsesSidecarResponseWithDraftRowsAndMetadata()
    {
        var response = OcrSidecarResponse.Parse("""
                                                {
                                                  "request_id": "r1",
                                                  "status": "ok",
                                                  "source_kind": "image",
                                                  "engine": {
                                                    "sidecar_version": "0.1",
                                                    "ocr_recognizer": "vietocr-seq2seq",
                                                    "layout_engine": "deepdoc-dla",
                                                    "table_engine": "deepdoc-tsr"
                                                  },
                                                  "pages": [
                                                    {"page_number": 1, "parse_mode": "ocr", "plain_text": "Nguyen Van A", "warnings": []}
                                                  ],
                                                  "draft_rows": [
                                                    {
                                                      "row_number_hint": 7,
                                                      "full_name_raw": "Nguyen Van A",
                                                      "citizen_id_raw": null,
                                                      "legacy_birth_raw": "1950",
                                                      "legacy_current_address_raw": "1 Test",
                                                      "legacy_phone_raw": "0900000000",
                                                      "legacy_rank_raw": "Đại tá",
                                                      "legacy_title_raw": "Trưởng phòng",
                                                      "legacy_former_unit_raw": "Đơn vị cũ",
                                                      "source_text": "Nguyen Van A 1950",
                                                      "warnings": ["low_confidence_title"],
                                                      "ocr_meta": {
                                                        "page_number": 1,
                                                        "table_id": "t1",
                                                        "bbox": [1, 2, 3, 4],
                                                        "confidence": 0.91,
                                                        "candidates": {"full_name": ["Nguyen Van A"]}
                                                      }
                                                    }
                                                  ],
                                                  "warnings": [],
                                                  "errors": []
                                                }
                                                """);

        Assert.True(response.IsOk);
        Assert.Equal("image", response.SourceKind);
        Assert.Equal("0.1", response.Engine.SidecarVersion);
        Assert.Single(response.Pages);
        var row = response.DraftRows.Single();
        Assert.Equal(7, row.RowNumberHint);
        Assert.Equal("Nguyen Van A", row.FullNameRaw);
        Assert.Equal("low_confidence_title", row.Warnings.Single());
        Assert.Equal(0.91, row.OcrMeta?.Confidence);
        Assert.Equal(JsonValueKind.Object, row.OcrMeta?.Candidates?.ValueKind);
    }

    [Fact]
    public void SerializesRequestWithSidecarSnakeCaseNames()
    {
        var request = new OcrSidecarRequest("/tmp/input.png");

        var json = JsonSerializer.Serialize(request);

        Assert.Contains("\"request_id\"", json);
        Assert.Contains("\"source_path\":\"/tmp/input.png\"", json);
        Assert.Contains("\"max_pages\":20", json);
        Assert.Contains("\"max_rows\":200", json);
        Assert.Contains("\"prefer_gpu\":false", json);
    }
}
