namespace Dactro.S3;

/// <summary>
/// A range of bytes to download, from <paramref name="Start"/> to <paramref name="End"/>, both included. AWS returns
/// one range per request.
/// </summary>
/// <param name="Start">
/// The first byte, counted from 0.
/// </param>
/// <param name="End">
/// The last byte, included. A value past the end of the object stops at the last byte.
/// </param>
public sealed record S3ByteRange(long Start, long End);
