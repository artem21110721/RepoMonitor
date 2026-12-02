using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using RepoMonitor.Core.Abstractions;

namespace RepoMonitor.Desktop.Services;

public sealed class DpapiSecretProtector : ISecretProtector
{
    private const int CryptProtectUiForbidden = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DataBlob pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DataBlob pDataIn,
        IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DataBlob pDataOut);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr hMem);

    public string Protect(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return string.Empty;
        }

        byte[] inputBytes = Encoding.UTF8.GetBytes(plainText);
        DataBlob inBlob = CreateBlob(inputBytes);
        DataBlob outBlob = default;

        try
        {
            if (!CryptProtectData(ref inBlob, "RepoMonitorToken", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            byte[] encrypted = CopyBlob(outBlob);
            return Convert.ToBase64String(encrypted);
        }
        finally
        {
            FreeInputBlob(ref inBlob);
            FreeOutputBlob(ref outBlob);
        }
    }

    public string Unprotect(string protectedText)
    {
        if (string.IsNullOrEmpty(protectedText))
        {
            return string.Empty;
        }

        byte[] encryptedBytes = Convert.FromBase64String(protectedText);
        DataBlob inBlob = CreateBlob(encryptedBytes);
        DataBlob outBlob = default;

        try
        {
            if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            byte[] plainBytes = CopyBlob(outBlob);
            return Encoding.UTF8.GetString(plainBytes);
        }
        finally
        {
            FreeInputBlob(ref inBlob);
            FreeOutputBlob(ref outBlob);
        }
    }

    private static DataBlob CreateBlob(byte[] bytes)
    {
        IntPtr ptr = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, ptr, bytes.Length);
        return new DataBlob { cbData = bytes.Length, pbData = ptr };
    }

    private static byte[] CopyBlob(DataBlob blob)
    {
        if (blob.cbData <= 0 || blob.pbData == IntPtr.Zero)
        {
            return Array.Empty<byte>();
        }

        byte[] result = new byte[blob.cbData];
        Marshal.Copy(blob.pbData, result, 0, blob.cbData);
        return result;
    }

    private static void FreeInputBlob(ref DataBlob blob)
    {
        if (blob.pbData != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(blob.pbData);
            blob.pbData = IntPtr.Zero;
            blob.cbData = 0;
        }
    }

    private static void FreeOutputBlob(ref DataBlob blob)
    {
        if (blob.pbData != IntPtr.Zero)
        {
            LocalFree(blob.pbData);
            blob.pbData = IntPtr.Zero;
            blob.cbData = 0;
        }
    }
}