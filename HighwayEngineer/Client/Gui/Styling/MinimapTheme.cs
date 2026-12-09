using Acrux.Cartography.Maps;
using Acrux.Cartography;
using System;
using System.Collections.Generic;
using Acrux.Controls;
using Acrux.Core;
using Acrux.Core.Invalidation;
using Acrux.Core.PropertySystem;
using Acrux.Layout;
using Acrux.Rendering;
using Acrux.ScreenSpace;
using Sandbox.ModAPI;
using HighwayEngineer.Client.Maps;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRage;
using VRageMath;

namespace HighwayEngineer.Client.Gui.Styling
{
    public static class MinimapTheme
    {
        public static readonly Color DefaultFactionAccent = new Color(58, 32, 63);
        public static readonly Color Surface = new Color(20, 24, 28, 242);
        public static readonly Color SurfaceLow = new Color(30, 35, 40, 244);
        public static readonly Color SurfaceHigh = new Color(40, 47, 52, 245);
        public static readonly Color SurfaceHighest = new Color(56, 64, 70, 248);
        public static readonly Color Outline = new Color(137, 149, 156);
        public static readonly Color OutlineVariant = new Color(82, 98, 107);
        public static readonly Color OnSurfaceVariant = new Color(196, 204, 209);
        public static readonly Color Disabled = new Color(105, 113, 118);
        public static readonly Color Error = new Color(255, 107, 107);
        static readonly Color FluentShadow = new Color(0, 0, 0, 160);
        static bool _useSpaceEngineersPalette;

        public static Color Shadow => _useSpaceEngineersPalette ? Color.Transparent : FluentShadow;

        static Color _accent = DefaultFactionAccent;
        static Color _accentContainer = DefaultFactionAccent;
        static Color _accentHover = new Color(98, 73, 102);
        static Color _secondaryContainer = new Color(78, 53, 82);
        static Color _onAccent = Color.White;

        static MinimapTheme()
        {
            SetAccent(DefaultFactionAccent);
        }

        public static Color Accent => _accent;
        public static Color AccentContainer => _accentContainer;
        public static Color AccentHover => _accentHover;
        public static Color SecondaryContainer => _secondaryContainer;
        public static Color OnAccent => _onAccent;
        public static Color OnAccentContainer => _onAccent;

        public static Color FactionAccent
        {
            get
            {
                var session = MyAPIGateway.Session;
                var player = session == null ? null : session.LocalHumanPlayer;
                var faction = player == null || session.Factions == null ? null
                    : session.Factions.TryGetPlayerFaction(player.IdentityId);
                if (faction == null) return DefaultFactionAccent;
                Color icon = FromFactionColor(faction.IconColor);
                return IsFullWhiteOrBlack(icon) ? FromFactionColor(faction.CustomColor) : icon;
            }
        }

        public static bool UsesLightTextShade(Color source)
        {
            return RelativeLuminance(source) < 0.42f;
        }

        public static Color DeriveTextShade(Color source)
        {
            Vector3 hsv = source.ColorToHSV();
            if (UsesLightTextShade(source))
            {
                // Preserve the faction hue while lifting dark colors far enough
                // to remain visible as an embossed edge around the source text.
                hsv.Y = MathHelper.Clamp(hsv.Y * 0.82f, 0f, 1f);
                hsv.Z = Math.Max(hsv.Z, 0.92f);
            }
            else
            {
                // Match the LCD sprite-shadow convention for already bright text.
                hsv.Z = Math.Min(hsv.Z, 0.12f);
            }

            Color shade = hsv.HSVtoColor();
            shade.A = (byte)Math.Min((int)source.A, 220);
            return shade;
        }

        public static void UseSpaceEngineersPalette(bool enabled)
        {
            if (_useSpaceEngineersPalette == enabled)
            {
                RefreshFactionAccent();
                return;
            }

            _useSpaceEngineersPalette = enabled;
            // Re-evaluate the accent immediately because DynamicResource providers
            // read this palette after the stylesheet is selected.
            _accent = new Color(0, 0, 0, 0);
            RefreshFactionAccent();
        }

        public static bool RefreshFactionAccent()
        {
            Color accent = _useSpaceEngineersPalette ? Color.White : DefaultFactionAccent;
            if (!_useSpaceEngineersPalette &&
                MyAPIGateway.Session != null &&
                MyAPIGateway.Session.Factions != null &&
                MyAPIGateway.Session.LocalHumanPlayer != null)
            {
                IMyFaction faction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(
                    MyAPIGateway.Session.LocalHumanPlayer.IdentityId);
                if (faction != null)
                {
                    Color iconColor = FromFactionColor(faction.IconColor);
                    // Pure white/black icon colors are masks; use the custom faction
                    // color as Fluent's accent in that case, as the archived theme did.
                    accent = IsFullWhiteOrBlack(iconColor)
                        ? FromFactionColor(faction.CustomColor)
                        : iconColor;
                }
            }

            if (_accent.R == accent.R && _accent.G == accent.G && _accent.B == accent.B)
                return false;

            SetAccent(accent);
            return true;
        }

        static Color FromFactionColor(Vector3 hsvOffset)
        {
            return MyColorPickerConstants
                .HSVOffsetToHSV(hsvOffset)
                .HSVtoColor();
        }

        static bool IsFullWhiteOrBlack(Color color)
        {
            bool black = color.R <= 1 && color.G <= 1 && color.B <= 1;
            bool white = color.R >= 254 && color.G >= 254 && color.B >= 254;
            return black || white;
        }

        // WCAG 2 minimums: 3:1 for UI parts and large text (icons, borders, headings), 4.5:1 for body text.
        public const double MinimumUiContrast = 3d;
        public const double MinimumTextContrast = 4.5d;
        static readonly Color DarkText = new Color(8, 10, 12);
        // The surfaces the accent is drawn on as a foreground (icons, selection borders, headings, sliders).
        static readonly Color[] AccentBackgrounds = { Surface, SurfaceLow, SurfaceHigh, SurfaceHighest };
        static readonly Color[] LightText = { Color.White };

        // As the Minimap: any faction color stays readable. A dark faction (or the default purple) must not hide a
        // checked toggle's icon on the dark pills and surfaces, and a pale one must not hide white text on its own
        // fills. The hue is kept; only lightness moves.
        static void SetAccent(Color accent)
        {
            Color source = new Color(accent.R, accent.G, accent.B);
            // Foreground on the surfaces, and a fill under on-accent text.
            _accent = EnsureContrast(source, AccentBackgrounds, MinimumUiContrast);
            _onAccent = BestTextOn(_accent);
            // A fill under the surfaces' own (white) text: menus, the key selector, combo items.
            Color container = EnsureContrast(source, LightText, MinimumTextContrast);
            _accentContainer = new Color(container.R, container.G, container.B, 248);
            _accentHover = Mix(_accent, _onAccent, 0.20f, 250);
            _secondaryContainer = Mix(container, Color.White, 0.08f, 250);
        }

        /// <summary>White or near-black, whichever is more readable on <paramref name="background"/>.</summary>
        public static Color BestTextOn(Color background)
        {
            return ContrastRatio(Color.White, background) >= ContrastRatio(DarkText, background)
                ? Color.White
                : DarkText;
        }

        /// <summary>
        /// <paramref name="color"/>, lightened or darkened toward white or black (keeping its hue) until it reaches
        /// <paramref name="minimum"/> contrast with every one of <paramref name="backgrounds"/>.
        /// </summary>
        public static Color EnsureContrast(Color color, Color[] backgrounds, double minimum)
        {
            if (MinimumContrast(color, backgrounds) >= minimum)
                return color;
            // Toward whichever end the backgrounds leave the most room at.
            Color end = MinimumContrast(Color.White, backgrounds) >= MinimumContrast(Color.Black, backgrounds)
                ? Color.White
                : Color.Black;
            for (int step = 1; step <= 40; step++)
            {
                Color candidate = Mix(color, end, step / 40f, color.A);
                if (MinimumContrast(candidate, backgrounds) >= minimum)
                    return candidate;
            }
            return new Color(end.R, end.G, end.B, color.A);
        }

        static double MinimumContrast(Color color, Color[] backgrounds)
        {
            double minimum = double.MaxValue;
            for (int i = 0; i < backgrounds.Length; i++)
                minimum = Math.Min(minimum, ContrastRatio(color, backgrounds[i]));
            return minimum;
        }

        /// <summary>WCAG 2 contrast ratio, 1 (none) to 21 (black on white). Alpha is ignored: the surfaces are near opaque.</summary>
        public static double ContrastRatio(Color a, Color b)
        {
            double la = Luminance(a);
            double lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05d) / (Math.Min(la, lb) + 0.05d);
        }

        // WCAG 2 relative luminance, from linearized sRGB.
        static double Luminance(Color color)
        {
            return 0.2126d * Linear(color.R) + 0.7152d * Linear(color.G) + 0.0722d * Linear(color.B);
        }

        static double Linear(byte channel)
        {
            double c = channel / 255d;
            return c <= 0.03928d ? c / 12.92d : Math.Pow((c + 0.055d) / 1.055d, 2.4d);
        }

        static Color Mix(Color from, Color to, float amount, byte alpha)
        {
            amount = MathHelper.Clamp(amount, 0f, 1f);
            return new Color(
                (byte)Math.Round(MathHelper.Lerp(from.R, to.R, amount)),
                (byte)Math.Round(MathHelper.Lerp(from.G, to.G, amount)),
                (byte)Math.Round(MathHelper.Lerp(from.B, to.B, amount)),
                alpha);
        }

        static float RelativeLuminance(Color color)
        {
            return (0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B) / 255f;
        }
    }
}
