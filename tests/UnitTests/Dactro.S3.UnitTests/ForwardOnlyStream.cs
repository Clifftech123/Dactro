namespace Dactro.S3.UnitTests;

// A stream like a network body: readable once, no length, no seeking.
internal sealed class ForwardOnlyStream(byte[] bytes) : MemoryStream(bytes)
{
    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();
}
