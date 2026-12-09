using System;
using System.Collections.Generic;
using Acrux.Controls;
using Acrux.Styling;
using HighwayEngineer.Client.Gui;
using HighwayEngineer.Common.Helpers;
using HighwayEngineer.Common.Roads;

namespace HighwayEngineer.Client.Apps.BridgeSettings
{
    /// <summary>
    /// The bridge parameters, shown under the road settings behind the settings button; their
    /// state lives in <see cref="BridgeSettingsViewModel"/>. The lists' item templates, labels and
    /// selection callbacks are set here; the lists, the selections and the rest are bound in XAML.
    /// </summary>
    internal sealed partial class BridgeSettingsPanel : UserControl
    {
        readonly BridgeSettingsViewModel _viewModel;

        public BridgeSettingsPanel(BridgeSettingsViewModel viewModel)
        {
            _viewModel = viewModel;
            DataContext = viewModel;
            InitializeComponent();
            UseMaterialItems(_structure);
            _structure.SelectionChanged = item => _viewModel.StructureMaterial = (string)item;
            UseMaterialItems(_pavement);
            _pavement.SelectionChanged = item => _viewModel.PavementMaterial = (string)item;
            _design.ItemLabel = item => BridgeSettingsViewModel.DesignName((BridgeDesign)item);
            _design.SelectionChanged = item => _viewModel.Design = (BridgeDesign)item;
        }

        /// <summary>A material list's options and selection as [thumbnail] name, the name trimmed to fit.</summary>
        internal static void UseMaterialItems(ComboBox box)
        {
            box.ItemTemplate = new DataTemplate<string>(material => VoxelMaterialThumbnails.CreateComboItem(box, material));
        }

        /// <summary>A code-built material list (the repair dialog's).</summary>
        internal static ComboBox MaterialBox(List<string> materials, Action<string> selected)
        {
            var box = new ComboBox(materials, null, item => selected((string)item))
            {
                OpenDirection = ComboBoxOpenDirection.Down,
                MaxDropDownHeight = 320f,
                PlaceholderText = LocHelper.GetLoc("HighwayEngineer_Settings_MaterialPlaceholder")
            };
            UseMaterialItems(box);
            return box;
        }
    }
}
