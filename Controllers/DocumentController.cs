using DocumentUploadApp.Data;
using DocumentUploadApp.Models.Domain;
using DocumentUploadApp.Models.ViewModels;
using DocumentUploadApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DocumentUploadApp.Controllers
{
    public class DocumentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<DocumentController> _logger;

        public DocumentController(
            ApplicationDbContext context,
            IEmailService emailService,
            IWebHostEnvironment environment,
            ILogger<DocumentController> logger)
        {
            _context = context;
            _emailService = emailService;
            _environment = environment;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Upload()
        {
            var recentSubmissions = await GetRecentSubmissionsAsync();

            return View(new UploadViewModel { RecentSubmissions = recentSubmissions });
        }

        [HttpPost]
        [Route("Document/UploadFile")]
        [RequestSizeLimit(104857600)]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Json(new { success = false, message = "No file selected." });

            var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsPath))
                Directory.CreateDirectory(uploadsPath);

            var storedFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsPath, storedFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var documentTitle = Path.GetFileNameWithoutExtension(file.FileName);

            return Json(new
            {
                success = true,
                documentTitle,
                originalFileName = file.FileName,
                storedFileName,
                contentType = file.ContentType,
                fileSize = file.Length
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(UploadViewModel model, string uploadedFilesJson)
        {
            var uploadedFiles = DeserializeUploadedFiles(uploadedFilesJson);
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (!ModelState.IsValid)
            {
                if (isAjax)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, errors });
                }
                model.UploadedDocuments = MapToUploadedDocumentInfos(uploadedFiles);
                model.RecentSubmissions = await GetRecentSubmissionsAsync();
                return View("Upload", model);
            }

            if (uploadedFiles == null || uploadedFiles.Count == 0)
            {
                if (isAjax)
                    return Json(new { success = false, errors = new[] { "Please upload at least one document." } });
                ModelState.AddModelError(string.Empty, "Please upload at least one document.");
                model.UploadedDocuments = new();
                model.RecentSubmissions = await GetRecentSubmissionsAsync();
                return View("Upload", model);
            }

            var transactionNumber = GenerateTransactionNumber();

            var submission = new UserSubmission
            {
                FullName = model.FullName,
                EmailAddress = model.EmailAddress,
                TransactionNumber = transactionNumber,
                SubmittedOn = DateTime.UtcNow
            };

            var filePaths = new List<string>();

            foreach (var fileData in uploadedFiles)
            {
                var document = new Document
                {
                    DocumentTitle = fileData.DocumentTitle,
                    OriginalFileName = fileData.OriginalFileName,
                    StoredFileName = fileData.StoredFileName,
                    ContentType = fileData.ContentType,
                    FileSize = fileData.FileSize,
                    UploadedOn = DateTime.UtcNow
                };
                submission.Documents.Add(document);

                var path = Path.Combine(_environment.WebRootPath, "uploads", fileData.StoredFileName);
                if (System.IO.File.Exists(path))
                    filePaths.Add(path);
            }

            _context.UserSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendDocumentsAsync(model.EmailAddress, model.FullName, transactionNumber, filePaths);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email sending failed but submission was saved.");
            }

            if (isAjax)
            {
                return Json(new
                {
                    success = true,
                    transactionNumber,
                    email = model.EmailAddress,
                    fullName = model.FullName
                });
            }

            var resultModel = new UploadViewModel
            {
                FullName = model.FullName,
                EmailAddress = model.EmailAddress,
                TransactionNumber = transactionNumber,
                SuccessMessage = $"Documents submitted successfully! Your Transaction Number is: {transactionNumber}",
                UploadedDocuments = MapToUploadedDocumentInfos(uploadedFiles),
                RecentSubmissions = await GetRecentSubmissionsAsync()
            };

            return View("Upload", resultModel);
        }

        [HttpGet]
        public IActionResult Retrieve()
        {
            return View(new RetrieveViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Retrieve(RetrieveViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var submission = await _context.UserSubmissions
                .Include(s => s.Documents)
                .FirstOrDefaultAsync(s =>
                    s.EmailAddress.ToLower() == model.EmailAddress.ToLower() &&
                    s.TransactionNumber == model.TransactionNumber);

            if (submission == null)
            {
                model.ErrorMessage = "No records found for the provided Email Address and Transaction Number combination.";
                model.HasResults = false;
                return View(model);
            }

            model.FullName = submission.FullName;
            model.SubmittedOn = submission.SubmittedOn;
            model.HasResults = true;
            model.ErrorMessage = null;
            model.Documents = submission.Documents.Select(d => new DocumentGridItem
            {
                Id = d.Id,
                DocumentTitle = d.DocumentTitle,
                OriginalFileName = d.OriginalFileName,
                FileSize = d.FileSize,
                UploadedOn = d.UploadedOn
            }).ToList();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ViewDocument(int id)
        {
            var document = await _context.Documents.FindAsync(id);
            if (document == null)
                return NotFound();

            var filePath = Path.Combine(_environment.WebRootPath, "uploads", document.StoredFileName);
            if (!System.IO.File.Exists(filePath))
                return NotFound("File not found on server.");

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, document.ContentType, document.OriginalFileName);
        }

        private List<UploadedFileData> DeserializeUploadedFiles(string? uploadedFilesJson)
        {
            if (string.IsNullOrWhiteSpace(uploadedFilesJson))
                return new List<UploadedFileData>();

            try
            {
                return JsonSerializer.Deserialize<List<UploadedFileData>>(uploadedFilesJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<UploadedFileData>();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Unable to parse uploaded files payload.");
                return new List<UploadedFileData>();
            }
        }

        private async Task<List<RecentSubmissionInfo>> GetRecentSubmissionsAsync()
        {
            return await _context.UserSubmissions
                .OrderByDescending(s => s.SubmittedOn)
                .Take(10)
                .Select(s => new RecentSubmissionInfo
                {
                    FullName = s.FullName,
                    TransactionNumber = s.TransactionNumber,
                    SubmittedOn = s.SubmittedOn,
                    DocumentCount = s.Documents.Count,
                    TotalSize = s.Documents.Sum(d => d.FileSize)
                })
                .ToListAsync();
        }

        private static List<UploadedDocumentInfo> MapToUploadedDocumentInfos(IEnumerable<UploadedFileData>? files)
        {
            return files?.Select(f => new UploadedDocumentInfo
            {
                DocumentTitle = f.DocumentTitle,
                OriginalFileName = f.OriginalFileName,
                StoredFileName = f.StoredFileName,
                ContentType = f.ContentType,
                FileSize = f.FileSize
            }).ToList() ?? new List<UploadedDocumentInfo>();
        }

        private static string GenerateTransactionNumber()
        {
            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
            var guidPart = Guid.NewGuid().ToString("N")[..8].ToUpper();
            return string.Concat("TXN-", datePart, "-", guidPart);
        }
    }

    public class UploadedFileData
    {
        public string DocumentTitle { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
    }
}
