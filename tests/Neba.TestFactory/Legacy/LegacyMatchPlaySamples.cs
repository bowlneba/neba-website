using System.Globalization;

using Neba.Api.Legacy.Tournaments;

namespace Neba.TestFactory.Legacy;

/// <summary>
/// The Software's rows for two Masters. Each line: first row id, round code, then bowler:score pairs, W for the winner.
/// </summary>
public static class LegacyMatchPlaySamples
{
    private const string Rows2023 = """
        29322 101 1236:202W 4725:201 | 4234:151W 4209:135 | 3405:172 2543:199W | 1739:223W 2453:147
        29330 101 4138:152 4709:210W | 1441:226W 2894:166 | 4036:194 3621:221W | 3554:234W 1207:157
        29338 102 1236:223W 4234:164 | 2543:179 1739:247W | 4709:218 1441:267W | 3621:182 3554:260W
        29346 -101 4725:170 4209:180W | 3405:207W 2453:147 | 4138:202W 2894:185 | 4036:210W 1207:197
        29354 -102 3621:231W 4209:186 | 4709:247W 3405:164 | 2543:143 4138:180W | 4234:168W 4036:151
        29362 103 1236:279W 1739:266 | 1441:191 3554:248W
        29366 -103 3621:180 4709:228W | 4138:194W 4234:182
        29370 -104 1739:203 4709:264W | 1441:166W 4138:150
        29374 104 1236:212W 3554:193
        29376 -105 4709:220W 1441:209
        29378 -106 3554:213W 4709:213
        29380 105 1236:210 3554:258W
        29382 107 1236:168 3554:223W
        """;

    private const string Rows2024 = """
        35646 101 1702:258W 3864:186 | 1357:171W 2709:137 | 2578:219W 1309:185 | 339:179W 2955:150
        35654 101 1236:188W 2975:188 | 2203:152 498:174W | 4234:181 934:220W | 4252:189W 4435:174
        35662 102 1702:240W 1357:184 | 2578:168 339:180W | 1236:146 498:215W | 934:192 4252:212W
        35670 -101 3864:181W 2709:158 | 1309:166 2955:187W | 2975:122 2203:195W | 4234:173 4435:214W
        35678 -102 934:165 3864:248W | 1236:156W 2955:153 | 2578:180W 2203:151 | 1357:174 4435:235W
        35686 103 1702:180 339:204W | 498:191W 4252:189
        35690 -103 3864:203W 1236:166 | 2578:140 4435:237W
        35694 -104 1702:226W 3864:197 | 4252:171 4435:257W
        35698 104 339:132 498:220W
        35700 -105 1702:192 4435:221W
        35702 -106 339:189W 4435:170
        35704 105 498:181W 339:165
        """;

    internal static IReadOnlyList<LegacyMatchPlayRow> Masters2023() => Parse(Rows2023);

    internal static IReadOnlyList<LegacyMatchPlayRow> Masters2024() => Parse(Rows2024);

    private static List<LegacyMatchPlayRow> Parse(string text)
    {
        var rows = new List<LegacyMatchPlayRow>();

        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split([' ', '|'], StringSplitOptions.RemoveEmptyEntries);
            var id = Number(parts[0]);
            var round = Number(parts[1]);

            foreach (var entry in parts.Skip(2))
            {
                var won = entry[^1] == 'W';
                var pieces = entry.TrimEnd('W').Split(':');
                var score = Number(pieces[1]);

                rows.Add(new LegacyMatchPlayRow(id++, Number(pieces[0]), round, score, 1, score, won));
            }
        }

        return rows;
    }

    private static int Number(string value) => int.Parse(value, CultureInfo.InvariantCulture);
}
