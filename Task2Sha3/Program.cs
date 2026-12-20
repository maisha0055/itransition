using System.Numerics;
using System.Text;
using Task2Sha3;

const string RegisteredEmail = "jannatulbushramaisha713@gmail.com";
const int ExpectedFileCount = 256;

// Resolve workspace root (works whether run via `dotnet run` inside Task2Sha3 or from workspace root)
string workspaceRoot = Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "task2"))
    ? Directory.GetCurrentDirectory()
    : Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), ".."));

string inputDir = Path.Combine(workspaceRoot, "task2");
string resultPath = Path.Combine(workspaceRoot, "task2-result.txt");

// Self-test 1: NIST FIPS 202 SHA3-256("") vector
string emptyHash = ToLowerHex(Sha3_256.ComputeHash(Array.Empty<byte>()));
const string expectedEmptyHash = "a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a";
if (emptyHash != expectedEmptyHash)
{
    throw new InvalidOperationException($"SHA3-256 self-test failed! Got {emptyHash}, expected {expectedEmptyHash}");
}

// Self-test 2: Sorting key example from task description
const string exampleHash = "63a6ba9e5de66b11ad6c6d3d1b39a5456f65f918fde6250565e365d89a5196c6";
const string expectedExampleKey = "71365623100112242680609229940949951316513259520000000000";
BigInteger exampleKey = CalculateSortingKey(exampleHash);
if (exampleKey.ToString() != expectedExampleKey)
{
    throw new InvalidOperationException($"Sorting key self-test failed! Got {exampleKey}, expected {expectedExampleKey}");
}

// Verify input directory and exact file count
if (!Directory.Exists(inputDir))
{
    throw new DirectoryNotFoundException($"Input directory not found: {inputDir}");
}

string[] files = Directory.GetFiles(inputDir)
    .Where(f => !Path.GetFileName(f).StartsWith('.')) // ignore hidden OS files like .DS_Store
    .OrderBy(f => f, StringComparer.Ordinal)
    .ToArray();

Console.WriteLine($"[Validation] Input directory: {inputDir}");
Console.WriteLine($"[Validation] Files found: {files.Length}");

if (files.Length != ExpectedFileCount)
{
    throw new InvalidOperationException($"Expected exactly {ExpectedFileCount} files, but found {files.Length}.");
}

// Step 1 & 2 & 3: Hash each binary file independently with SHA3-256, format as 64 lowercase hex, compute BigInteger key
var items = new List<(string FileName, string Hash, BigInteger SortKey)>(files.Length);

foreach (string filePath in files)
{
    byte[] rawBytes = File.ReadAllBytes(filePath);
    byte[] hashBytes = Sha3_256.ComputeHash(rawBytes);
    string hexHash = ToLowerHex(hashBytes);

    if (hexHash.Length != 64)
    {
        throw new InvalidOperationException($"Hash length for {filePath} was {hexHash.Length}, expected 64.");
    }

    BigInteger sortKey = CalculateSortingKey(hexHash);
    items.Add((Path.GetFileName(filePath), hexHash, sortKey));
}

Console.WriteLine($"[Validation] Individual SHA3-256 hashes computed: {items.Count}");
Console.WriteLine($"[Validation] All hashes are 64 lowercase hex chars: {items.All(i => i.Hash.Length == 64 && i.Hash.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))}");

// Step 4: Sort ascending by BigInteger sorting key
var sorted = items.OrderBy(i => i.SortKey).ToList();
Console.WriteLine($"[Validation] Min sorting key: {sorted[0].SortKey}");
Console.WriteLine($"[Validation] Max sorting key: {sorted[^1].SortKey}");

// Step 5: Concatenate sorted hashes with NO separators
string concatenatedHashes = string.Concat(sorted.Select(i => i.Hash));
Console.WriteLine($"[Validation] Concatenated hash string length: {concatenatedHashes.Length} (expected {ExpectedFileCount * 64})");

// Step 6: Append lowercase registered email
string emailLower = RegisteredEmail.ToLowerInvariant();
string combined = concatenatedHashes + emailLower;
Console.WriteLine($"[Validation] Appended lowercase email: {emailLower}");
Console.WriteLine($"[Validation] Combined string length: {combined.Length}");

// Step 7: Calculate final SHA3-256 hash
byte[] finalInputBytes = Encoding.UTF8.GetBytes(combined);
string finalHash = ToLowerHex(Sha3_256.ComputeHash(finalInputBytes));

// Save final hash to task2-result.txt
File.WriteAllText(resultPath, finalHash + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

Console.WriteLine($"[Validation] Final hash saved to: {resultPath}");
Console.WriteLine($"[Result] {finalHash}");

static string ToLowerHex(byte[] bytes) =>
    Convert.ToHexString(bytes).ToLowerInvariant();

static BigInteger CalculateSortingKey(string hexHash)
{
    BigInteger product = BigInteger.One;
    foreach (char c in hexHash)
    {
        int digitValue = c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            _ => throw new ArgumentException($"Invalid lowercase hex character: '{c}'")
        };
        product *= (digitValue + 1);
    }
    return product;
}
