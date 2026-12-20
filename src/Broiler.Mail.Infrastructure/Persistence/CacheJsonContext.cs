// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   1
// Annotated:        0/1
// Exempt:           0
// Human-reviewed:   0/1
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       1
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text.Json.Serialization;
using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Infrastructure.Persistence;

[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(MailMessageBody))]
[JsonSerializable(typeof(MailFolder[]))]
internal partial class CacheJsonContext : JsonSerializerContext;
