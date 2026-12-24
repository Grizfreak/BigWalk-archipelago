using BigWalkArchipelago.Core.Net;
using Newtonsoft.Json.Linq;

// Compares the mod's logic with what Archipelago reached (the file made by tools/logic_cases.py).
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: LogicTests <cases file>");
    return 2;
}

var compared = 0;
var failed = 0;
foreach (JObject seed in JArray.Parse(File.ReadAllText(args[0])))
{
    var logic = ApLogic.From((JObject)seed["logic"]);
    var number = 0;
    foreach (var expected in seed["cases"])
    {
        number++;
        compared++;
        var theirs = expected["reached"].ToObject<HashSet<string>>();
        var received = expected["received"].ToObject<Dictionary<string, int>>();
        var ours = logic.Reached(received);
        if (ours.SetEquals(theirs))
            continue;

        failed++;
        Console.Error.WriteLine($"{seed["name"]}, case {number}:");
        Console.Error.WriteLine($"  only in the mod: {string.Join(", ", ours.Except(theirs).Take(5))}");
        Console.Error.WriteLine($"  only in Archipelago: {string.Join(", ", theirs.Except(ours).Take(5))}");
    }
}

Console.WriteLine($"{compared} cases compared, {failed} different.");
return compared > 0 && failed == 0 ? 0 : 1;
