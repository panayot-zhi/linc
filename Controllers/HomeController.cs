using System.Diagnostics;
using System.Net;
using System.Net.Mime;
using linc.Data;
using linc.Utility;
using linc.Contracts;
using linc.Models.Enumerations;
using linc.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using linc.Models.ViewModels.Emails;
using linc.Models.ViewModels.Pdfs;
using System.Text;
using System.Text.Json;

namespace linc.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IContentService _contentService;

        public HomeController(
            ILogger<HomeController> logger,
            UserManager<ApplicationUser> userManager,
            ILocalizationService localizationService,
            IHttpContextAccessor httpContextAccessor,
            IContentService contentService)
        : base(localizationService)
        {
            _logger = logger;
            _contentService = contentService;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = await _contentService.GetIndexViewModel();
            return View(viewModel);
        }

        // NOTE: Edit mode is disabled, site texts live in the .resx files.
        // The StringResources lookup stays as a fallback for keys missing there.
        // To enable editing again, restore this action and the toggle link in _Layout.cshtml.
        // [SiteAuthorize(SiteRole.Editor)]
        // public IActionResult Edit()
        // {
        //     if (TempData.ContainsKey(SiteConstant.TempDataEditableKey))
        //     {
        //         TempData.Remove(SiteConstant.TempDataEditableKey);
        //     }
        //     else
        //     {
        //         TempData.Add(SiteConstant.TempDataEditableKey, SiteConstant.True);
        //     }
        //
        //     return RedirectToAction(nameof(Index));
        // }

        // NOTE: Procedure, Terms, Privacy and PublicationAgreement are not cached: the URL is the same for both languages,
        // so the server would send the language of the first visitor to everyone.
        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult Procedure()
        {
            var language = LocalizationService.GetCurrentLanguage();
            return View($"Procedure.{language}");
        }

        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult Terms()
        {
            var language = LocalizationService.GetCurrentLanguage();
            return View($"Terms.{language}");
        }

        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult Privacy()
        {
            var language = LocalizationService.GetCurrentLanguage();
            return View($"Privacy.{language}");
        }

        [HttpGet("publication-agreement")]
        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult PublicationAgreement()
        {
            var viewModel = new AgreementViewModel
            {
                Title = LocalizationService["PublicationAgreement_TitlePlaceholder"].Value,
                AuthorNames = LocalizationService["PublicationAgreement_AuthorPlaceholder"].Value,
                SiteLink = "https://linc.uni-plovdiv.bg"
            };

            return View(viewModel);
        }

        // NOTE: The old address of the file, it has been sent to authors.
        // The page it leads to is in the user's language.
        [HttpGet("docs/" + SiteConstant.PublicationAgreementFileName)]
        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult PublicationAgreementFile()
        {
            return RedirectToAction(nameof(PublicationAgreement));
        }

        // NOTE: The address in the printed QR code, it must not change.
        // It leads to the home page for now. The redirect is temporary and not cached,
        // so phones that have already scanned the code will follow a new target.
        [HttpGet("qr-code")]
        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult QrCode()
        {
            return RedirectToAction(nameof(Index));
        }

        [ResponseCache(CacheProfileName = SiteCacheProfile.Monthly, VaryByQueryKeys = new []{ "id", "data" })]
        public IActionResult Email(string id, string data)
        {
            var type = Type.GetType($"linc.Models.ViewModels.Emails.{id}");

            ArgumentNullException.ThrowIfNull(type);

            var base64EncodedBytes = Convert.FromBase64String(data);
            var jsonViewModel = Encoding.UTF8.GetString(base64EncodedBytes);
            var viewModel = JsonSerializer.Deserialize(jsonViewModel, type);

            if (viewModel is not BaseEmailViewModel baseViewModel)
            {
                throw new NotSupportedException("Message could not be read.");
            }

            baseViewModel.Preview = "#";
            baseViewModel.IsPreviewing = true;

            return View($"~/Views/Shared/Emails/{id}.{baseViewModel.Language}.cshtml", viewModel);
        }
        
        [HttpPost]
        [SiteAuthorize(SiteRole.Editor)]
        public async Task<IActionResult> SetStringResource([FromBody][Bind("Key,Value,EditedById")] ApplicationStringResource stringResource)
        {
            var userId = _userManager.GetUserId(User);

            if (!ModelState.IsValid)
            {
                var modelStateErrors = ModelState
                    .Where(modelState => modelState.Value?.Errors.Count > 0)
                    .Select(modelState => 
                        modelState.Key + ": " + string.Join(",", modelState.Value.Errors.Select(error => error.ErrorMessage)))
                    .ToList();

                _logger.LogError("Request from {UserId} contained invalid information: {@ModelStateErrors}",
                    userId, modelStateErrors);

                return BadRequest();
            }

            await LocalizationService.SetStringResource(stringResource.Key, stringResource.Value, userId);

            AddAlertMessage(LocalizationService["SetStringResource_Success"],
                type: AlertMessageType.Success);

            return Ok();
        }

        [HttpPost]
        public IActionResult SetLanguage(string culture, string returnUrl = "/")
        {
            try
            {
                Response.SetCurrentLanguage(culture);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed changing language: {Messages}", 
                    ex.GatherInternals());

                var httpContext =  _httpContextAccessor.HttpContext;

                if (httpContext != null)
                {
                    var userAgent = HelperFunctions.GetUserAgent(httpContext);
                    var clientIp = HelperFunctions.GetIp(httpContext);
                    var user = httpContext.User;

                    _logger.LogWarning("UserID='{UserID}', with IP='{ClientIP}' and UserAgent={UserAgent} is being funny.",
                        user, clientIp, userAgent);
                }

                return BadRequest();
            }

            return LocalRedirect(returnUrl);
        }

        [ResponseCache(CacheProfileName = SiteCacheProfile.NoCache)]
        public IActionResult Error(string id)
        {
            var errorViewModel = GetErrorViewModel(id);

            if (Request.Headers.Accept.Contains(MediaTypeNames.Application.Json))
            {
                if ("401".Equals(id))
                {
                    if (User.Identity is { IsAuthenticated: false })
                    {
                        return Challenge();
                    }
                }

                if (int.TryParse(id, out var candidate))
                {
                    return StatusCode(candidate);
                }

                _logger.LogWarning("Processed an AJAX error with an unknown status code ({StatusCode}) for request ({RequestId}) bound for path {Path}. Returning 500: Internal Server Error",
                    errorViewModel.StatusCode, errorViewModel.RequestId, errorViewModel.Path);

                return StatusCode(500);
            }

            switch (id)
            {
                case "400":
                {
                    _logger.LogWarning("400 BadRequest ({RequestId}): {Path}",
                        errorViewModel.RequestId, errorViewModel.Path);

                    return View("BadRequest", errorViewModel);
                }
                case "401":
                {
                    if (User.Identity is { IsAuthenticated: true })
                    {
                        _logger.LogWarning("401 Unauthorized ({RequestId}): {Path}",
                            errorViewModel.RequestId, errorViewModel.Path);

                        return Unauthorized();
                    }

                    return Challenge();
                }
                case "403":
                {
                    _logger.LogWarning("403 Forbidden ({RequestId}): {Path}",
                        errorViewModel.RequestId, errorViewModel.Path);

                    return View("Forbidden", errorViewModel);
                }
                case "404":
                {
                    var path = errorViewModel.Path;

                    _logger.LogWarning("404 NotFound ({RequestId}): {Path}",
                        errorViewModel.RequestId, errorViewModel.Path);

                    // NOTE: List here any cases where
                    // we need response body brevity

                    if (path.EndsWith(".js.map"))
                    {
                        return StatusCode((int)HttpStatusCode.NotFound, path);
                    }

                    var acceptHeaders = Request.Headers["Accept"];
                    if (acceptHeaders.Any(header => header.Contains("image/*")))
                    {
                        return StatusCode((int)HttpStatusCode.NotFound, path);
                    }

                    return View("NotFound", errorViewModel);
                }
            }

            // NOTE: try to get some more exception details from the request

            var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();

            if (string.IsNullOrEmpty(id))
            {
                id = "500";
            }

            errorViewModel = GetErrorViewModel(id, exceptionHandlerPathFeature);

            _logger.LogError("500 InternalServerError ({RequestId}) at {Path}: {ErrorMessage}",
                errorViewModel.RequestId, errorViewModel.Path, errorViewModel.Error);

            return View(errorViewModel);
        }

        protected ErrorViewModel GetErrorViewModel(string code, IExceptionHandlerPathFeature exceptionHandlerPathFeature = null)
        {
            var statusCodeReExecuteFeature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();

            var errorViewModel = new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                StatusCode = code
            };

            if (Activity.Current is { Id: { } })
            {
                errorViewModel.RequestId = Activity.Current.Id;
            }

            if (!string.IsNullOrEmpty(Request.Query["ReturnUrl"]))
            {
                errorViewModel.Path = Request.Query["ReturnUrl"];
            }

            if (statusCodeReExecuteFeature != null)
            {
                errorViewModel.Path = statusCodeReExecuteFeature.GetFullPath();
            }

            if (exceptionHandlerPathFeature != null)
            {
                var error = exceptionHandlerPathFeature.Error;
                errorViewModel.Path = exceptionHandlerPathFeature.Path;
                errorViewModel.Error = error.GatherInternals();
                errorViewModel.ShortMessage = error.Message;
                errorViewModel.StackTrace = error.StackTrace;
            } 
            

            return errorViewModel;
        }
    }
}