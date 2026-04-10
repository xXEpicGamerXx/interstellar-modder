namespace IRModTool;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (!ToolArguments.TryParse(args, out var command, out var error))
            {
                Console.Error.WriteLine(error);
                Console.Error.WriteLine();
                Console.Error.WriteLine(ToolArguments.UsageText);
                return 1;
            }

            if (command.ShowHelp)
            {
                Console.WriteLine(ToolArguments.UsageText);
                return 0;
            }

            var exporter = new WorkspaceExporter();

            if (command.Export is not null)
            {
                var result = exporter.Export(command.Export);
                Console.WriteLine($"Export root: {result.ExportRoot}");
                Console.WriteLine($"References: {result.ReferencesDirectory}");
                Console.WriteLine($"Decompiled: {result.DecompiledDirectory}");
                Console.WriteLine($"Reference props: {result.ReferencesPropsPath}");
                Console.WriteLine($"Tracked files: {result.FileCount}");
                return 0;
            }

            if (command.Baseline is not null)
            {
                Console.WriteLine($"Baseline manifest: {exporter.WriteBaseline(command.Baseline)}");
                return 0;
            }

            if (command.LoaderManifest is not null)
            {
                Console.WriteLine($"Loader manifest: {LoaderManifestWriter.Write(command.LoaderManifest)}");
                return 0;
            }

            throw new InvalidOperationException("No command to execute.");
        }
        catch (BaselineVerificationException ex)
        {
            Console.Error.WriteLine("Baseline verification failed.");
            foreach (var problem in ex.Problems)
            {
                Console.Error.WriteLine($"- {problem}");
            }

            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
