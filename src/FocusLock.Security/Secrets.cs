using System;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using Konscious.Security.Cryptography;
namespace FocusLock.Security;
public static class Secrets
{
    public static bool Valid(string? value) => value is {Length: >=6 and <=128} &&
        (value.All(char.IsAsciiDigit) ? value.Length<=12 : value.Length>=10);
    private static byte[] Derive(string value,byte[] salt)
    {
        var bytes=Encoding.UTF8.GetBytes(value);
        try
        {
            using var hash=new Argon2id(bytes){ Salt=salt,MemorySize=65536,Iterations=3,DegreeOfParallelism=2 };
            return hash.GetBytes(32);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    public static string Hash(string value)
    {
        var salt=RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(salt)+"."+Convert.ToBase64String(Derive(value,salt));
    }
    public static bool Verify(string? value,string? stored)
    {
        if (stored==null || value==null || value.Length>128) return false;
        var parts=stored.Split('.');
        return CryptographicOperations.FixedTimeEquals(Derive(value,Convert.FromBase64String(parts[0])),Convert.FromBase64String(parts[1]));
    }
    public static string Recovery() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
}
