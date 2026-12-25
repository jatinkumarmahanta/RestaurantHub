using System.ComponentModel.DataAnnotations;

namespace RestaurantHub.Application.DTOs;

public sealed class DishImageAttribute : ValidationAttribute
{
    public DishImageAttribute() : base("Use an HTTP(S) image link or a smaller JPEG photo.") { }

    public override bool IsValid(object? value)
    {
        if (value == null) return true;
        if (value is not string image) return false;
        const string prefix = "data:image/jpeg;base64,";
        if (!image.StartsWith(prefix, StringComparison.Ordinal))
            return image.Length <= 2048 && Uri.TryCreate(image, UriKind.Absolute, out var url)
                && url.Scheme is "https" or "http" && url.Host.Length > 0;
        if (image.Length > 700000) return false;
        var bytes = new byte[image.Length];
        return Convert.TryFromBase64Chars(image.AsSpan(prefix.Length), bytes, out var count)
            && count > 5 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255
            && bytes[count - 2] == 255 && bytes[count - 1] == 217;
    }
}
