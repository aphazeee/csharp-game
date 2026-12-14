using System.Drawing;

namespace Game.WinForms.View;

public static class Theme
{
    public static readonly Color Background = ColorTranslator.FromHtml("#1E1E1E");
    public static readonly Color GridLine = ColorTranslator.FromHtml("#3F3F46");
    public static readonly Color WallBase = ColorTranslator.FromHtml("#3A3A3A");
    public static readonly Color WallTop = ColorTranslator.FromHtml("#5A5A5A");
    public static readonly Color Player = ColorTranslator.FromHtml("#569CD6");
    public static readonly Color Safe = ColorTranslator.FromHtml("#6A9955");
    public static readonly Color Attack = ColorTranslator.FromHtml("#F44747");
    public static readonly Color Warning = ColorTranslator.FromHtml("#DCDCAA");
    public static readonly Color Quarantine = ColorTranslator.FromHtml("#9CDCFE");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#F1F1F1");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#BDBDBD");
    public static readonly Color HudBg = ColorTranslator.FromHtml("#252526");

    public static readonly Font MonoTitle = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font MonoRegular = new("Segoe UI", 9f, FontStyle.Regular);
    public static readonly Font MonoSmall = new("Segoe UI", 8f, FontStyle.Regular);
    public static readonly Font UiBold = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font UiRegular = new("Segoe UI", 9f, FontStyle.Regular);
}
