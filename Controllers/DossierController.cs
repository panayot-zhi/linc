using DinkToPdf;
using DinkToPdf.Contracts;
using iTextSharp.text.pdf;
using linc.Contracts;
using linc.Data;
using linc.Models.ConfigModels;
using linc.Models.Enumerations;
using linc.Models.ViewModels.Dossier;
using linc.Models.ViewModels.Pdfs;
using linc.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Mime;

namespace linc.Controllers
{
    public class DossierController : BaseController
    {
        private readonly ApplicationConfig _config;
        private readonly IDossierService _dossierService;
        private readonly ILogger<DossierController> _logger;
        private readonly IRazorViewToStringRenderer _viewRenderer;
        private readonly IUserStore<ApplicationUser> _userService;
        private readonly IDocumentService _documentService;
        private readonly IConverter _converter;

        private const string AgreementPdfViewName = "/Views/Shared/Pdfs/Agreement.cshtml";

        public DossierController(
            ILogger<DossierController> logger,
            IOptions<ApplicationConfig> configOptions,
            ILocalizationService localizationService,
            IUserStore<ApplicationUser> userService,
            IRazorViewToStringRenderer viewRenderer,
            IDocumentService documentService,
            IDossierService dossierService,
            IConverter converter)
            : base(localizationService)
        {
            _logger = logger;
            _converter = converter;
            _documentService = documentService;
            _config = configOptions.Value;
            _dossierService = dossierService;
            _viewRenderer = viewRenderer;
            _userService = userService;
        }

        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> Index(int? page, string sort, string order)
        {
            Enum.TryParse(order, ignoreCase: true, result: out SiteSortOrder sortOrder);
            var viewModel = await _dossierService.GetDossiersPagedAsync(page, sort, sortOrder);
            return View(viewModel);
        }

        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id is null)
            {
                return NotFound();
            }

            var viewModel = await _dossierService.GetDossierDetailsViewModelAsync(id.Value);
            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        [SiteAuthorize(SiteRole.HeadEditor)]
        public IActionResult Create()
        {
            var vModel = new DossierCreateViewModel
            {
                Languages = GetLanguages(),
                LanguageId = LocalizationService.GetCurrentLanguageId()
            };

            return View(vModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SiteAuthorize(SiteRole.HeadEditor)]
        public async Task<IActionResult> Create(DossierCreateViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                viewModel.Languages = GetLanguages(viewModel.LanguageId);

                return View(viewModel);
            }

            await _dossierService.CreateDossierAsync(viewModel);
            return RedirectToAction(nameof(Index));

        }

        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var viewModel = await _dossierService.GetDossierEditViewModelAsync(id.Value);
            if (viewModel == null)
            {
                return NotFound();
            }

            if (User.IsAtLeast(SiteRole.HeadEditor))
            {
                return View(viewModel);
            }

            // check permissions
            var currentUserId = User.GetUserId();
            if (viewModel.AssigneeId != currentUserId)
            {
                return Forbid();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> Edit(DossierEditViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                // sadly we have to repopulate the whole model if something fails
                viewModel = await _dossierService.GetDossierEditViewModelAsync(viewModel.Id);
                return View(viewModel);
            }

            await _dossierService.UpdateDossierAsync(viewModel);

            return RedirectToAction(nameof(Details), new { id = viewModel.Id });
        }

        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> UpdateAssignee(int? id)
        {
            if (id is null)
            {
                return NotFound();
            }

            await _dossierService.UpdateAssigneeAsync(id.Value, User.GetUserId());
            return RedirectToAction(nameof(Details), new { id });
        }

        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> UpdateStatus(int? id, ApplicationDossierStatus status)
        {
            if (id is null)
            {
                return NotFound();
            }

            await _dossierService.UpdateStatusAsync(id.Value, status);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet("dossier/{id:int}/agreement")]
        [SiteAuthorize]
        public async Task<IActionResult> Agreement(int id, int aid)
        {
            var dossier = await _dossierService.GetDossierAsync(id);
            if (dossier == null)
            {
                _logger.LogWarning(
                    "An attempt was made to sign agreement document for a dossier that does not exist: '{DossierId}'",
                    id);

                return NotFound("Dossier was not found.");
            }

            var currentUserId = User.GetUserId();
            var currentUser = await _userService.FindByIdAsync(currentUserId, 
                CancellationToken.None);

            ArgumentNullException.ThrowIfNull(currentUser);

            var author = dossier.Authors.FirstOrDefault(x => x.Id == aid);
            if (author is null)
            {
                _logger.LogWarning(
                    "An attempt was made to sign agreement document with an unknown authorId: (dossierId: {DossierId}, authorId: {AuthorId})",
                    id, aid);

                return NotFound("Author was not found.");
            }

            if (author.AgreementId.HasValue)
            {
                // allow preview of the document for:

                if (author.UserId == currentUserId)
                {
                    // - the original author
                    // if this is the user's agreement, let him view it
                    var document = await GetDocumentFile(author.AgreementId.Value);
                    if (document is null)
                    {
                        return NotFound();
                    }

                    return document;
                }

                if (dossier.AssignedToId == currentUserId)
                {
                    // - the editor that the dossier is assigned to
                    // if this dossier is assigned to this editor - let him download
                    var document = await GetDocumentFile(author.AgreementId.Value);
                    if (document is null)
                    {
                        return NotFound();
                    }

                    return document;
                }

                if (User.IsAtLeast(SiteRole.HeadEditor))
                {
                    // - the head editor and the system administrator
                    // should always be able to download the agreement
                    var document = await GetDocumentFile(author.AgreementId.Value);
                    if (document is null)
                    {
                        return NotFound();
                    }

                    return document;
                }

                // otherwise - forbid interaction
                return Forbid();
            }

            if (!CanSignAgreement(author, currentUser))
            {
                return Redirect("/");
            }

            var viewModel = new AgreementViewModel
            {
                AuthorId = author.Id,

                DossierId = dossier.Id,
                AuthorNames = author.Names,
                SignerNames = currentUser.Names,
                Title = dossier.Title,
                CurrentDate = DateTime.Now.ToString("dd.MM.yyyy"),
                SiteLink = _config.ServerUrl
            };

            // NOTE: The page is in the user's language, the signed PDF is in the language of the page
            return View(viewModel);
        }

        [HttpPost("dossier/{id:int}/agreement")]
        [ValidateAntiForgeryToken]
        [SiteAuthorize]
        public async Task<IActionResult> SaveAgreement(int id,
            [Bind("agreement")] string agreement,
            [Bind("aid")] int aid,
            [Bind("language")] string language)
        {
            // NOTE: The signed PDF must hold the text the author has read. The language comes from that page,
            // because the language cookie could have been changed in another tab since it was opened.
            if (SiteConstant.SupportedCultures.ContainsValue(language))
            {
                CultureInfo.CurrentCulture = new CultureInfo(language);
                CultureInfo.CurrentUICulture = new CultureInfo(language);
            }

            if (string.IsNullOrEmpty(agreement))
            {
                AddAlertMessage(LocalizationService["Agreement_NotAccepted_Warning"], 
                    type: AlertMessageType.Warning);

                return RedirectToAction(nameof(Agreement), new { id, aid });
            }

            var dossier = await _dossierService.GetDossierAsync(id);
            if (dossier == null)
            {
                _logger.LogWarning(
                    "An attempt was made to sign agreement document for a dossier that does not exist: {DossierId}",
                    id);

                return NotFound("Dossier was not found.");
            }

            var author = dossier.Authors.FirstOrDefault(x => x.Id == aid);
            if (author is null)
            {
                _logger.LogWarning(
                    "An attempt was made to sign agreement document with an unknown authorId: (dossierId: {DossierId}, authorId: {AuthorId})",
                    id, aid);

                return NotFound("Author was not found.");
            }

            var currentUserId = User.GetUserId();
            var currentUser = await _userService.FindByIdAsync(currentUserId,
                CancellationToken.None);

            ArgumentNullException.ThrowIfNull(currentUser);

            if (author.AgreementId.HasValue)
            {
                _logger.LogWarning(
                    "An attempt was made to replace an existing publication agreement: (dossierId: {DossierId}, authorId: {AuthorId})",
                    id, aid);

                AddAlertMessage(LocalizationService["Agreement_AlreadySigned_Warning"],
                    type: AlertMessageType.Warning);

                return Redirect("/");
            }

            if (!CanSignAgreement(author, currentUser))
            {
                return Redirect("/");
            }

            var viewModel = new AgreementViewModel
            {
                AuthorId = author.Id,

                DossierId = dossier.Id,
                AuthorNames = author.Names,
                SignerNames = currentUser.Names,
                Title = dossier.Title,
                CurrentDate = DateTime.Now.ToString("dd.MM.yyyy"),
                SiteLink = _config.ServerUrl,

                Layout = "/Views/Shared/Pdfs/_LayoutPdf.cshtml"
            };

            var htmlContent = await _viewRenderer.RenderViewToStringAsync(AgreementPdfViewName, viewModel);

            var pdfFile = GeneratePdfFile(htmlContent, LocalizationService["ContactSection_PublicationAgreement_Title"].Value);
            var stampedPdfFile = StampPdf(pdfFile, viewModel.SignerNames);

            //return File(stampedPdfFile, MediaTypeNames.Application.Pdf, fileDownloadName: "test.pdf");

            var agreementDocumentDescriptor = new ApplicationDocumentDescriptor
            {
                FileName = $"generated_publication_agreement_{author.Id}.pdf",
                Type = ApplicationDocumentType.Agreement,
                ContentType = MediaTypeNames.Application.Pdf,
                Content = stampedPdfFile
            };

            if (!await _dossierService.SaveAgreementAsync(dossier, author, agreementDocumentDescriptor,
                    signedById: currentUserId, onlyIfUnsigned: true))
            {
                _logger.LogWarning(
                    "An attempt was made to replace an existing publication agreement: (dossierId: {DossierId}, authorId: {AuthorId})",
                    id, aid);

                AddAlertMessage(LocalizationService["Agreement_AlreadySigned_Warning"],
                    type: AlertMessageType.Warning);

                return Redirect("/");
            }

            AddAlertMessage(LocalizationService["PublicationAgreement_SuccessMessage"], 
                type: AlertMessageType.Success);

            return Redirect("/");
        }

        private bool CanSignAgreement(ApplicationAuthor author, ApplicationUser currentUser)
        {
            // The profile email must be confirmed before the author can sign.
            if (!currentUser.EmailConfirmed)
            {
                _logger.LogWarning(
                    "A publication agreement was requested by a user with an unconfirmed email: {UserId}",
                    currentUser.Id);

                AddAlertMessage(LocalizationService["Agreement_EmailConfirmationRequired_Warning"],
                    type: AlertMessageType.Warning);

                return false;
            }

            // If the email does not match, deny the agreement and log a warning,
            // whether the user's names match the dossier or not.
            if (!string.Equals(author.Email, currentUser.Email, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "A publication agreement was requested by a user with an email different from the one recorded in the dossier: {DossierEmail} != {UserEmail}",
                    author.Email, currentUser.Email);

                AddAlertMessage(LocalizationService["Agreement_DifferentUser_Warning"],
                    type: AlertMessageType.Warning);

                return false;
            }

            // If the email matches but the names do not, allow the agreement and log information.
            if (!currentUser.Profiles.Any(x =>
                    string.Equals(x.Names, author.Names, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogInformation(
                    "A publication agreement was requested by a user with a matching email but different names: {DossierNames} != {CurrentUserNames}, {Email}",
                    author.Names, currentUser.Names, author.Email);
            }

            // Matching names and email also allow the agreement.
            return true;
        }

        [HttpPost("dossier/{id:int}/delete-agreement")]
        [ValidateAntiForgeryToken]
        [SiteAuthorize(SiteRole.HeadEditor)]
        public async Task<IActionResult> DeleteAgreement(int id, int aid)
        {
            var dossier = await _dossierService.GetDossierAsync(id);
            if (dossier == null)
            {
                return NotFound();
            }

            var author = dossier.Authors.FirstOrDefault(x => x.Id == aid);
            if (author is null)
            {
                return NotFound();
            }

            await _dossierService.DeleteAgreementAsync(dossier, author);

            return RedirectToAction("Edit", new { id = dossier.Id });
        }

        private async Task<PhysicalFileResult> GetDocumentFile(int documentId, bool download = false)
        {
            var document = await _documentService.GetDocumentAsync(documentId);
            if (document is null)
            {
                return null;
            }

            var path = _documentService.GetDocumentFilePath(document);
            if (path is null)
            {
                return null;
            }

            PhysicalFileResult result;

            // don't append FileDownloadName by default since we do not want to force
            // browsers to download the file, but instead attempt to display it

            if (download)
            {
                result = new PhysicalFileResult(path, MediaTypeNames.Application.Octet)
                {
                    FileDownloadName = document.OriginalFileName
                };
            }
            else
            {
                result = new PhysicalFileResult(path, document.MimeType);
            }

            _logger.LogInformation("Sending document file {Path} with MimeType of {MimeType} and type {DocumentType} for download: {Download}",
                path, document.MimeType, document.DocumentType.ToString(), download);

            return result;
        }

        private byte[] GeneratePdfFile(string htmlContent, string title)
        {
            var globalSettings = new GlobalSettings
            {
                PaperSize = PaperKind.A4,
                ColorMode = ColorMode.Color,
                Orientation = Orientation.Portrait,
                DocumentTitle = title
            };

            var objectSettings = new ObjectSettings
            {
                PagesCount = true,
                HtmlContent = htmlContent,
                WebSettings = { DefaultEncoding = "utf-8" }
            };

            var pdfDocument = new HtmlToPdfDocument()
            {
                GlobalSettings = globalSettings,
                Objects = { objectSettings }
            };

            var pdfFile = _converter.Convert(pdfDocument);

            return pdfFile;
        }

        private byte[] StampPdf(byte[] pdfContent, string signerNames)
        {
            using (var reader = new PdfReader(pdfContent))
            using (var stream = new MemoryStream())
            {
                using (var stamper = new PdfStamper(reader, stream))
                {
                    var info = reader.Info;
                    info["Author"] = $"{SiteConstant.AdministratorEmail}";
                    info["Creator"] = _config.ServerUrl;
                    info["Subject"] = signerNames;
                    stamper.MoreInfo = info;
                }

                return stream.ToArray();
            }
        }

        private List<SelectListItem> GetLanguages(int? languageId = null)
        {
            var currentLanguageId = LocalizationService.GetCurrentLanguageId();
            var list = SiteConstant.SupportedCultures.Select(supportedCulture =>
                    new SelectListItem(
                        supportedCulture.Value,
                        supportedCulture.Key.ToString(),
                        languageId.HasValue ? supportedCulture.Key == languageId :
                            supportedCulture.Key == currentLanguageId))
                .ToList();

            return list;
        }
    }
}
