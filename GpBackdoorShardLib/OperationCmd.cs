namespace GpBackdoorShardLib;

public static class OperationCmd
{
    // [Identity(8bytes) = LibInfo.Identity][LibVersion(2bytes) -> LibInfo.LibVersion]
    public const ushort C2SAuthRequest = 0x01;
    
    // [IsAccept(1byte)][Reason(2bytes) -> AuthFailReason]
    public const ushort S2CAuthResponse = 0x02;
}