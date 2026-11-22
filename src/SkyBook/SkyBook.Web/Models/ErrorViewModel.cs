namespace SkyBook.Web.Models;

/// <summary>
/// SB-20: what the friendly error / status page shows. Never contains exception details: those go to the log
/// (Serilog), and the passenger gets a reference (RequestId) that support can search for in the log.
/// </summary>
public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public int StatusCode { get; set; } = 500;

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public string Title => StatusCode switch
    {
        400 => "This form has expired",
        403 => "You don't have access to this page",
        404 => "Page not found",
        _ => "Something went wrong"
    };

    public string Message => StatusCode switch
    {
        400 => "The page was open for too long or was submitted twice. Go back, refresh the page and try again.",
        403 => "This page belongs to another type of account. If you think this is a mistake, sign in with the right account.",
        404 => "The page you're looking for doesn't exist, or it isn't yours to see.",
        _ => "We couldn't complete your request. Nothing was charged or changed twice; please try again in a moment."
    };

    public string Icon => StatusCode switch
    {
        400 => "bi-hourglass-bottom",
        403 => "bi-shield-lock",
        404 => "bi-signpost-split",
        _ => "bi-exclamation-octagon"
    };
}
