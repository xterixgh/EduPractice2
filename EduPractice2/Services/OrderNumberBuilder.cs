using System;
using System.Globalization;

namespace EduPractice2.Services;

public static class OrderNumberBuilder
{
    public static string Build(string? fullName, DateOnly orderDate, int existingOrdersSameCustomerSameDay)
    {
        var parts = (fullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lastName = parts.Length > 0 ? parts[0] : "";
        var firstName = parts.Length > 1 ? parts[1] : "";

        var f = lastName.Length > 0 ? lastName[..1].ToUpperInvariant() : "_";
        var i = firstName.Length > 0 ? firstName[..1].ToUpperInvariant() : "_";

        var seq = existingOrdersSameCustomerSameDay + 1;
        if (seq > 99) seq = 1;

        return f + i + orderDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + seq.ToString("00", CultureInfo.InvariantCulture);
    }
}
