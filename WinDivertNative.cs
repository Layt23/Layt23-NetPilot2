using System.ComponentModel;
using System.Runtime.InteropServices;
namespace NetPilot;
internal static class WinDivertNative
{
    internal const int AddressSize=80;
    internal const ulong FlagSniff=1;
    internal const int ShutdownReceive=1;
    [DllImport("WinDivert.dll", CallingConvention=CallingConvention.Winapi, CharSet=CharSet.Ansi, SetLastError=true)]
    internal static extern IntPtr WinDivertOpen(string filter,int layer,short priority,ulong flags);
    [DllImport("WinDivert.dll", CallingConvention=CallingConvention.Winapi, SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WinDivertRecv(IntPtr handle,[Out] byte[] packet,uint packetLen,out uint recvLen,[Out] byte[] address);
    [DllImport("WinDivert.dll", CallingConvention=CallingConvention.Winapi, SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WinDivertShutdown(IntPtr handle,int how);
    [DllImport("WinDivert.dll", CallingConvention=CallingConvention.Winapi, SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WinDivertClose(IntPtr handle);
    internal static Exception LastError(string message)=>new Win32Exception(Marshal.GetLastWin32Error(),message);
    internal static bool IsOutbound(byte[] address)=>(BitConverter.ToUInt64(address,8)&(1UL<<17))!=0;
}
