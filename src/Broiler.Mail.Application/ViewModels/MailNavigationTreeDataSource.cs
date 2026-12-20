// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   17
// Annotated:        0/17
// Exempt:           10
// Human-reviewed:   0/17
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       17
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.UI.TreeView;

namespace Broiler.Mail.Application.ViewModels;

internal enum MailDestination { Folder, Starred, Drafts, Outbox, Originals, Unified, Account }
internal sealed record MailNavigationTarget(MailDestination Destination, AccountId? Account = null, string? Mailbox = null);
internal sealed record MailNavigationAccount(AccountProfile Profile, IReadOnlyList<MailFolder> Folders,
    IReadOnlyList<MailFolderRoleMapping> Roles, int Unread, int Drafts, int Outbox, bool NeedsReview);

internal sealed class MailNavigationTreeDataSource : IObservableTreeDataSource
{
    private sealed record Node(TreeNodePresentation Presentation, TreeNodeId Parent, MailNavigationTarget? Target)
    {
        public List<TreeNodeId> Children { get; } = [];
    }

    private Dictionary<TreeNodeId, Node> _nodes = [];
    public TreeNodeId Root { get; } = new("mail");
    public event EventHandler<TreeDataChangedEventArgs>? DataChanged;

    public int GetChildCount(TreeNodeId node) => _nodes.GetValueOrDefault(node)?.Children.Count ?? 0;
    public TreeNodeId GetChild(TreeNodeId node, int index) => _nodes[node].Children[index];
    public bool CanExpand(TreeNodeId node) => GetChildCount(node) > 0;
    public TreeNodePresentation GetPresentation(TreeNodeId node) => _nodes[node].Presentation;
    public MailNavigationTarget? Target(TreeNodeId node) => _nodes.GetValueOrDefault(node)?.Target;
    public bool Contains(TreeNodeId node) => _nodes.ContainsKey(node);
    public IReadOnlyList<TreeNodeId> Ancestors(TreeNodeId node)
    {
        var path = new List<TreeNodeId>();
        while (_nodes.TryGetValue(node, out var item) && !item.Parent.IsNone && item.Parent != Root)
        {
            node = item.Parent;
            path.Insert(0, node);
        }
        return path;
    }

    public static TreeNodeId Id(MailDestination destination, AccountId? account = null, string? mailbox = null) =>
        new($"{destination}:{account}:{mailbox}");

    public void Update(IReadOnlyList<MailNavigationAccount> accounts, bool unified, bool originals, bool starred)
    {
        Dictionary<TreeNodeId, Node> next = [];
        Add(Root, default, "", null);
        if (unified && accounts.Count > 1)
            Add(Id(MailDestination.Unified), Root, "Unified Saved Inbox", new(MailDestination.Unified));

        foreach (var account in accounts)
        {
            var profile = account.Profile;
            var id = profile.Id;
            var parent = Root;
            if (accounts.Count > 1)
            {
                parent = Id(MailDestination.Account, id);
                Add(parent, Root, string.IsNullOrWhiteSpace(profile.DisplayName) ? profile.EmailAddress : profile.DisplayName,
                    new(MailDestination.Account, id), profile.IsEnabled ? null : "Offline");
            }

            var folders = account.Folders.DistinctBy(folder => folder.MailboxId).ToDictionary(folder => folder.MailboxId, StringComparer.Ordinal);
            var inbox = folders.GetValueOrDefault("INBOX") ?? new MailFolder("INBOX", null, true, []);
            AddFolder(inbox, parent, "Inbox", Count(account.Unread));
            if (starred) Add(Id(MailDestination.Starred, id), parent, "Starred", new(MailDestination.Starred, id));
            Add(Id(MailDestination.Drafts, id), parent, "Drafts", new(MailDestination.Drafts, id), Count(account.Drafts));
            Add(Id(MailDestination.Outbox, id), parent, "Outbox", new(MailDestination.Outbox, id), Count(account.Outbox),
                account.NeedsReview ? TreeNodeDecoration.Warning : TreeNodeDecoration.None);

            var roles = account.Roles.Where(role => role.MailboxId is not null).ToLookup(role => role.MailboxId, StringComparer.Ordinal);
            var folderPaths = new Dictionary<string, (string Parent, string Label)>(StringComparer.Ordinal);
            foreach (var folder in account.Folders.Where(folder => !string.IsNullOrEmpty(folder.HierarchyDelimiter)))
            {
                var delimited = folder.MailboxId.Split(folder.HierarchyDelimiter!);
                if (delimited.Length < 2 || delimited.Length > 64 || delimited.Any(string.IsNullOrEmpty)) continue;
                string prefix = delimited[0];
                for (int i = 1; i < delimited.Length; i++)
                {
                    string path = prefix + folder.HierarchyDelimiter + delimited[i];
                    folderPaths.TryAdd(path, (prefix, delimited[i]));
                    prefix = path;
                }
            }

            foreach (var role in account.Roles.Where(role => role.MailboxId is not null))
                if (folders.TryGetValue(role.MailboxId!, out var folder) && folder.IsSelectable && !folderPaths.ContainsKey(folder.MailboxId))
                    AddFolder(folder, parent, RoleLabel(role.Role));
            foreach (var folder in account.Folders)
                AddPath(folder.MailboxId);
            if (originals) Add(Id(MailDestination.Originals, id), parent, "Saved Originals", new(MailDestination.Originals, id));

            TreeNodeId AddPath(string path)
            {
                var key = Id(MailDestination.Folder, id, path);
                if (next.ContainsKey(key)) return key;
                var actual = folders.GetValueOrDefault(path) ?? new MailFolder(path, null, false, []);
                var hierarchy = folderPaths.GetValueOrDefault(path);
                string label = hierarchy.Label ?? path;
                if (roles[path].FirstOrDefault() is { } mapped) label = RoleLabel(mapped.Role);
                return AddFolder(actual, hierarchy.Parent is null ? parent : AddPath(hierarchy.Parent), label);
            }

            TreeNodeId AddFolder(MailFolder folder, TreeNodeId owner, string label, string? secondary = null)
            {
                var key = Id(MailDestination.Folder, id, folder.MailboxId);
                if (!next.ContainsKey(key)) Add(key, owner, label,
                    folder.IsSelectable ? new(MailDestination.Folder, id, folder.MailboxId) : null, secondary);
                return key;
            }
        }

        if (next.Count == _nodes.Count && next.All(pair => _nodes.TryGetValue(pair.Key, out var old) &&
            old.Presentation == pair.Value.Presentation && old.Target == pair.Value.Target && old.Children.SequenceEqual(pair.Value.Children))) return;
        _nodes = next;
        DataChanged?.Invoke(this, new TreeDataChangedEventArgs(TreeNodeId.None));

        void Add(TreeNodeId id, TreeNodeId parent, string label, MailNavigationTarget? target,
            string? secondary = null, TreeNodeDecoration decoration = TreeNodeDecoration.None)
        {
            next.Add(id, new(new(id, label, secondary, Decoration: decoration), parent, target));
            if (!parent.IsNone) next[parent].Children.Add(id);
        }
    }

    private static string? Count(int count) => count > 0 ? count.ToString(System.Globalization.CultureInfo.CurrentCulture) : null;
    private static string RoleLabel(MailFolderRole role) => role == MailFolderRole.Drafts ? "Server Drafts" : role.ToString();
}
