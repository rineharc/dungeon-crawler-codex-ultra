using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Starfall;

try
{
    var flags = new Dictionary<string, string>();
    const string usage = "Usage: Generator --seed INT32 --rules 1 --catalog PATH";
    for (int i = 0; i < args.Length; i += 2)
    {
        if (i + 1 == args.Length || args[i] is not ("--seed" or "--rules" or "--catalog")
            || !flags.TryAdd(args[i], args[i + 1]))
            throw new ArgumentException(usage);
    }
    if (flags.Count != 3 || flags["--rules"] != Dungeon.Rules ||
        !int.TryParse(flags["--seed"], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed))
        throw new ArgumentException(usage);

    var catalog = JsonSerializer.Deserialize<Catalog>(File.ReadAllBytes(flags["--catalog"]),
        new JsonSerializerOptions { IncludeFields = true });
    var map = Dungeon.Generate(catalog, seed, Console.Error.WriteLine);
    var bytes = Encoding.UTF8.GetBytes(Dungeon.Json(map));
    // No BOM, newline, diagnostics or other framing on stdout. These exact bytes are hashed.
    Console.OpenStandardOutput().Write(bytes);
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine("Generation failed: " + e.Message);
    return 1;
}
