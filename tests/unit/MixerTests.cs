using System.Collections.Generic;
namespace ConNet.Unit
{
    static class MixerTests
    {
        public static void Ownership()
        {
            var ids = new HashSet<int> { 0, 42 };
            T0.Is(MixerLabel.Owned(0, 42, ids), "own WebView");
            T0.Is(!MixerLabel.Owned(0, 43, ids), "other WebView");
            T0.Is(!MixerLabel.Owned(1, 42, ids), "shared");
            T0.Is(!MixerLabel.Owned(-1, 42, ids), "failed lookup");
            T0.Is(!MixerLabel.Owned(0, 0, ids), "system");
        }
    }
}
