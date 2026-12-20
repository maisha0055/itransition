using System.Buffers.Binary;

namespace Task2Sha3;

/// <summary>
/// Pure C# implementation of NIST FIPS 202 SHA3-256.
/// Uses the standard SHA-3 domain separation suffix (0x06), not Keccak's (0x01).
/// </summary>
public static class Sha3_256
{
    private const int RateBytes = 136; // (1600 - 2 * 256) / 8 = 136 bytes
    private const int HashSizeBytes = 32; // 256 bits = 32 bytes

    private static readonly ulong[] RoundConstants =
    {
        0x0000000000000001UL, 0x0000000000008082UL, 0x800000000000808aUL, 0x8000000080008000UL,
        0x000000000000808bUL, 0x0000000080000001UL, 0x8000000080008081UL, 0x8000000000008009UL,
        0x000000000000008aUL, 0x0000000000000088UL, 0x0000000080008009UL, 0x000000008000000aUL,
        0x000000008000808bUL, 0x800000000000008bUL, 0x8000000000008089UL, 0x8000000000008003UL,
        0x8000000000008002UL, 0x8000000000000080UL, 0x000000000000800aUL, 0x800000008000000aUL,
        0x8000000080008081UL, 0x8000000000008080UL, 0x0000000080000001UL, 0x8000000080008008UL
    };

    private static readonly int[] RotationOffsets =
    {
         0,  1, 62, 28, 27,
        36, 44,  6, 55, 20,
         3, 10, 43, 25, 39,
        41, 45, 15, 21,  8,
        18,  2, 61, 56, 14
    };

    public static byte[] ComputeHash(ReadOnlySpan<byte> data)
    {
        ulong[] state = new ulong[25];
        byte[] block = new byte[RateBytes];

        int offset = 0;
        while (offset + RateBytes <= data.Length)
        {
            AbsorbBlock(state, data.Slice(offset, RateBytes));
            KeccakF1600(state);
            offset += RateBytes;
        }

        // Pad remaining bytes using SHA3-256 pad10*1 with 0x06 domain separation
        int remaining = data.Length - offset;
        Array.Clear(block, 0, RateBytes);
        data.Slice(offset, remaining).CopyTo(block);
        block[remaining] = 0x06;
        block[RateBytes - 1] |= 0x80;

        AbsorbBlock(state, block);
        KeccakF1600(state);

        // Squeeze 32 bytes (4 little-endian ulongs)
        byte[] output = new byte[HashSizeBytes];
        for (int i = 0; i < HashSizeBytes / 8; i++)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(i * 8, 8), state[i]);
        }
        return output;
    }

    private static void AbsorbBlock(ulong[] state, ReadOnlySpan<byte> block)
    {
        for (int i = 0; i < RateBytes / 8; i++)
        {
            state[i] ^= BinaryPrimitives.ReadUInt64LittleEndian(block.Slice(i * 8, 8));
        }
    }

    private static void KeccakF1600(ulong[] state)
    {
        ulong[] c = new ulong[5];
        ulong[] d = new ulong[5];
        ulong[] b = new ulong[25];

        for (int round = 0; round < 24; round++)
        {
            // Theta step
            for (int x = 0; x < 5; x++)
            {
                c[x] = state[x] ^ state[x + 5] ^ state[x + 10] ^ state[x + 15] ^ state[x + 20];
            }
            for (int x = 0; x < 5; x++)
            {
                d[x] = c[(x + 4) % 5] ^ RotateLeft(c[(x + 1) % 5], 1);
            }
            for (int i = 0; i < 25; i++)
            {
                state[i] ^= d[i % 5];
            }

            // Rho and Pi steps
            for (int x = 0; x < 5; x++)
            {
                for (int y = 0; y < 5; y++)
                {
                    int idx = x + 5 * y;
                    int newX = y;
                    int newY = (2 * x + 3 * y) % 5;
                    b[newX + 5 * newY] = RotateLeft(state[idx], RotationOffsets[idx]);
                }
            }

            // Chi step
            for (int y = 0; y < 5; y++)
            {
                int row = 5 * y;
                for (int x = 0; x < 5; x++)
                {
                    state[row + x] = b[row + x] ^ ((~b[row + (x + 1) % 5]) & b[row + (x + 2) % 5]);
                }
            }

            // Iota step
            state[0] ^= RoundConstants[round];
        }
    }

    private static ulong RotateLeft(ulong value, int offset) =>
        offset == 0 ? value : (value << offset) | (value >> (64 - offset));
}
