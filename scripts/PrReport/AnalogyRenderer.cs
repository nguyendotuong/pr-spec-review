using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PrReport;

// Interactive before/after building drawn with CSS 3D; no library, works offline.
public sealed class AnalogyRenderer(Strings s, Html html)
{
    public const int MaxFloors = 5, MaxGatesPerFloor = 3, MaxRoomsPerFloor = 4, MaxLabelLength = 22;

    private const int FloorGap = 82;
    private const double SlabW = 220, SlabD = 140;

    private static readonly Dictionary<string, string> GateCss = new()
    {
        ["existing"] = "g-existing", ["new"] = "g-new", ["changed"] = "g-changed", ["removed"] = "g-removed",
    };

    private static readonly Dictionary<string, string> MappingBadgeCss = new()
    {
        ["existing"] = "na", ["new"] = "ok", ["changed"] = "warn", ["removed"] = "bad",
    };

    public string Render(Analogy? analogy)
    {
        if (analogy is null || (analogy.Before is null && analogy.After is null)) return "";

        var legend = string.Concat(GateCss.Select(g =>
            $"<span><b style=\"background:currentColor\" class=\"{g.Value}\"></b>{Html.Esc(s[$"gate.{g.Key}"])}</span>"));
        var mappingRows = analogy.Mapping
            .Select(m => (IEnumerable<string>)[html.Inline(m.Real), html.Inline(m.Code), html.Badge(m.State, "gate", MappingBadgeCss)])
            .ToList();

        return $"<h3>{Html.Esc(s["an.title"])}: {Html.Esc(analogy.Title)}</h3>"
               + $"<p>{html.Inline(analogy.Summary)}</p>"
               + "<div class=\"an-root\">"
               + $"<div class=\"an-tools\"><button data-act=\"play\">{Html.Esc(s["an.play"])}</button>"
               + $"<button data-act=\"reset\">{Html.Esc(s["an.reset"])}</button>"
               + $"<span class=\"meta\">{Html.Esc(s["an.drag"])}</span></div>"
               + $"<div class=\"an-legend\">{legend}</div>"
               + $"<div class=\"an-wrap\">{Building("before", analogy.Before ?? new Building())}{Building("after", analogy.After ?? new Building())}</div></div>"
               + $"<h3>{Html.Esc(s["an.mapping"])}</h3>"
               + html.Table(["col.real", "col.in_code", "col.in_pr"], mappingRows);
    }

    private string Building(string side, Building building)
    {
        var parts = new StringBuilder();
        var steps = new List<Dictionary<string, object>> { Step(0, SlabD / 2 + 30, 4, s["an.visitor"]) };
        var blocked = false;

        for (var fi = 0; fi < building.Floors.Count; fi++)
        {
            var floor = building.Floors[fi];
            var z = fi * FloorGap;
            var gates = new StringBuilder();
            var positions = GatePositions(floor.Gates.Count);

            for (var gi = 0; gi < floor.Gates.Count; gi++)
            {
                var gate = floor.Gates[gi];
                var (gx, gy) = positions[gi];
                var css = GateCss.GetValueOrDefault(gate.State ?? "", "g-existing");
                var gid = $"{side}-{fi}-{gi}";
                gates.Append($"<div class=\"an-gate {css}\" data-gate=\"{gid}\" style=\"left:{F(gx - 17 + SlabW / 2)}px;top:{F(gy + SlabD / 2 - 46)}px\"><div class=\"door\"></div></div>")
                     .Append($"<div class=\"an-bb gl {css}\" style=\"left:{F(gx + SlabW / 2)}px;top:{F(gy + SlabD / 2)}px;--lz:{52 + gi % 2 * 20}px\"><span>{Html.Esc(gate.Label)}</span></div>");
                if (!blocked)
                {
                    var text = $"{floor.Label}: {gate.Label}" + (string.IsNullOrWhiteSpace(gate.Result) ? "" : $" ({gate.Result})");
                    var step = Step(gx, gy + 18, z + 4, text);
                    step["gate"] = gid;
                    steps.Add(step);
                }
                blocked |= gate.Blocked;
            }

            if (floor.Gates.Count == 0 && !blocked)
                steps.Add(Step(0, 10, z + 4, $"{floor.Label}: {s["an.nobody"]}"));

            parts.Append($"<div class=\"an-floor\" style=\"transform:translateZ({z}px)\">")
                 .Append($"<div class=\"an-slab{(fi == 0 ? " ground" : "")}\"><div class=\"edge-f\"></div><div class=\"edge-r\"></div>")
                 .Append(Rooms(floor.Rooms)).Append(gates).Append("</div>")
                 .Append($"<div class=\"an-bb fl\" style=\"left:{F(SlabW / 2 + 4)}px;top:{F(-SlabD / 2 + 4)}px;--lz:2px\"><span style=\"transform:translate(0,-50%)\">{Html.Esc(floor.Label)}</span></div>")
                 .Append("</div>");
        }

        if (blocked)
        {
            var last = new Dictionary<string, object>(steps[^1]);
            last.Remove("gate");
            last["y"] = (double)last["y"] + 34;
            last["text"] = building.EndText ?? s["an.blocked"];
            steps.Add(last);
        }
        else
        {
            steps.Add(Step(0, 0, Math.Max(0, building.Floors.Count - 1) * FloorGap + 4, building.EndText ?? s["an.arrived"]));
        }

        var title = s[side == "before" ? "an.before" : "an.after"];
        return $"<div class=\"an-panel\"><h4>{Html.Esc(title)}</h4><div class=\"cap\">{html.Inline(building.Caption)}</div>"
               + $"<div class=\"an-scene\" data-steps=\"{Html.Esc(JsonSerializer.Serialize(steps))}\">"
               + $"<div class=\"an-stack\">{parts}<div class=\"an-visitor\"><i></i></div></div></div>"
               + "<div class=\"an-status\"></div></div>";
    }

    private static string Rooms(IReadOnlyList<string> rooms)
    {
        if (rooms.Count == 0) return "";
        var sb = new StringBuilder();
        var w = (SlabW - 20) / rooms.Count;
        for (var ri = 0; ri < rooms.Count; ri++)
            sb.Append($"<div class=\"room\" style=\"left:{F(10 + ri * w + 3)}px;width:{F(w - 6)}px\"></div>")
              .Append($"<div class=\"an-bb\" style=\"left:{F(10 + ri * w + w / 2)}px;top:44px;--lz:2px\"><span style=\"font-size:10.5px;opacity:.85\">{Html.Esc(rooms[ri])}</span></div>");
        return sb.ToString();
    }

    private static List<(double X, double Y)> GatePositions(int count)
    {
        // A gate is 34px wide: spreading gates over most of the slab keeps three of them from overlapping.
        const double left = -SlabW / 2 + 20, width = SlabW - 40;
        var step = width / (count + 1);
        return Enumerable.Range(0, count).Select(i => (left + step * (i + 1), SlabD / 2 - 30)).ToList();
    }

    private static Dictionary<string, object> Step(double x, double y, double z, string text) =>
        new() { ["x"] = x, ["y"] = y, ["z"] = z, ["text"] = text };

    private static string F(double value) => value.ToString("0", CultureInfo.InvariantCulture);
}
