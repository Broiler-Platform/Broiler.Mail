// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   19
// Annotated:        9/19
// Exempt:           0
// Human-reviewed:   0/19
// IP risk:          Low
// Security risk:    High
// Criteria:         8/7
// Resource impact:  8/10 max
// Unverified:       19
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Net;
using System.Globalization;
using System.Text;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Infrastructure.Html;

namespace Broiler.Mail.Infrastructure.Preview;

/// <summary>Reduces mail to passive markup. The native sandbox and deny-all resource policy remain required.</summary>
// Hairs-AI:           Origin=AI; Spec=ADR-0005; IP=Low; Security=High; Resources=8; Fingerprint=824183
// Hairs-Falsified-If: a sender attribute other than validated passive layout attributes, safe CSS, or a permitted link or image source appears in the preview markup
// Hairs-Human:        PENDING
public static class HtmlPreviewPolicy
{
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=F7A59A
    // Hairs-Falsified-If: HTML between 128,001 and 1,280,000 characters is previewed although the component tells the user its preview limit is 128,000 characters
    // Hairs-Human:        PENDING
    public const int MaximumHtmlCharacters = 128_000 * 10;
    // Hairs-AI:           Origin=AI; Spec=ADR-0005; IP=None; Security=High; Resources=1; Fingerprint=DE8B1A
    // Hairs-Falsified-If: the set contains a tag that loads a resource, submits a form or embeds active content, such as form, input, link, base, meta, video or object
    // Hairs-Human:        PENDING
    private static readonly HashSet<string> AllowedTags = new(StringComparer.Ordinal)
    { "p", "div", "span", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i", "u", "s", "small", "sub", "sup", "blockquote", "pre", "code", "ul", "ol", "li", "dl", "dt", "dd", "center", "table", "thead", "tbody", "tfoot", "tr", "td", "th", "caption", "colgroup", "col", "a" };
    // Hairs-AI:           Origin=AI; Spec=ADR-0005; IP=None; Security=High; Resources=1; Fingerprint=5B8650
    // Hairs-Falsified-If: an <embed> element, which HTML never closes, suppresses every later token so the rest of the message is missing from the preview
    // Hairs-Human:        PENDING
    private static readonly HashSet<string> SuppressedTags = new(StringComparer.Ordinal)
    { "head", "script", "style", "iframe", "object", "embed", "svg", "math", "template", "noscript", "textarea", "xmp", "plaintext" };
    private static readonly HashSet<string> VoidTags = new(StringComparer.Ordinal)
    { "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr" };

    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=8; Fingerprint=B34788
    // Hairs-Falsified-If: the one-argument overload emits an http or https img element instead of the blocked-image placeholder
    // Hairs-Human:        PENDING
    public static HtmlPreviewDocument Create(string html) =>
        Create(html, embeddedImages: null, allowRemoteImages: false);

    // Hairs-AI:           Origin=AI; Spec=ADR-0005; IP=Low; Security=High; Resources=8; Fingerprint=A93792
    // Hairs-Falsified-If: one cid: image referenced by many img tags is inlined as a full base64 copy each time, so a message within the 2 MiB and 20,000-token limits produces gigabytes of markup
    // Hairs-Human:        PENDING
    /// <summary>Remote images can only be displayed from approved bytes already supplied by the caller.</summary>
    public static HtmlPreviewDocument Create(
        string html,
        IReadOnlyDictionary<string, MailEmbeddedImage>? embeddedImages,
        bool allowRemoteImages = false,
        bool textAndFormattingOnly = false)
    {
        ArgumentNullException.ThrowIfNull(html);
        if (html.Length > MaximumHtmlCharacters) throw new ArgumentException("HTML exceeds the preview limit.");

        using var reader = new StringReader(html);
        var tokenizer = new HtmlTokenizer(reader) { DecodeCharacterReferences = true };
        var tokens = new List<HtmlToken>();
        while (tokenizer.ReadNextToken(out var token))
        {
            if (tokens.Count >= 20_000) throw new ArgumentException("HTML is too complex to preview.");
            tokens.Add(token);
        }

        var styles = HtmlPreviewStyles.Read(tokens);
        var output = new StringBuilder("<!doctype html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:;")
            .Append(" font-src 'none'; connect-src 'none'; media-src 'none'; object-src 'none'; frame-src 'none'; child-src 'none'; worker-src 'none'; form-action 'none'; base-uri 'none'\"><meta name=\"referrer\" content=\"no-referrer\"><style>body{font:16px system-ui,sans-serif;line-height:1.5;margin:24px;overflow-wrap:anywhere;color:#202124;background:white}img{max-width:100%;height:auto;vertical-align:middle}table{max-width:100%}blockquote{border-left:3px solid #aaa;padding-left:12px}pre{white-space:pre-wrap}a{color:#185abc}</style></head><body");
        int bodyAttributes = output.Length;
        output.Append('>');
        bool bodyFormatted = false;
        var links = new HashSet<string>(StringComparer.Ordinal);
        var remoteImages = new HashSet<string>(StringComparer.Ordinal);
        bool hasEmbeddedImages = false;
        var openElements = new List<(string Name, bool HideText, string? LegacyAlign)>();
        string? suppressed = null;
        int suppressedDepth = 0;
        foreach (var token in tokens)
        {
            if (token is HtmlTagToken tag)
            {
                string name = tag.Name.ToLowerInvariant();
                bool isVoid = VoidTags.Contains(name);
                if (suppressed is not null)
                {
                    if (name == suppressed)
                    {
                        if (!tag.IsEndTag) suppressedDepth++;
                        else if (--suppressedDepth == 0) suppressed = null;
                    }
                    continue;
                }
                if (tag.IsEndTag)
                {
                    if (isVoid) continue;
                    int index = openElements.FindLastIndex(item => item.Name == name);
                    if (index >= 0) openElements.RemoveRange(index, openElements.Count - index);
                    if (AllowedTags.Contains(name)) output.Append("</").Append(name).Append('>');
                    continue;
                }
                if (SuppressedTags.Contains(name))
                {
                    if (!isVoid) { suppressed = name; suppressedDepth = 1; }
                    continue;
                }

                var presentation = styles.Resolve(tag, name);
                if (presentation.Hidden)
                {
                    if (!isVoid) { suppressed = name; suppressedDepth = 1; }
                    continue;
                }
                string? legacyAlign = openElements.Count > 0 ? openElements[^1].LegacyAlign : null;
                if (name is "td" or "th" && HtmlPreviewStyles.Attribute(tag, "align") is { } align)
                    legacyAlign = align.Trim().ToLowerInvariant();
                if (presentation.TextAlign is not null && presentation.TextAlign != legacyAlign)
                    legacyAlign = null;
                if (!isVoid)
                {
                    if (openElements.Count >= 256) throw new ArgumentException("HTML is too deeply nested to preview.");
                    bool hideText = presentation.ZeroFont ?? (openElements.Count > 0 && openElements[^1].HideText);
                    openElements.Add((name, hideText, legacyAlign));
                }
                if (name == "body" && !bodyFormatted)
                {
                    bodyFormatted = true;
                    var attributes = new StringBuilder();
                    AppendLayoutAttributes(attributes, tag, name, presentation.Style);
                    output.Insert(bodyAttributes, attributes);
                }

                if (name == "img")
                {
                    if (textAndFormattingOnly) continue;
                    var src = tag.Attributes.FirstOrDefault(a => a.Name.Equals("src", StringComparison.OrdinalIgnoreCase))?.Value;
                    var alt = tag.Attributes.FirstOrDefault(a => a.Name.Equals("alt", StringComparison.OrdinalIgnoreCase))?.Value;
                    var width = tag.Attributes.FirstOrDefault(a => a.Name.Equals("width", StringComparison.OrdinalIgnoreCase))?.Value;
                    var height = tag.Attributes.FirstOrDefault(a => a.Name.Equals("height", StringComparison.OrdinalIgnoreCase))?.Value;
                    string? safeAlt = alt is { Length: > 0 and <= 256 } && !alt.Any(char.IsControl) ? alt : null;
                    string? safeWidth = GetSafeDimension(width);
                    string? safeHeight = GetSafeDimension(height);
                    // Legacy cell alignment also positions block images in browsers.
                    // The native renderer aligns inline boxes for the same cell hint.
                    string imageStyle = presentation.Display == "block" && legacyAlign is "right" or "center"
                        ? presentation.Style.Replace("display:block", "display:inline", StringComparison.Ordinal)
                        : presentation.Style;
                    if (src is not null && src.StartsWith("cid:", StringComparison.OrdinalIgnoreCase))
                    {
                        string cid = src[4..].Trim().Trim('<', '>', '"', '\'');
                        string unescapedCid = Uri.UnescapeDataString(cid);
                        MailEmbeddedImage? image = null;
                        if (embeddedImages is not null &&
                            (embeddedImages.TryGetValue(cid, out image) ||
                             embeddedImages.TryGetValue(unescapedCid, out image)))
                        {
                            AppendEmbeddedImage(image);
                        }
                    }
                    else if (src is not null && TryValidateSafeDataImageUri(src, out string? safeDataUri))
                    {
                        hasEmbeddedImages = true;
                        AppendImageTag(output, safeDataUri!, safeAlt, safeWidth, safeHeight, imageStyle);
                    }
                    else if (TryExternalLink(src, out var uri))
                    {
                        remoteImages.Add(uri!.AbsoluteUri);
                        if (allowRemoteImages)
                        {
                            MailEmbeddedImage? downloaded = null;
                            if (embeddedImages is not null &&
                                (embeddedImages.TryGetValue(uri.AbsoluteUri, out downloaded) ||
                                 (src is not null && embeddedImages.TryGetValue(src, out downloaded))))
                            {
                                AppendEmbeddedImage(downloaded);
                            }
                            else
                            {
                                output.Append("<span>[Remote image unavailable]</span>");
                            }
                        }
                        else
                        {
                            output.Append("<span style=\"color:#5f6368;font-size:0.9em;border:1px dashed #ccc;padding:2px 6px;border-radius:3px;\">[Remote image blocked")
                                .Append(safeAlt is not null ? $": {WebUtility.HtmlEncode(safeAlt)}" : "")
                                .Append("]</span>");
                        }
                    }
                    else if (src is not null && embeddedImages is not null &&
                             (embeddedImages.TryGetValue(src, out var relImage) ||
                              embeddedImages.TryGetValue(src.TrimStart('.', '/'), out relImage)))
                    {
                        AppendEmbeddedImage(relImage);
                    }
                    continue;

                    void AppendEmbeddedImage(MailEmbeddedImage image)
                    {
                        if (!image.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
                            !AllowedDataImageSubtypes.Contains(image.ContentType[6..])) return;
                        hasEmbeddedImages = true;
                        AppendImageTag(output, $"data:{image.ContentType};base64,{Convert.ToBase64String(image.Data)}",
                            safeAlt, safeWidth, safeHeight, imageStyle);
                    }
                }

                if (!AllowedTags.Contains(name)) continue;
                output.Append('<').Append(name);
                AppendLayoutAttributes(output, tag, name, presentation.Style);
                if (name == "a" && !textAndFormattingOnly)
                {
                    var href = tag.Attributes.FirstOrDefault(attribute => attribute.Name.Equals("href", StringComparison.OrdinalIgnoreCase))?.Value;
                    if (TryExternalLink(href, out var uri))
                    {
                        links.Add(uri!.AbsoluteUri);
                        output.Append(" href=\"").Append(WebUtility.HtmlEncode(uri.AbsoluteUri)).Append("\" rel=\"noreferrer noopener\"");
                    }
                }
                output.Append('>');
            }
            else if (suppressed is null && token is HtmlDataToken data &&
                (openElements.Count == 0 || !openElements[^1].HideText))
                output.Append(WebUtility.HtmlEncode(PreviewText(data.Data)));
        }
        output.Append("</body></html>");
        MailLogger.Debug("HtmlPolicy", $"Sanitized preview: Links={links.Count}, RemoteImages={remoteImages.Count}, HasEmbeddedImages={hasEmbeddedImages}, OutputLength={output.Length}");
        return new(output.ToString(), links, remoteImages, hasEmbeddedImages);
    }

    private static readonly HashSet<string> AllowedDataImageSubtypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "png", "jpeg", "jpg", "gif", "webp", "bmp", "x-png", "pjpeg", "x-ms-bmp"
    };

    /// <summary>
    /// Validates and normalizes an inline data: URI image. Ensures safe raster formats only (no SVG or active content),
    /// strictly prevents attribute breakout by rejecting quotes and tags, and canonicalizes the base64 content.
    /// </summary>
    public static bool TryValidateSafeDataImageUri(string? dataUri, out string? safeUri)
    {
        safeUri = null;
        if (string.IsNullOrWhiteSpace(dataUri)) return false;
        if (dataUri.Length > 10_000_000) return false;

        if (!dataUri.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return false;

        int semicolonIndex = dataUri.IndexOf(';');
        if (semicolonIndex <= 11) return false;

        string subtype = dataUri.Substring(11, semicolonIndex - 11).Trim().ToLowerInvariant();
        if (!AllowedDataImageSubtypes.Contains(subtype)) return false;

        int commaIndex = dataUri.IndexOf(',', semicolonIndex);
        if (commaIndex < 0) return false;

        string encodingPart = dataUri.Substring(semicolonIndex + 1, commaIndex - semicolonIndex - 1).Trim();
        if (!encodingPart.Equals("base64", StringComparison.OrdinalIgnoreCase)) return false;

        string base64Data = dataUri.Substring(commaIndex + 1).Trim();
        if (base64Data.Length == 0) return false;

        foreach (char c in base64Data)
        {
            if (char.IsWhiteSpace(c)) continue;
            if (c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '+' or '/' or '=')
            {
                continue;
            }
            return false;
        }

        if (subtype is "jpg" or "pjpeg") subtype = "jpeg";
        else if (subtype is "x-png") subtype = "png";
        else if (subtype is "x-ms-bmp") subtype = "bmp";

        string cleanBase64 = base64Data.Replace("\r", "").Replace("\n", "").Replace(" ", "").Replace("\t", "");
        safeUri = $"data:image/{subtype};base64,{cleanBase64}";
        return true;
    }

    private static void AppendLayoutAttributes(StringBuilder output, HtmlTagToken tag, string name, string style)
    {
        bool table = name == "table";
        bool cell = name is "td" or "th";
        foreach (var attribute in tag.Attributes)
        {
            string key = attribute.Name.ToLowerInvariant();
            if (attribute.Value.Length > 40) continue;
            string value = attribute.Value.Trim().ToLowerInvariant();
            string? safe = key switch
            {
                "width" or "height" when table || cell || name is "tr" or "col" or "colgroup" => GetSafeDimension(value),
                "border" or "cellspacing" or "cellpadding" when table => GetSafeInteger(value, 0, 100),
                "rowspan" or "colspan" when cell => GetSafeInteger(value, 1, 100),
                "span" when name is "col" or "colgroup" => GetSafeInteger(value, 1, 100),
                "bgcolor" when table || cell || name is "body" or "tr" or "tbody" or "thead" or "tfoot" => HtmlPreviewStyles.SafeColor(value),
                "align" when value is "left" or "center" or "right" or "justify" => value,
                "valign" when value is "top" or "middle" or "bottom" or "baseline" => value,
                "dir" when value is "ltr" or "rtl" or "auto" => value,
                "role" when table && value == "presentation" => value,
                "nowrap" when cell => "nowrap",
                _ => null
            };
            if (safe is not null) AppendAttribute(output, key, safe);
        }
        if (style.Length > 0) AppendAttribute(output, "style", style);
    }

    private static string? GetSafeDimension(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 16) return null;
        value = value.Trim().ToLowerInvariant();
        if (value.EndsWith('%')) return GetSafeInteger(value[..^1], 0, 100) is { } percent ? percent + "%" : null;
        if (value.EndsWith("px", StringComparison.Ordinal)) value = value[..^2];
        return GetSafeInteger(value, 0, 4096);
    }

    private static string? GetSafeInteger(string value, int minimum, int maximum) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number >= minimum && number <= maximum
            ? number.ToString(CultureInfo.InvariantCulture) : null;

    private static void AppendAttribute(StringBuilder output, string name, string value) =>
        output.Append(' ').Append(name).Append("=\"").Append(WebUtility.HtmlEncode(value)).Append('"');

    private static string PreviewText(string value)
    {
        int first = value.AsSpan().IndexOfAny("\u200B\u200C\u200D\u2060\uFEFF");
        if (first < 0) return value;
        var text = new StringBuilder(value.Length).Append(value.AsSpan(0, first));
        for (int i = first; i < value.Length; i++)
        {
            char current = value[i];
            if (current is '\u2060' or '\uFEFF') continue;
            // The Windows renderer may draw a missing-glyph box for format controls.
            // Keep joiners in scripts and emoji where they are needed for shaping.
            if (current is '\u200B' or '\u200C' or '\u200D')
            {
                char before = i > 0 ? value[i - 1] : ' ';
                char after = i + 1 < value.Length ? value[i + 1] : ' ';
                if (IsWesternText(before) && IsWesternText(after)) continue;
            }
            text.Append(current);
        }
        return text.ToString();
    }

    private static bool IsWesternText(char value) =>
        value is <= '\u024F' or (>= '\u0400' and <= '\u052F') || char.IsWhiteSpace(value);

    private static void AppendImageTag(StringBuilder output, string src, string? safeAlt, string? safeWidth, string? safeHeight, string style)
    {
        output.Append("<img");
        AppendAttribute(output, "src", src);
        if (safeAlt is not null) AppendAttribute(output, "alt", safeAlt);
        if (safeWidth is not null) AppendAttribute(output, "width", safeWidth);
        if (safeHeight is not null) AppendAttribute(output, "height", safeHeight);
        AppendAttribute(output, "style", style.Length == 0 ? "max-width:100%;height:auto" : "max-width:100%;" + style);
        output.Append('>');
    }

    // Hairs-AI:           Origin=AI; Spec=ADR-0005; IP=Low; Security=High; Resources=2; Fingerprint=6D2504
    // Hairs-Falsified-If: a value whose scheme is not http or https, or that carries userinfo or a control character, returns true
    // Hairs-Human:        PENDING
    public static bool TryExternalLink(string? value, out Uri? uri)
    {
        uri = null;
        return value is { Length: > 0 and <= 4096 } && !value.Any(char.IsControl)
            && Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme is "http" or "https"
            && uri.UserInfo.Length == 0 && !string.IsNullOrEmpty(uri.Host);
    }
}

// Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=30D8CA
// Hairs-Human:        PENDING
public sealed record HtmlPreviewDocument(
    string Html,
    IReadOnlySet<string> ExternalLinks,
    IReadOnlySet<string> RemoteImageUrls,
    bool HasEmbeddedImages = false)
{
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=7F3689
    // Hairs-Falsified-If: a document built with the two-argument constructor reports remote image URLs or embedded images
    // Hairs-Human:        PENDING
    public HtmlPreviewDocument(string html, IReadOnlySet<string> externalLinks)
        : this(html, externalLinks, new HashSet<string>(StringComparer.Ordinal), false) { }
}
