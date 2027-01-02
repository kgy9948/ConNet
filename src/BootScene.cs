// Animated panes from the ConNet app icon.
internal static class BootScene
{
    public static readonly System.Drawing.Icon WindowIcon = new System.Drawing.Icon(
        typeof(BootScene).Assembly.GetManifestResourceStream("ConNet.ico"), 32, 32);
    public static readonly int Light = 0x3B82F6, Dark = 0x1D4ED8, Ms = 980;
    public static readonly string[] Parts =
    {
        "#BFDBFE|M35,33L45,33A6,6 0 0,1 51,39L51,69A6,6 0 0,1 45,75L35,75A6,6 0 0,1 29,69L29,39A6,6 0 0,1 35,33Z|y 80 440 18 0 b;a 80 260 0 1",
        "#FFFFFF|M61,33L74,33A5,5 0 0,1 79,38L79,47A5,5 0 0,1 74,52L61,52A5,5 0 0,1 56,47L56,38A5,5 0 0,1 61,33Z|y 225 585 18 0 b;a 225 405 0 1",
        "#BFDBFE|M61,57L74,57A5,5 0 0,1 79,62L79,70A5,5 0 0,1 74,75L61,75A5,5 0 0,1 56,70L56,62A5,5 0 0,1 61,57Z|y 370 730 18 0 b;a 370 550 0 1",
        "W|650"
    };
}
