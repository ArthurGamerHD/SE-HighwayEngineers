using Acrux.Controls;
using VRageMath;

namespace HighwayEngineer.Client.Gui.Styling
{
    /// <summary>
    /// Keeps a border's background on a colour that can change at any time (theme, faction accent, pointer state).
    /// Each <see cref="Border.Background"/> assignment builds a new brush, so it is assigned only when the colour changed.
    /// </summary>
    internal sealed class BackgroundColorSync
    {
        readonly Border _border;
        Color _shown;
        bool _assigned;

        public BackgroundColorSync(Border border)
        {
            _border = border;
        }

        public void Update(Color color)
        {
            if (_assigned && color == _shown)
                return;
            _border.Background = color;
            _shown = color;
            _assigned = true;
        }
    }
}
