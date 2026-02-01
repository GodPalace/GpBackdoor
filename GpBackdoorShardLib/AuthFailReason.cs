namespace GpBackdoorShardLib;

public static class AuthFailReason
{
    public const short None = 0x01;
    public const short IdentityMismatch = 0x02;
    public const short VersionMismatch = 0x03;
    public const short Repetition = 0x04;
}