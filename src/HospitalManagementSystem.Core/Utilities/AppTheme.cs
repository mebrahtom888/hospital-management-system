using System.Drawing;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Shared colour palette so every form looks consistent.
/// (Colours only - fonts and layout stay in the Windows Forms project.)
/// </summary>
public static class AppTheme
{
    public static readonly Color Primary = Color.FromArgb(25, 60, 120);
    public static readonly Color PrimaryDark = Color.FromArgb(16, 42, 84);
    public static readonly Color PrimaryLight = Color.FromArgb(232, 240, 254);
    public static readonly Color Sidebar = Color.FromArgb(23, 50, 92);
    public static readonly Color SidebarHover = Color.FromArgb(34, 67, 118);
    public static readonly Color SidebarActive = Color.FromArgb(0, 150, 136);
    public static readonly Color Accent = Color.FromArgb(0, 150, 136);

    public static readonly Color Background = Color.FromArgb(244, 246, 249);
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceAlt = Color.FromArgb(240, 242, 245);

    public static readonly Color TextDark = Color.FromArgb(33, 37, 41);
    public static readonly Color TextMuted = Color.FromArgb(108, 117, 125);
    public static readonly Color TextLight = Color.FromArgb(222, 226, 230);

    public static readonly Color Danger = Color.FromArgb(220, 53, 69);
    public static readonly Color DangerLight = Color.FromArgb(253, 236, 238);
    public static readonly Color Success = Color.FromArgb(30, 135, 60);
    public static readonly Color SuccessLight = Color.FromArgb(232, 246, 236);
    public static readonly Color Warning = Color.FromArgb(180, 115, 0);
    public static readonly Color WarningLight = Color.FromArgb(255, 246, 224);
    public static readonly Color Info = Color.FromArgb(13, 110, 253);
    public static readonly Color InfoLight = Color.FromArgb(231, 241, 255);
    public static readonly Color Border = Color.FromArgb(222, 226, 230);
}
