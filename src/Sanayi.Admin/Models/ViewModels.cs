namespace Sanayi.Admin.Models;

public class LoginViewModel
{
    public string? Email { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Error { get; set; }
}

public class DashboardViewModel
{
    public AdminDashboardDto? Data { get; set; }
    public int? ReportsTotal { get; set; }
    public string? LoadError { get; set; }
}

public class QueueViewModel
{
    public AdminQueuePage Page { get; set; } = new();
    public string Status { get; set; } = "UnderReview";
    public string? Q { get; set; }
    public int PageNumber { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public string? LoadError { get; set; }
}

public class CorrectionDocForm
{
    public Guid Id { get; set; }
    public bool Selected { get; set; }
    public string? Note { get; set; }
}

public class CorrectionForm
{
    public string? Note { get; set; }
    public List<CorrectionDocForm> Docs { get; set; } = new();
}

public class WorkerFileViewModel
{
    public AdminWorkerFileDto File { get; set; } = new();
}

public class CategoryForm
{
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? IconName { get; set; }
}

public class CategoriesViewModel
{
    public List<AdminCategoryDto> Items { get; set; } = new();
    public CategoryForm NewForm { get; set; } = new();
    public string? LoadError { get; set; }

    // Icons the API accepts for NEW categories (base categories keep their fixed icon).
    public static readonly string[] Icons =
    {
        "build", "handyman", "construction", "pest_control",
        "roofing", "window", "local_shipping", "yard"
    };
}

public class ReportsViewModel
{
    public AdminReportPage Page { get; set; } = new();
    public int PageNumber { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public string? LoadError { get; set; }
}

public sealed record PagerModel(int Page, int TotalPages, Func<int, string?> UrlFor);

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
