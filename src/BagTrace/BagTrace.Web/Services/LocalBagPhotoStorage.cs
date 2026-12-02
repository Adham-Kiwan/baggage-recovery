namespace BagTrace.Web.Services;

public class LocalBagPhotoStorage : IBagPhotoStorage
{
    public const long MaxPhotoBytes = 5 * 1024 * 1024;
    public const long MaxRequestBytes = 6 * 1024 * 1024;

    private static readonly byte[] PngHeader = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
    private static readonly byte[] PngEnd = [0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130];
    private static readonly byte[] JpegHeader = [255, 216, 255];
    private static readonly byte[] JpegEnd = [255, 217];
    private readonly string root;
    private readonly ILogger<LocalBagPhotoStorage> logger;

    public LocalBagPhotoStorage(IConfiguration configuration, IWebHostEnvironment environment, ILogger<LocalBagPhotoStorage> logger)
    {
        this.logger = logger;
        var path = configuration["Uploads:Path"];
        root = Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "uploads" : path, environment.ContentRootPath);
        var relative = Path.GetRelativePath(environment.WebRootPath, root);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar))
            throw new InvalidOperationException("Uploads:Path must be outside wwwroot.");
    }

    public async Task<string> SaveAsync(IFormFile photo, CancellationToken cancellationToken)
    {
        var image = await OpenUploadAsync(photo, cancellationToken);
        await using var source = image.Content;
        Directory.CreateDirectory(root);
        var fileName = Guid.NewGuid().ToString("N") + (image.ContentType == "image/png" ? ".png" : ".jpg");
        var path = Path.Combine(root, fileName);
        var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192, useAsync: true);
        try
        {
            await using (destination)
                await source.CopyToAsync(destination, cancellationToken);
        }
        catch
        {
            Delete(fileName);
            throw;
        }

        return fileName;
    }

    public async Task<BagPhoto> OpenUploadAsync(IFormFile photo, CancellationToken cancellationToken)
    {
        if (photo.Length == 0 || photo.Length > MaxPhotoBytes)
            throw new InvalidBagPhotoException("Choose a JPG or PNG photo up to 5 MB.");

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var (header, end, contentType) = extension switch
        {
            ".jpg" or ".jpeg" => (JpegHeader, JpegEnd, "image/jpeg"),
            ".png" => (PngHeader, PngEnd, "image/png"),
            _ => throw new InvalidBagPhotoException("Choose a JPG or PNG photo.")
        };

        var source = photo.OpenReadStream();
        try
        {
            if (!await HasImageBoundariesAsync(source, header, end, cancellationToken))
                throw new InvalidBagPhotoException("The photo content must match its JPG or PNG extension.");
            return new BagPhoto(source, contentType);
        }
        catch
        {
            await source.DisposeAsync();
            throw;
        }
    }

    public BagPhoto? Open(string fileName)
    {
        if (!IsStoredName(fileName))
            return null;

        try
        {
            var stream = new FileStream(Path.Combine(root, fileName), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, 8192, useAsync: true);
            return new BagPhoto(stream, fileName.EndsWith(".png", StringComparison.Ordinal) ? "image/png" : "image/jpeg");
        }
        catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void Delete(string fileName)
    {
        if (!IsStoredName(fileName))
            return;

        try
        {
            File.Delete(Path.Combine(root, fileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Could not remove bag photo {PhotoFileName}: {ErrorType}", fileName, ex.GetType().Name);
        }
    }

    private static bool IsStoredName(string name) => name.Length == 36
        && Guid.TryParseExact(name[..32], "N", out _)
        && name[32..] is ".png" or ".jpg";

    private static async Task<bool> HasImageBoundariesAsync(
        Stream stream, byte[] header, byte[] end, CancellationToken cancellationToken)
    {
        if (stream.Length <= header.Length + end.Length)
            return false;

        var actualHeader = new byte[header.Length];
        var actualEnd = new byte[end.Length];
        await stream.ReadExactlyAsync(actualHeader, cancellationToken);
        stream.Seek(-end.Length, SeekOrigin.End);
        await stream.ReadExactlyAsync(actualEnd, cancellationToken);
        stream.Position = 0;
        return actualHeader.AsSpan().SequenceEqual(header) && actualEnd.AsSpan().SequenceEqual(end);
    }
}
