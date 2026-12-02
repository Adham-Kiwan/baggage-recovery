namespace BagTrace.Web.Services;

public interface IBagPhotoStorage
{
    Task<string> SaveAsync(IFormFile photo, CancellationToken cancellationToken);
    Task<BagPhoto> OpenUploadAsync(IFormFile photo, CancellationToken cancellationToken);
    BagPhoto? Open(string fileName);
    void Delete(string fileName);
}

public record BagPhoto(Stream Content, string ContentType);

public class InvalidBagPhotoException(string message) : Exception(message);
