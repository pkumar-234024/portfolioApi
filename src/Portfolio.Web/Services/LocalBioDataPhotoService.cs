using Portfolio.UseCases.BioData;

namespace Portfolio.Web.Services;

public sealed class LocalBioDataPhotoService(IWebHostEnvironment env) : IBioDataPhotoService
{
  public const long MaxBytes = 5 * 1024 * 1024; // 5 MB
  public const string RequestPathPrefix = "/images";

  private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
  {
    ".jpg", ".jpeg", ".png", ".webp"
  };

  private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
  {
    "image/jpeg", "image/png", "image/webp"
  };

  public static string GetImagesRootPath(IWebHostEnvironment env)
    => Path.Combine(env.ContentRootPath, "www", "images");

  public async Task<string> SaveImageAsync(
    Stream content,
    string fileName,
    string contentType,
    long length,
    int userId,
    string gender,
    string slot,
    CancellationToken cancellationToken = default)
  {
    if (length <= 0 || length > MaxBytes)
    {
      throw new InvalidOperationException("Image must be between 1 byte and 5 MB.");
    }

    var ext = Path.GetExtension(fileName);
    if (!AllowedExtensions.Contains(ext) || !AllowedMimeTypes.Contains(contentType))
    {
      throw new InvalidOperationException("Only JPG, PNG, and WEBP images are allowed.");
    }

    var header = new byte[12];
    var bytesRead = await content.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
    if (!HasValidImageSignature(ext, header, bytesRead))
    {
      throw new InvalidOperationException("The uploaded file content does not match a valid JPG, PNG, or WEBP image.");
    }

    var imagesRoot = GetImagesRootPath(env);
    var userFolder = Path.Combine(imagesRoot, userId.ToString());
    Directory.CreateDirectory(userFolder);

    var safeFileName = $"{gender}_{slot}_{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
    var fullPath = Path.Combine(userFolder, safeFileName);

    await using (var target = File.Create(fullPath))
    {
      await target.WriteAsync(header.AsMemory(0, bytesRead), cancellationToken);
      await content.CopyToAsync(target, cancellationToken);
    }

    return $"{RequestPathPrefix}/{userId}/{safeFileName}";
  }

  public Task DeleteIfExistsAsync(string? photoUrl, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(photoUrl) ||
        !photoUrl.StartsWith($"{RequestPathPrefix}/", StringComparison.OrdinalIgnoreCase))
    {
      return Task.CompletedTask;
    }

    var imagesRoot = Path.GetFullPath(GetImagesRootPath(env));
    var relative = photoUrl[(RequestPathPrefix.Length + 1)..].Replace('/', Path.DirectorySeparatorChar);
    var fullPath = Path.GetFullPath(Path.Combine(imagesRoot, relative));

    // Guard against path traversal outside www/images.
    if (fullPath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
        File.Exists(fullPath))
    {
      File.Delete(fullPath);
    }

    return Task.CompletedTask;
  }

  private static bool HasValidImageSignature(string ext, byte[] header, int bytesRead)
  {
    if (ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
        ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
    {
      return bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    }

    if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
    {
      return bytesRead >= 8 &&
             header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
             header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
    }

    if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
    {
      return bytesRead >= 12 &&
             header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
             header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';
    }

    return false;
  }
}
