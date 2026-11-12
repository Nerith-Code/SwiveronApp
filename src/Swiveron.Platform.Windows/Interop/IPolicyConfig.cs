using System.Runtime.InteropServices;

namespace Swiveron.Platform.Windows.Interop;

internal enum AudioRole
{
    Console = 0,
    Multimedia = 1,
    Communiations = 2
}

[ComImport]
[Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
    [PreserveSig] int GetMixFormat();
    [PreserveSig] int GetDeviceFormat();
    [PreserveSig] int ResetDeviceFormat();
    [PreserveSig] int SetDeviceFormat();
    [PreserveSig] int GetProcessingPeriod();
    [PreserveSig] int SetProcessingPeriod();
    [PreserveSig] int GetShareMode();
    [PreserveSig] int SetShareMode();
    [PreserveSig] int GetPropertyValue();
    [PreserveSig] int SetPropertyValue();

    [PreserveSig]
    int SetDefaultEndpoint(
        [In, MarshalAs(UnmanagedType.LPWStr)] string deviceId,
        [In, MarshalAs(UnmanagedType.U4)] AudioRole role);
    
    [PreserveSig] int SetEndpointVisibility();
}

[ComImport]
[Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
internal class PolicyConfigClient
{
    
}