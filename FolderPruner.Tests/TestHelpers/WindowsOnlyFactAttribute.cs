using System;
using System.Runtime.InteropServices;
using Xunit;

namespace FolderPruner.Tests.TestHelpers
{
    /// <summary>
    /// Esegue il test solo su Windows.
    /// </summary>
    public sealed class WindowsOnlyFactAttribute : FactAttribute
    {
        public WindowsOnlyFactAttribute()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Skip = "Test eseguibile solo su Windows.";
            }
        }
    }
}