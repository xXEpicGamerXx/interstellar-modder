namespace IRModTool;

internal sealed record ExportResult(
    string ExportRoot,
    string ReferencesDirectory,
    string DecompiledDirectory,
    string ReferencesPropsPath,
    int FileCount);

internal sealed record TrackedFile(
    string SourcePath,
    string RelativePath,
    string Kind);
