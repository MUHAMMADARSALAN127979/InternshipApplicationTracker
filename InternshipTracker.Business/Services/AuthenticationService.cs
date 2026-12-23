
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Business.Services;

public class AuthenticationService
{
    private readonly IUserRepository _userRepository;

    private const int PasswordIterations = 100000;
    private const int NotificationTokenLifetimeMinutes = 60;

    public AuthenticationService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User?> LoginAsync(
        string email,
        string password,
        UserRole selectedRole)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = await _userRepository.GetByEmailAsync(
            email.Trim());

        if (user == null || !user.IsActive)
            return null;

        if (user.Role != selectedRole)
            return null;

        if (!VerifyPassword(
            password,
            user.PasswordHash,
            user.PasswordSalt))
        {
            return null;
        }

        return user;
    }

    public static (string Hash, string Salt) HashPassword(
        string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException(
                "Password cannot be empty.",
                nameof(password));

        byte[] salt = RandomNumberGenerator.GetBytes(16);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordIterations,
            HashAlgorithmName.SHA256,
            32);

        return (
            Convert.ToBase64String(hash),
            Convert.ToBase64String(salt));
    }

    private static bool VerifyPassword(
        string password,
        string storedHash,
        string storedSalt)
    {
        try
        {
            byte[] salt = Convert.FromBase64String(storedSalt);
            byte[] expectedHash =
                Convert.FromBase64String(storedHash);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                PasswordIterations,
                HashAlgorithmName.SHA256,
                32);

            return CryptographicOperations.FixedTimeEquals(
                actualHash,
                expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // ============================================================
    // Notification authentication
    // ============================================================

    public static string CreateNotificationToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.Id <= 0)
            throw new ArgumentException(
                "Invalid user ID.",
                nameof(user));

        if (!user.IsActive)
            throw new InvalidOperationException(
                "Inactive users cannot receive notification tokens.");

        byte[] secret = GetNotificationSecret();

        var payload = new NotificationTokenPayload
        {
            UserId = user.Id,
            ExpiresAt = DateTimeOffset.UtcNow
                .AddMinutes(NotificationTokenLifetimeMinutes)
                .ToUnixTimeSeconds()
        };

        string payloadJson = JsonSerializer.Serialize(payload);

        string encodedPayload = Base64UrlEncode(
            Encoding.UTF8.GetBytes(payloadJson));

        byte[] signature;

        using (var hmac = new HMACSHA256(secret))
        {
            signature = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(encodedPayload));
        }

        string encodedSignature = Base64UrlEncode(signature);

        return $"{encodedPayload}.{encodedSignature}";
    }

    private static byte[] GetNotificationSecret()
    {
        string? secret =
            Environment.GetEnvironmentVariable(
                "INTERNSHIP_NOTIFICATION_SECRET");

        if (string.IsNullOrWhiteSpace(secret) ||
            Encoding.UTF8.GetByteCount(secret) < 32)
        {
            throw new InvalidOperationException(
                "Set INTERNSHIP_NOTIFICATION_SECRET to a secret " +
                "containing at least 32 bytes.");
        }

        return Encoding.UTF8.GetBytes(secret);
    }

    private static string Base64UrlEncode(byte[] data)
    {
        return Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed class NotificationTokenPayload
    {
        public int UserId { get; set; }

        public long ExpiresAt { get; set; }
    }
}
