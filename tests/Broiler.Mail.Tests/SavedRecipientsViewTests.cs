using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.ComboBox.Standard;
using Broiler.UI.ListView.Standard;
using Broiler.UI.Edit.Standard;
using Broiler.UI.Forms.Standard;
using Broiler.UI.Standard;

using Broiler.UI.TabView.Standard;

namespace Broiler.Mail.Tests;

[Collection("UI theme")]
public sealed class SavedRecipientsViewTests
{
    [Fact]
    public async Task ExplicitBccSelectionUpdatesVisibleFieldAndRemovalLeavesDraftUntouched()
    {
        using var directory = new TestDirectory(); var account = TestDirectory.Profile(); var book = new JsonRecipientBook(directory.File("recipients.json"));
        await book.SaveAsync(new(account.Id, "saved@example.test", "Saved person"));
        using var composer = new ComposerViewModel(recipientBook: book);
        composer.SetAccount(account);
        composer.StartNew();
        await composer.RecipientBook!.LoadTask;
        using var inbox = new InboxViewModel(new TestMailReceiver(), new ImmediateUiDispatcher());
        using var root = new ComposerView(composer, inbox).CreateContent();
        var tabs = All(root).OfType<StandardTabView>().Single();
        Assert.True(tabs.SelectTab("contacts"));
        var picker = All(root).OfType<StandardListView>().Single(item => item.AccessibleName == "Saved contacts"); picker.SelectedItemId = Assert.Single(picker.Items).Id;
        var target = All(root).OfType<StandardComboBox>().Single(item => item.AccessibleName == "Recipient destination field"); target.SelectedIndex = 2;
        All(root).OfType<StandardButton>().Single(item => item.Text == "Insert selected recipient").Click();
        Assert.Equal("Saved person <saved@example.test>", picker.Items[0].Text);
        Assert.Equal("\"Saved person\" <saved@example.test>", composer.Bcc); Assert.Empty(composer.To); Assert.Empty(composer.Cc);
        var field = All(root).OfType<FormField>().Single(item => item.Label.Text == "Bcc"); Assert.Equal(composer.Bcc, ((StandardEdit)field.Control).Text);
        Assert.Equal("copies", tabs.SelectedTab?.Id);
        await composer.RecipientBook.RemoveAsync("saved@example.test");
        Assert.Empty(picker.Items); Assert.Equal("\"Saved person\" <saved@example.test>", composer.Bcc); Assert.Empty(await book.LoadAsync(account.Id));
    }
    private static IEnumerable<UiElement> All(UiElement root)
    { yield return root; foreach (var child in root.Children) foreach (var item in All(child)) yield return item; }
}
