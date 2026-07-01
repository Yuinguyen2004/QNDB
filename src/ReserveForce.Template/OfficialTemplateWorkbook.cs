namespace ReserveForce.Template;

public static class OfficialTemplateWorkbook
{
    public static void CopyTemplate(string sourcePath, string destinationPath, bool overwrite = false)
    {
        if (!OfficialTemplateDetector.IsOfficialTemplate(sourcePath))
        {
            throw new InvalidDataException("Source workbook is not the official QNDB template.");
        }

        var destinationDirectory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(destinationDirectory))
        {
            Directory.CreateDirectory(destinationDirectory);
        }

        File.Copy(sourcePath, destinationPath, overwrite);
    }
}
