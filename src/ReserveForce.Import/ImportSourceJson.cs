namespace ReserveForce.Import;

internal static class ImportSourceJson
{
    public static object?[] BuildSheet1Cells(
        string? citizenId,
        string? birth,
        string? fullName,
        string? currentAddress,
        string? rank,
        string? title,
        string? formerUnit)
    {
        return
        [
            new { column_number = 2, column_letter = "B", header = "CCCD", row6 = "CCCD", row7 = "", is_required = false, is_hidden = false, value = Clean(citizenId) },
            new { column_number = 5, column_letter = "E", header = "Ngày tháng năm sinh", row6 = "Ngày tháng năm sinh", row7 = "", is_required = false, is_hidden = false, value = Clean(birth) },
            new { column_number = 6, column_letter = "F", header = "Họ và tên", row6 = "Họ và tên", row7 = "", is_required = true, is_hidden = false, value = Clean(fullName) },
            new { column_number = 32, column_letter = "AF", header = "Nơi ở hiện tại / Chi tiết", row6 = "Nơi ở hiện tại", row7 = "Chi tiết", is_required = false, is_hidden = false, value = Clean(currentAddress) },
            new { column_number = 45, column_letter = "AS", header = "Cấp bậc trước khi xuất ngũ", row6 = "Cấp bậc trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(rank) },
            new { column_number = 47, column_letter = "AU", header = "Chức vụ trước khi xuất ngũ", row6 = "Chức vụ trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(title) },
            new { column_number = 49, column_letter = "AW", header = "Đơn vị trước khi xuất ngũ", row6 = "Đơn vị trước khi xuất ngũ", row7 = "", is_required = false, is_hidden = false, value = Clean(formerUnit) }
        ];
    }

    private static string? Clean(string? value)
    {
        var clean = (value ?? string.Empty).Trim();
        return clean.Length == 0 ? null : clean;
    }
}
