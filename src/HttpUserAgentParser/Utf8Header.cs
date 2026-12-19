// Copyright © https://myCSharp.de - all rights reserved

using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace MyCSharp.HttpUserAgentParser;

/// <summary>Temporary UTF-16 storage for the shared matchers. Only byte offsets can escape.</summary>
internal readonly ref struct Utf8Header
{
    internal const int StackSize = 512;
    private readonly char[]? _rented;

    internal ReadOnlySpan<char> Text { get; }

    /// <summary>The unused storage behind <see cref="Text"/>, for the IIS-decoded copy.</summary>
    internal Span<char> Spare { get; }

    internal Utf8Header(ReadOnlySpan<byte> userAgent, Span<char> scratch)
    {
        // A UTF-16 code unit accounts for one to three UTF-8 bytes. Only count when the
        // result could still fit on the stack. The strict decoder below validates the input.
        int capacity = userAgent.Length;
        if (capacity > scratch.Length && capacity <= 3 * StackSize && !Ascii.IsValid(userAgent[..scratch.Length]))
        {
            capacity = Encoding.UTF8.GetCharCount(userAgent);
        }

        // Include room for an IIS-decoded copy when renting, subject to the array length limit.
        Span<char> buffer = capacity <= scratch.Length
            ? scratch
            : (_rented = ArrayPool<char>.Shared.Rent(
                userAgent.Contains((byte)'+') ? GetIisBufferSize(capacity) : capacity));
        if (Utf8.ToUtf16(userAgent, buffer, out _, out int written, replaceInvalidSequences: false) != OperationStatus.Done)
        {
            Dispose();
            throw new ArgumentException("The user agent must be valid UTF-8.", nameof(userAgent));
        }

        Text = buffer[..written];
        Spare = buffer[written..];
    }

    // Above this limit the decoder rents its second buffer separately.
    internal static int GetIisBufferSize(int capacity)
        => capacity <= Array.MaxLength / 2 ? capacity * 2 : capacity;

    internal Range Trim(int byteLength, out ReadOnlySpan<char> trimmed)
    {
        ReadOnlySpan<char> start = Text.TrimStart();
        trimmed = start.TrimEnd();
        int leading = Text.Length - start.Length;
        int trailing = start.Length - trimmed.Length;
        if (byteLength != Text.Length)
        {
            leading = Encoding.UTF8.GetByteCount(Text[..leading]);
            trailing = Encoding.UTF8.GetByteCount(start[trimmed.Length..]);
        }

        return leading..^trailing;
    }

    // Browser and Electron versions contain only ASCII. Only the prefix can change width.
    internal static Range VersionRange(ReadOnlySpan<char> text, int byteLength, Range version)
    {
        if (text.Length == byteLength || version.End.Value == 0)
        {
            return version;
        }

        (int offset, int length) = version.GetOffsetAndLength(text.Length);
        int start = Encoding.UTF8.GetByteCount(text[..offset]);
        return start..(start + length);
    }

    public void Dispose()
    {
        if (_rented is not null)
        {
            ArrayPool<char>.Shared.Return(_rented);
        }
    }
}
