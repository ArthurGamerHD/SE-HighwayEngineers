using Acrux.Controls;
using HighwayEngineer.Client.Apps.BridgeSettings;

namespace HighwayEngineer.Client.Apps.RoadSettings
{
    /// <summary>
    /// The road parameters flyout behind the settings button; its state lives in
    /// <see cref="RoadSettingsViewModel"/>. The material list's item template (thumbnail and trimmed
    /// name) and its selection callback are set here; the list, the selection and the rest are bound in XAML.
    /// </summary>
    internal sealed partial class RoadSettingsPanel : UserControl
    {
        readonly RoadSettingsViewModel _viewModel;

        public RoadSettingsPanel(RoadSettingsViewModel viewModel)
        {
            _viewModel = viewModel;
            DataContext = viewModel;
            InitializeComponent();
            BridgeSettingsPanel.UseMaterialItems(_material);
            _material.SelectionChanged = item => _viewModel.Material = (string)item;
        }
    }
}
