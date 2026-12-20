using System.Globalization;
using System.Numerics;

var builder = WebApplication.CreateBuilder(args);

// Support PORT environment variable used by cloud hosting platforms (Render, Railway, Fly.io, etc.)
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

// Health check / root endpoint
app.MapGet("/", () => Results.Text("OK", "text/plain"));

// Required endpoint: registered email with non-alphanumeric characters replaced by '_'
// jannatulbushramaisha713@gmail.com -> jannatulbushramaisha713_gmail_com
app.MapGet("/jannatulbushramaisha713_gmail_com", (HttpRequest request) =>
{
    // Read raw query parameters; if missing or multiple values, treat as invalid
    string? rawX = request.Query["x"].Count == 1 ? request.Query["x"].ToString() : null;
    string? rawY = request.Query["y"].Count == 1 ? request.Query["y"].ToString() : null;

    if (!TryParseNaturalNumber(rawX, out BigInteger x) ||
        !TryParseNaturalNumber(rawY, out BigInteger y))
    {
        return Results.Text("NaN", "text/plain");
    }

    // Natural-number interpretation: positive integers {1, 2, 3, ...}.
    // Boundary case: 0 is not considered a natural number here, so it returns NaN.
    BigInteger gcd = ComputeGcd(x, y);
    BigInteger lcm = BigInteger.Abs(x * y) / gcd;

    return Results.Text(lcm.ToString(CultureInfo.InvariantCulture), "text/plain");
});

app.Run();

/// <summary>
/// Parses a natural number defined as a positive integer (>= 1) containing only ASCII digits.
/// Rejects empty strings, signs (+/-), decimals, spaces, letters, and 0.
/// Uses BigInteger so arbitrarily large inputs never overflow.
/// </summary>
static bool TryParseNaturalNumber(string? input, out BigInteger value)
{
    value = BigInteger.Zero;

    if (string.IsNullOrEmpty(input))
    {
        return false;
    }

    foreach (char c in input)
    {
        if (c < '0' || c > '9')
        {
            return false;
        }
    }

    if (!BigInteger.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out value))
    {
        return false;
    }

    return value > BigInteger.Zero;
}

/// <summary>
/// Calculates Greatest Common Divisor using the Euclidean algorithm.
/// </summary>
static BigInteger ComputeGcd(BigInteger a, BigInteger b)
{
    while (b != BigInteger.Zero)
    {
        (a, b) = (b, a % b);
    }
    return a;
}
