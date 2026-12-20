using linc.E2ETests.PageObjects;
using linc.E2ETests.Utility;
using Microsoft.Playwright;
using MimeKit;
using NUnit.Framework;

namespace linc.E2ETests.Processes;

/// <summary>
/// The publication agreement, one per author, from the acceptance email to signing and deleting it.
///
/// One dossier is shared by the whole fixture and the tests run in order:
///   - author "full":  a registered user with the same names and email, may sign; uses the site in Bulgarian
///   - author "email": a registered user with the same email but other names, may sign; uses the site in English
///   - author "names": a registered user with the same names but another email, is refused
///   - a registered user matching no author, is refused
///   
/// All email goes to the one test inbox (EmailConfig.OverwriteRecipients), so messages are matched
/// by the run token in the author names and by the agreement link they contain.
///
/// The head editor works in Bulgarian, the dossier is in English.
/// </summary>
[NonParallelizable]
public class PublicationAgreementAcceptance : TestBase
{
    private DossierPages _dossiers = null!;

    private RegisteredUser _fullMatchUser = null!;
    private RegisteredUser _emailMatchUser = null!;
    private RegisteredUser _namesMatchUser = null!;
    private RegisteredUser _noMatchUser = null!;

    private AuthorInput _fullMatchAuthor = null!;
    private AuthorInput _emailMatchAuthor = null!;
    private AuthorInput _namesMatchAuthor = null!;

    private string _dossierTitle = null!;
    private int _dossierId;
    private readonly Dictionary<string, int> _authorIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Uri> _agreementLinks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _invitationSubjects = new(StringComparer.OrdinalIgnoreCase);

    [OneTimeSetUp]
    public async Task CreateAcceptedDossier()
    {
        _dossiers = new DossierPages(BaseUri);

        // users first, so the dossier authors can be matched to them
        _fullMatchUser = await RegisterUserAsync("Agree", "Full", culture: "bg");
        _emailMatchUser = await RegisterUserAsync("Other", "Person", culture: "en");
        _namesMatchUser = await RegisterUserAsync("Agree", "Names");
        _noMatchUser = await RegisterUserAsync("Agree", "Nobody");

        _fullMatchAuthor = new AuthorInput(_fullMatchUser.FirstName, _fullMatchUser.LastName, _fullMatchUser.Email);
        _emailMatchAuthor = new AuthorInput("Agree", $"Email {TestRun.NewToken()}", _emailMatchUser.Email);
        _namesMatchAuthor = new AuthorInput(_namesMatchUser.FirstName, _namesMatchUser.LastName, $"{TestRun.NewToken()}@test.com");

        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        _dossierTitle = $"Dossier agreements {TestRun.NewToken()}";
        _dossierId = await _dossiers.CreateAsync(headEditor, _dossierTitle,
            new[] { _fullMatchAuthor, _emailMatchAuthor, _namesMatchAuthor }, FixturePath("test-document.docx"),
            SeedData.LanguageIdEn);

        foreach (var author in await _dossiers.GetAuthorsAsync(headEditor, _dossierId))
        {
            _authorIds[author.Names] = author.Id!.Value;
        }

        // accepting the dossier sends one agreement email per author
        var acceptedAt = DateTimeOffset.UtcNow;
        await _dossiers.SetStatusAsync(headEditor, _dossierId, "Accepted");

        using var emailVerifier = new EmailVerifier(Config);
        foreach (var author in new[] { _fullMatchAuthor, _emailMatchAuthor, _namesMatchAuthor })
        {
            var authorId = _authorIds[author.Names];
            var linkPath = $"/dossier/{_dossierId}/agreement";

            var message = await emailVerifier.WaitForMessageAsync(LastWord(author.LastName), acceptedAt,
                m => AgreementLink(m, linkPath, authorId) != null);

            _agreementLinks[author.Names] = AgreementLink(message, linkPath, authorId)!;
            _invitationSubjects[author.Names] = message.Subject ?? string.Empty;
        }

        await ConfirmEmailAsync(_fullMatchUser, "bg");
        await ConfirmEmailAsync(_namesMatchUser);
        await ConfirmEmailAsync(_noMatchUser);
    }

    private static string LastWord(string value) => value.Split(' ').Last();

    private static Uri? AgreementLink(MimeMessage message, string linkPath, int authorId)
    {
        var link = EmailVerifier.FindLink(message, linkPath);
        return link != null && link.Query.Contains($"aid={authorId}") ? link : null;
    }

    /// <summary>
    /// The link from the email, but on the configured server (the email may carry another host).
    /// </summary>
    private string AgreementUrl(AuthorInput author) =>
        new Uri(BaseUri, _agreementLinks[author.Names].PathAndQuery).ToString();

    private static async Task SubmitAgreementAsync(IPage page)
    {
        await page.CheckAsync("#agreement-form input#agreement");
        await page.ClickAsync("#agreement-form input[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static async Task<string> GetAntiforgeryTokenAsync(IPage page)
    {
        var token = await page.Locator("input[name='__RequestVerificationToken']").First.GetAttributeAsync("value");
        Assert.That(token, Is.Not.Null.And.Not.Empty);
        return token!;
    }

    private async Task PostAgreementAsync(IPage page, int authorId, string antiforgeryToken, string? language = null)
    {
        var form = page.APIRequest.CreateFormData();
        form.Set("agreement", "on");
        form.Set("aid", authorId);
        form.Set("__RequestVerificationToken", antiforgeryToken);

        if (language != null)
        {
            form.Set("language", language);
        }

        var response = await page.APIRequest.PostAsync(Url($"/dossier/{_dossierId}/agreement"),
            new APIRequestContextOptions
            {
                Form = form,
                MaxRedirects = 0
            });

        Assert.That(response.Status, Is.EqualTo(302), "The POST should pass antiforgery validation and redirect.");
        await page.GotoAsync(Url("/"));
    }

    private async Task ConfirmEmailAsync(RegisteredUser user, string culture = "en")
    {
        using var emailVerifier = new EmailVerifier(Config);
        var confirmationLink = await emailVerifier.AssertRegisterConfirmationSent(culture, user.Token, user.RegisteredAt);
        await user.Page.GotoAsync(new Uri(BaseUri, confirmationLink.PathAndQuery).ToString());
    }

    /// <summary>
    /// Checks that the open signing page is in the given language and returns the clauses the author reads on it.
    /// </summary>
    private static async Task<IReadOnlyList<string>> ReadClausesAsync(IPage page, string culture)
    {
        Assert.That(await page.Locator("html").GetAttributeAsync("lang"), Is.EqualTo(culture));
        await Assertions.Expect(page.Locator("main h1"))
            .ToHaveTextAsync(SiteText.Get("ContactSection_PublicationAgreement_Title", culture));

        // only the innermost items: the text of an item with a nested list is not continuous in the PDF
        var clauses = await page.Locator("main h1 ~ ol li:not(:has(ol))").AllInnerTextsAsync();
        Assert.That(clauses, Is.Not.Empty, "The signing page shows no clauses.");

        return clauses;
    }

    /// <summary>
    /// Opens the stored PDF as the author and checks that it is the agreement they signed:
    /// the clauses they read, in the same language, with their names and the title of the dossier.
    /// </summary>
    private async Task AssertSignedPdfAsync(RegisteredUser signer, AuthorInput author, string culture,
        IReadOnlyList<string> clauses)
    {
        var response = await signer.Page.APIRequest.GetAsync(AgreementUrl(author));
        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(response.Headers["content-type"], Does.Contain("pdf"),
            "The author should be able to open the agreement they signed.");

        var content = await response.BodyAsync();

        // keep the file with the test results, to look at it
        var filePath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"agreement-{_dossierId}-{_authorIds[author.Names]}-{culture}.pdf");
        await File.WriteAllBytesAsync(filePath, content);
        TestContext.AddTestAttachment(filePath);

        var text = PdfText.ReadCompact(content);
        var otherCulture = culture == "bg" ? "en" : "bg";

        Assert.Multiple(() =>
        {
            foreach (var expected in clauses.Concat(new[]
                     {
                         SiteText.Get("ContactSection_PublicationAgreement_Title", culture),
                         SiteText.Get("Agreement_Sign_Checkbox", culture),
                         $"{SiteText.Get("Agreement_Pdf_CorrespondingAuthor", culture)}: {author.Names}",
                         $"{SiteText.Get("Agreement_Pdf_Signed", culture)}: {signer.Names}",
                         _dossierTitle,
                         "creativecommons.org/licenses/by-nc/4.0/"
                     }))
            {
                Assert.That(text, Does.Contain(PdfText.Compact(expected)).IgnoreCase);
            }

            Assert.That(text, Does.Not.Contain("by-nc-nd").IgnoreCase);
            Assert.That(text, Does.Not.Contain(PdfText.Compact(SiteText.Get("Agreement_Sign_Checkbox", otherCulture))).IgnoreCase,
                $"The '{culture}' agreement should not have '{otherCulture}' text.");
        });
    }

    /// <summary>
    /// Step 1. When the dossier was accepted (in the setup above), each of the three authors
    /// must have received an email with their own link to the publication agreement.
    /// </summary>
    [Test, Order(1)]
    public void EachAuthor_ReceivesOwnAgreementLink()
    {
        Assert.That(_agreementLinks.Keys, Is.EquivalentTo(new[]
        {
            _fullMatchAuthor.Names, _emailMatchAuthor.Names, _namesMatchAuthor.Names
        }));
    }

    /// <summary>
    /// Step 1, the language. The invitation must be in the language of the author's account, not in the language
    /// of the editor who accepted the dossier (Bulgarian). Nobody has an account with the email of the third
    /// author, but both their namesake and the dossier are in English.
    /// </summary>
    [Test, Order(1)]
    public void EachAuthor_IsInvitedInTheirLanguage()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_invitationSubjects[_fullMatchAuthor.Names],
                Is.EqualTo(SiteText.EmailSubject("Email_Agreement_Subject", "bg")));
            Assert.That(_invitationSubjects[_emailMatchAuthor.Names],
                Is.EqualTo(SiteText.EmailSubject("Email_Agreement_Subject", "en")));
            Assert.That(_invitationSubjects[_namesMatchAuthor.Names],
                Is.EqualTo(SiteText.EmailSubject("Email_Agreement_Subject", "en")));
        });
    }

    /// <summary>
    /// Step 2. The author opens their agreement and submits it without ticking "I agree".
    /// They must stay on the agreement page and see a warning; nothing is signed.
    /// </summary>
    [Test, Order(2)]
    public async Task EmptySubmission_ReturnsToFormWithWarning()
    {
        var page = _fullMatchUser.Page;
        await page.GotoAsync(AgreementUrl(_fullMatchAuthor));

        // skip the browser's own check to reach the server-side one
        await page.EvalOnSelectorAsync("#agreement-form input#agreement", "e => e.removeAttribute('required')");
        await page.ClickAsync("#agreement-form input[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(CurrentPath(page), Is.EqualTo($"/dossier/{_dossierId}/agreement"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));
    }

    /// <summary>
    /// Step 3. A user with no matching author must not sign another author's agreement by POST,
    /// even when the request includes a valid antiforgery token.
    /// </summary>
    [Test, Order(3)]
    public async Task NoMatchPost_IsRejected()
    {
        var page = _noMatchUser.Page;
        await page.GotoAsync(Url("/identity/account/manage/email"));
        var token = await GetAntiforgeryTokenAsync(page);
        await PostAgreementAsync(page, _authorIds[_fullMatchAuthor.Names], token);

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));

        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        await Assertions.Expect(DossierPages.SignedAgreementLink(headEditor, _authorIds[_fullMatchAuthor.Names]))
            .ToHaveCountAsync(0);
    }

    /// <summary>
    /// Step 4. A user with the same names as an author but a different email must not sign by POST.
    /// </summary>
    [Test, Order(4)]
    public async Task NamesOnlyPost_IsRejected()
    {
        var page = _namesMatchUser.Page;
        await page.GotoAsync(Url("/identity/account/manage/email"));
        var token = await GetAntiforgeryTokenAsync(page);
        await PostAgreementAsync(page, _authorIds[_namesMatchAuthor.Names], token);

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));

        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        await Assertions.Expect(DossierPages.SignedAgreementLink(headEditor, _authorIds[_namesMatchAuthor.Names]))
            .ToHaveCountAsync(0);
    }

    /// <summary>
    /// Step 5. A user with the author's email but an unconfirmed account must be refused on both
    /// GET and POST. After confirming the address, the user can sign, here in English: the email is enough
    /// to prove they are the author, even though their names differ. Signing links the author to them, so they
    /// must then be able to open the signed agreement, which must be the English text they read.
    /// </summary>
    [Test, Order(5)]
    public async Task UnconfirmedEmail_CannotSignUntilConfirmed()
    {
        var page = _emailMatchUser.Page;
        await page.GotoAsync(AgreementUrl(_emailMatchAuthor));

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));
        await Assertions.Expect(page.Locator(".swal2-html-container a[href*='resend-email-confirmation']"))
            .ToHaveCountAsync(1);

        await page.GotoAsync(Url("/identity/account/manage/email"));
        var token = await GetAntiforgeryTokenAsync(page);
        await PostAgreementAsync(page, _authorIds[_emailMatchAuthor.Names], token);

        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));
        await Assertions.Expect(page.Locator(".swal2-html-container a[href*='resend-email-confirmation']"))
            .ToHaveCountAsync(1);

        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        await Assertions.Expect(DossierPages.SignedAgreementLink(headEditor, _authorIds[_emailMatchAuthor.Names]))
            .ToHaveCountAsync(0);

        await ConfirmEmailAsync(_emailMatchUser);
        await page.GotoAsync(AgreementUrl(_emailMatchAuthor));
        var clauses = await ReadClausesAsync(page, "en");
        await SubmitAgreementAsync(page);

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("success"));

        await AssertSignedPdfAsync(_emailMatchUser, _emailMatchAuthor, "en", clauses);
    }

    /// <summary>
    /// Step 6. A user with the same names and email as the author signs the agreement in Bulgarian.
    /// They must be sent home with a success message, the dossier page must show the signed agreement,
    /// the stored PDF must be the Bulgarian text they read, and the author must get a confirmation in Bulgarian.
    /// A replay must not replace the first PDF.
    /// </summary>
    [Test, Order(6)]
    public async Task FullMatch_Signs_AndReceivesConfirmation_WithoutReplacement()
    {
        var page = _fullMatchUser.Page;
        await page.GotoAsync(AgreementUrl(_fullMatchAuthor));
        var clauses = await ReadClausesAsync(page, "bg");
        var token = await GetAntiforgeryTokenAsync(page);

        var signedAt = DateTimeOffset.UtcNow;
        await SubmitAgreementAsync(page);

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("success"));

        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        var agreementLink = DossierPages.SignedAgreementLink(headEditor, _authorIds[_fullMatchAuthor.Names]);
        await Assertions.Expect(agreementLink)
            .ToHaveCountAsync(1);
        var originalHref = await agreementLink.GetAttributeAsync("href");
        var agreementUrl = new Uri(BaseUri, originalHref!).ToString();
        var originalDownload = await headEditor.APIRequest.GetAsync(agreementUrl);
        Assert.That(originalDownload.Status, Is.EqualTo(200));
        var originalPdf = await originalDownload.BodyAsync();
        await AssertSignedPdfAsync(_fullMatchUser, _fullMatchAuthor, "bg", clauses);

        await PostAgreementAsync(page, _authorIds[_fullMatchAuthor.Names], token);
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));

        var currentDownload = await headEditor.APIRequest.GetAsync(agreementUrl);
        Assert.That(currentDownload.Status, Is.EqualTo(200));
        Assert.That(await currentDownload.BodyAsync(), Is.EqualTo(originalPdf));

        // signing sends the link to the signed agreement back to the author
        using var emailVerifier = new EmailVerifier(Config);
        var confirmation = await emailVerifier.WaitForMessageAsync(LastWord(_fullMatchAuthor.LastName), signedAt);
        Assert.That(confirmation.Subject, Is.EqualTo(SiteText.EmailSubject("Email_AgreementReceived_Subject", "bg")));
    }

    /// <summary>
    /// Step 7. A user with the same names as the author but a different email opens the agreement link.
    /// They must be sent home with a warning and never see the form: names alone are not enough proof.
    /// </summary>
    [Test, Order(7)]
    public async Task NamesOnlyMatch_IsRedirectedWithWarning()
    {
        var page = _namesMatchUser.Page;
        await page.GotoAsync(AgreementUrl(_namesMatchAuthor));

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));
        await Assertions.Expect(page.Locator("#agreement-form")).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Step 8. A user who matches no author at all opens someone else's agreement link.
    /// They must be sent home with a warning.
    /// </summary>
    [Test, Order(8)]
    public async Task NoMatch_IsRedirectedWithWarning()
    {
        var page = _noMatchUser.Page;
        await page.GotoAsync(AgreementUrl(_namesMatchAuthor));

        Assert.That(CurrentPath(page), Is.EqualTo("/"));
        Assert.That(await GetSwalIconAsync(page), Is.EqualTo("warning"));
    }

    /// <summary>
    /// Step 9. Who may download the signed agreement: the author who signed it may (and gets a PDF),
    /// another ordinary user and an editor not assigned to the dossier get the 403 page,
    /// and a head editor may download it from the dossier page.
    /// </summary>
    [Test, Order(9)]
    public async Task SignedAgreement_DownloadRights()
    {
        var url = AgreementUrl(_fullMatchAuthor);

        // the author linked to the signing user sees the signed document
        var own = await _fullMatchUser.Page.APIRequest.GetAsync(url);
        Assert.That(own.Status, Is.EqualTo(200));
        Assert.That(own.Headers["content-type"], Does.Contain("pdf"));

        // another plain user and an editor who is not assigned are refused
        var other = await _noMatchUser.Page.APIRequest.GetAsync(url);
        Assert.That(new Uri(other.Url).AbsolutePath, Is.EqualTo("/home/error/403").IgnoreCase);

        var editor = await OpenAsAsync(TestRole.Editor);
        var editorResponse = await editor.APIRequest.GetAsync(url);
        Assert.That(new Uri(editorResponse.Url).AbsolutePath, Is.EqualTo("/home/error/403").IgnoreCase);

        // a head editor downloads it from the dossier details
        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        var href = await DossierPages.SignedAgreementLink(headEditor, _authorIds[_fullMatchAuthor.Names])
            .First.GetAttributeAsync("href");
        var download = await headEditor.APIRequest.GetAsync(new Uri(BaseUri, href).ToString());
        Assert.That(download.Status, Is.EqualTo(200));
    }

    /// <summary>
    /// Step 10. On the dossier edit page, the author who signed must be locked: their names cannot be changed
    /// and their Remove button is disabled, so a signed agreement cannot end up on a different person.
    /// </summary>
    [Test, Order(10)]
    public async Task SignedAuthor_IsLockedOnEditForm()
    {
        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.EditUrl(_dossierId));

        var authors = new AuthorsEditor(headEditor);
        var index = await authors.IndexOfAsync(_fullMatchAuthor.Names);
        var rows = await authors.ReadAsync();

        Assert.That(rows[index].ReadOnly, Is.True, "A signed author's names should be read only.");
        await Assertions.Expect(authors.Cards.Nth(index).Locator(".remove-author")).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bdisabled\b"));
    }

    /// <summary>
    /// Step 11. A head editor deletes the signed agreement. It must disappear from the dossier page,
    /// and the author must be able to open the form and sign again, this time in English. Meanwhile they switch
    /// the site to Bulgarian in another tab: the PDF must still be the English text of the page they signed.
    /// Two overlapping submissions of that page must sign the agreement only once.
    /// </summary>
    [Test, Order(11)]
    public async Task HeadEditor_DeletesAgreement_OverlappingSubmissionsSignOnce()
    {
        var headEditor = await OpenAsAsync(TestRole.HeadEditor);
        await headEditor.GotoAsync(_dossiers.EditUrl(_dossierId));

        var authors = new AuthorsEditor(headEditor);
        var index = await authors.IndexOfAsync(_fullMatchAuthor.Names);
        await authors.ExpandAsync();
        await authors.Cards.Nth(index).Locator(".delete-agreement-button").ClickAsync();
        await ConfirmSwalAlert(headEditor);
        await headEditor.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        await Assertions.Expect(DossierPages.SignedAgreementLink(headEditor, _authorIds[_fullMatchAuthor.Names]))
            .ToHaveCountAsync(0);

        // the author gets the form again and can sign once more
        var page = _fullMatchUser.Page;
        await SetPageCulture(page, "en");
        await page.GotoAsync(AgreementUrl(_fullMatchAuthor));
        await Assertions.Expect(page.Locator("#agreement-form")).ToHaveCountAsync(1);
        var clauses = await ReadClausesAsync(page, "en");
        var token = await GetAntiforgeryTokenAsync(page);

        var otherTab = await page.Context.NewPageAsync();
        await SetPageCulture(otherTab, "bg");

        var storageState = await page.Context.StorageStateAsync();
        var first = await (await NewContextAsync(storageState)).NewPageAsync();
        var second = await (await NewContextAsync(storageState)).NewPageAsync();

        await Task.WhenAll(
            PostAgreementAsync(first, _authorIds[_fullMatchAuthor.Names], token, "en"),
            PostAgreementAsync(second, _authorIds[_fullMatchAuthor.Names], token, "en"));

        var alerts = await Task.WhenAll(GetSwalIconAsync(first), GetSwalIconAsync(second));
        Assert.That(alerts, Is.EquivalentTo(new[] { "success", "warning" }));

        await headEditor.GotoAsync(_dossiers.DetailsUrl(_dossierId));
        var agreement = DossierPages.SignedAgreementLink(headEditor, _authorIds[_fullMatchAuthor.Names]);
        await Assertions.Expect(agreement).ToHaveCountAsync(1);

        await AssertSignedPdfAsync(_fullMatchUser, _fullMatchAuthor, "en", clauses);
    }
}
