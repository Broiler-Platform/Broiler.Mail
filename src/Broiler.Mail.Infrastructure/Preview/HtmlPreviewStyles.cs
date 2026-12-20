// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   30
// Annotated:        0/30
// Exempt:           1
// Human-reviewed:   0/30
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       30
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Globalization;
using System.Text.RegularExpressions;
using Broiler.Mail.Infrastructure.Html;

namespace Broiler.Mail.Infrastructure.Preview;

/// <summary>Resolves a bounded subset of sender CSS to passive, validated inline declarations.</summary>
internal sealed partial class HtmlPreviewStyles
{
    private const int MaximumStylesheetCharacters = 64_000;
    private const int MaximumInlineCharacters = 4096;
    private const int MaximumRules = 256;
    private readonly Dictionary<string, Dictionary<string, Declaration>> _rules = new(StringComparer.Ordinal);

    internal static HtmlPreviewStyles Read(IReadOnlyList<HtmlToken> tokens)
    {
        var result = new HtmlPreviewStyles();
        int remaining = MaximumStylesheetCharacters;
        int order = 0;
        bool inStyle = false;
        string? blocked = null;
        foreach (var token in tokens)
        {
            if (token is HtmlTagToken tag)
            {
                string name = tag.Name.ToLowerInvariant();
                if (blocked is not null)
                {
                    if (tag.IsEndTag && name == blocked) blocked = null;
                }
                else if (name == "style") inStyle = !tag.IsEndTag;
                else if (!inStyle && !tag.IsEndTag &&
                    name is "script" or "iframe" or "object" or "svg" or "math" or "template" or "noscript" or "textarea" or "xmp" or "plaintext")
                    blocked = name;
            }
            else if (inStyle && token is HtmlDataToken data)
            {
                remaining -= data.Data.Length;
                if (remaining < 0 || order >= MaximumRules) break;
                result.ReadRules(data.Data, ref order);
            }
        }
        return result;
    }

    private void ReadRules(string source, ref int order)
    {
        string css = Comments().Replace(source, "");
        int start = 0;
        while (start < css.Length && order < MaximumRules)
        {
            int open = css.IndexOf('{', start);
            if (open < 0) break;
            string selectors = css[start..open].Trim();
            int end = RuleEnd(css, open);
            if (end < 0) break;
            start = end + 1;
            order++;
            // Standalone at-rules such as @import end at a semicolon. Scoped at-rules and
            // complex selectors are skipped as whole rules and never sent to the renderer.
            int lastSemicolon = selectors.LastIndexOf(';');
            if (lastSemicolon >= 0) selectors = selectors[(lastSemicolon + 1)..].Trim();
            if (selectors.Length is 0 or > 1024 || selectors[0] == '@' || end - open > MaximumInlineCharacters) continue;
            foreach (string item in selectors.Split(','))
            {
                string selector = item.Trim();
                if (!SimpleSelector().IsMatch(selector)) continue;
                int qualifier = selector.IndexOfAny(['.', '#']);
                string key = qualifier < 0 ? selector.ToLowerInvariant() : selector[..qualifier].ToLowerInvariant() + selector[qualifier..];
                if (!_rules.TryGetValue(key, out var declarations))
                    _rules.Add(key, declarations = new(StringComparer.Ordinal));
                int specificity = qualifier < 0 ? 1 : (selector[qualifier] == '#' ? 100 : 10) + (qualifier > 0 ? 1 : 0);
                ReadDeclarations(css.AsSpan(open + 1, end - open - 1), declarations, specificity, order);
            }
        }
    }

    private static int RuleEnd(string css, int open)
    {
        int depth = 1;
        char quote = '\0';
        for (int i = open + 1; i < css.Length; i++)
        {
            char c = css[i];
            if (c == '\\') { i++; continue; }
            if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
            if (c is '\'' or '"') { quote = c; continue; }
            if (c == '{') depth++;
            if (c == '}' && --depth == 0) return i;
        }
        return -1;
    }

    internal Presentation Resolve(HtmlTagToken tag, string name)
    {
        Dictionary<string, Declaration>? declarations = null;
        Merge(name);
        if (Attribute(tag, "id") is { Length: > 0 and <= 80 } id)
        {
            Merge("#" + id);
            Merge(name + '#' + id);
        }
        if (Attribute(tag, "class") is { Length: > 0 and <= 1024 } classes)
            foreach (string item in Words(classes))
            {
                Merge("." + item);
                Merge(name + '.' + item);
            }
        if (Attribute(tag, "style") is { Length: > 0 and <= MaximumInlineCharacters } inline)
        {
            declarations ??= new(StringComparer.Ordinal);
            ReadDeclarations(Comments().Replace(inline, "").AsSpan(), declarations, 1000, int.MaxValue);
        }

        string? Get(string property) => declarations?.GetValueOrDefault(property).Value;
        string? fontSize = Get("font-size");
        bool collapsed = Get("overflow") is "hidden" or "clip" &&
            (IsZero(Get("max-height")) || IsZero(Get("height")) || IsZero(Get("max-width")) || IsZero(Get("width")));
        bool concealedPosition = Get("position") is "absolute" or "fixed" &&
            (Get("z-index")?.StartsWith('-') == true || IsOffscreen(Get("left")) || IsOffscreen(Get("top")) ||
             Get("clip") is not null || Get("clip-path") is not null);
        bool hidden = Attribute(tag, "hidden") is not null || Get("display") == "none" ||
            Get("visibility") is "hidden" or "collapse" || IsZero(Get("opacity")) ||
            Get("mso-hide") == "all" || collapsed || concealedPosition;
        string style = declarations is null || hidden ? "" : string.Join(';', declarations
            .Where(item => !IsConcealmentProperty(item.Key))
            .Select(item => $"{item.Key}:{item.Value.Value}"));
        return new(style, hidden, fontSize is null or "inherit" or "smaller" or "larger" ? null : IsZero(fontSize),
            Get("display"), Get("text-align"));

        void Merge(string selector)
        {
            if (!_rules.TryGetValue(selector, out var rule)) return;
            declarations ??= new(StringComparer.Ordinal);
            foreach (var (property, declaration) in rule) Set(declarations, property, declaration);
        }
    }

    internal static string? Attribute(HtmlTagToken tag, string name) =>
        tag.Attributes.FirstOrDefault(attribute => attribute.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    private static void ReadDeclarations(ReadOnlySpan<char> source, Dictionary<string, Declaration> declarations, int specificity, int order)
    {
        foreach (var range in source.Split(';'))
        {
            var part = source[range];
            int colon = part.IndexOf(':');
            if (colon < 1) continue;
            string property = part[..colon].Trim().ToString().ToLowerInvariant();
            string value = part[(colon + 1)..].Trim().ToString().ToLowerInvariant();
            if (value.Length is 0 or > 256) continue;
            int flag = value.LastIndexOf('!');
            bool important = flag >= 0 && value.AsSpan(flag + 1).Trim().SequenceEqual("important");
            if (important) value = value[..flag].TrimEnd();
            if (!IsSafe(property, value)) continue;
            if (property == "background") property = "background-color";
            Set(declarations, property, new(value, important, specificity, order));
        }
    }

    private static void Set(Dictionary<string, Declaration> declarations, string property, Declaration next)
    {
        if (!declarations.TryGetValue(property, out var current) ||
            (next.Important, next.Specificity, next.Order).CompareTo((current.Important, current.Specificity, current.Order)) >= 0)
            declarations[property] = next;
    }

    private static bool IsSafe(string property, string value) => property switch
    {
        "color" or "background" or "background-color" or "border-color" => SafeColor(value) is not null,
        "font-family" => FontFamily().IsMatch(value),
        "font-size" => value is "inherit" or "smaller" or "larger" or "small" or "medium" or "large" || IsLength(value),
        "font-weight" => value is "normal" or "bold" or "bolder" or "lighter" or "100" or "200" or "300" or "400" or "500" or "600" or "700" or "800" or "900",
        "font-style" => value is "normal" or "italic" or "oblique",
        "line-height" => value == "normal" || IsLength(value, unitlessMaximum: 10),
        "width" or "height" or "min-width" or "min-height" or "max-width" or "max-height" =>
            value is "auto" or "none" || IsLength(value),
        "padding" or "padding-top" or "padding-right" or "padding-bottom" or "padding-left" or
        "border-radius" or "border-spacing" or "border-width" => IsLengthList(value, allowAuto: false),
        "margin" or "margin-top" or "margin-right" or "margin-bottom" or "margin-left" => IsLengthList(value, allowAuto: true),
        "border" or "border-top" or "border-right" or "border-bottom" or "border-left" =>
            Words(value) is { Length: > 0 and <= 3 } border && border.All(item => IsLength(item) || IsBorderStyle(item) || Color().IsMatch(item)),
        "border-style" => IsBorderStyle(value),
        "border-collapse" => value is "collapse" or "separate",
        "table-layout" => value is "auto" or "fixed",
        "text-align" => value is "left" or "center" or "right" or "justify" or "start" or "end",
        "vertical-align" => value is "top" or "middle" or "bottom" or "baseline" or "sub" or "super",
        "text-decoration" => value is "none" or "underline" or "line-through" or "overline",
        "white-space" => value is "normal" or "nowrap" or "pre" or "pre-wrap" or "pre-line",
        "display" => value is "none" or "block" or "inline" or "inline-block" or "table" or "table-row" or "table-cell",
        "overflow" => value is "visible" or "hidden" or "clip",
        "visibility" => value is "visible" or "hidden" or "collapse",
        "position" => value is "static" or "relative" or "absolute" or "fixed",
        "mso-hide" => value is "all" or "none",
        "opacity" => IsLength(value, unitlessMaximum: 1),
        "left" or "top" or "z-index" => Offset().IsMatch(value),
        "clip" => EmptyClip().IsMatch(value),
        "clip-path" => value == "inset(50%)",
        _ => false
    };

    private static bool IsConcealmentProperty(string property) =>
        property is "visibility" or "position" or "mso-hide" or "opacity" or "left" or "top" or "z-index" or "clip" or "clip-path";

    private static bool IsBorderStyle(string value) =>
        value is "none" or "hidden" or "solid" or "dotted" or "dashed" or "double" or "inset" or "outset" or "groove" or "ridge";

    internal static string? SafeColor(string value) => Color().IsMatch(value) || RgbColor().IsMatch(value) ? value : null;

    private static string[] Words(string value) => value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static bool IsLengthList(string value, bool allowAuto) =>
        Words(value) is { Length: > 0 and <= 4 } lengths && lengths.All(item => allowAuto && item == "auto" || IsLength(item));

    private static bool IsLength(string value, double unitlessMaximum = 0)
    {
        var match = Length().Match(value);
        if (!match.Success || !double.TryParse(match.Groups[1].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double number))
            return false;
        double maximum = match.Groups[2].Value switch
        {
            "" => unitlessMaximum,
            "%" => 100,
            "em" or "rem" => 256,
            _ => 4096
        };
        return number <= maximum;
    }

    private static bool IsOffscreen(string? value)
    {
        if (value?.StartsWith('-') != true) return false;
        var match = Length().Match(value[1..]);
        return match.Success && double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) >=
            (match.Groups[2].Value is "%" or "em" or "rem" ? 100 : 500);
    }

    private static bool IsZero(string? value) =>
        value is not null && double.TryParse(Length().Match(value).Groups[1].Value,
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double number) && number == 0;

    [GeneratedRegex(@"(?s)/\*.*?\*/|/\*.*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Comments();
    [GeneratedRegex(@"\A(?:[a-zA-Z][a-zA-Z0-9-]{0,39}|(?:[a-zA-Z][a-zA-Z0-9-]{0,39})?[.#][a-zA-Z_][a-zA-Z_0-9-]{0,79})\z", RegexOptions.CultureInvariant)]
    private static partial Regex SimpleSelector();
    [GeneratedRegex(@"\A([0-9]{1,5}(?:\.[0-9]{1,4})?|\.[0-9]{1,4})(px|pt|em|rem|%)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Length();
    [GeneratedRegex(@"\A-?[0-9]{1,5}(?:\.[0-9]{1,4})?(?:px|pt|em|rem|%)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Offset();
    [GeneratedRegex(@"\Arect\(\s*0(?:px)?(?:\s*(?:,\s*|\s+)0(?:px)?){3}\s*\)\z", RegexOptions.CultureInvariant)]
    private static partial Regex EmptyClip();
    [GeneratedRegex(@"\A(?:#[0-9a-f]{3,4}|#[0-9a-f]{6}|#[0-9a-f]{8}|[a-z]{1,24})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Color();
    [GeneratedRegex(@"\A(?:rgb\(\s*[0-9]{1,3}%?(?:\s*,\s*[0-9]{1,3}%?){2}\s*\)|rgba\(\s*[0-9]{1,3}%?(?:\s*,\s*[0-9]{1,3}%?){2}\s*,\s*(?:1(?:\.0{1,4})?|0(?:\.[0-9]{1,4})?|\.[0-9]{1,4})\s*\))\z", RegexOptions.CultureInvariant)]
    private static partial Regex RgbColor();
    [GeneratedRegex("""\A(?:[a-z0-9][a-z0-9 -]*|'[a-z0-9][a-z0-9 -]*'|"[a-z0-9][a-z0-9 -]*")(?:\s*,\s*(?:[a-z0-9][a-z0-9 -]*|'[a-z0-9][a-z0-9 -]*'|"[a-z0-9][a-z0-9 -]*"))*\z""", RegexOptions.CultureInvariant)]
    private static partial Regex FontFamily();

    private readonly record struct Declaration(string Value, bool Important, int Specificity, int Order);
    internal readonly record struct Presentation(string Style, bool Hidden, bool? ZeroFont, string? Display, string? TextAlign);
}
