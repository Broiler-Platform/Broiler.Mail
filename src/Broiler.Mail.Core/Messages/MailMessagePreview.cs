// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        0/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Globalization;
using System.Text;

namespace Broiler.Mail.Core.Messages;

/// <summary>Builds a short inbox excerpt from decoded plain text.</summary>
public static class MailMessagePreview
{
    private const int MaximumLength = 140;

    public static string? FromPlainText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var preview = new StringBuilder(MaximumLength);
        bool space = false;
        int offset = 0;
        while (offset < text.Length)
        {
            char current = text[offset];
            if (char.IsWhiteSpace(current) || char.IsControl(current))
            {
                space = preview.Length != 0;
                offset++;
                continue;
            }

            int length = StringInfo.GetNextTextElementLength(text.AsSpan(offset));
            if (preview.Length + length + (space ? 1 : 0) > MaximumLength)
            {
                if (preview.Length > 0) preview.Append('…');
                break;
            }

            if (space) preview.Append(' ');
            space = false;
            preview.Append(text, offset, length);
            offset += length;
        }

        return preview.Length == 0 ? null : preview.ToString();
    }
}
