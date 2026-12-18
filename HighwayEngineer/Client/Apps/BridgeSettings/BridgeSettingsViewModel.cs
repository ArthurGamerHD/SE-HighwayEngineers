using Adk.Mvvm;
using System;
using System.Collections.Generic;
using Acrux.Core.Binding;
using HighwayEngineer.Client.Infrastructure;
using HighwayEngineer.Common.Helpers;
using HighwayEngineer.Common.Roads;
using VRageMath;

namespace HighwayEngineer.Client.Apps.BridgeSettings
{
    /// <summary>
    /// The bridge settings flyout, two-way bound to its controls. Values come from and are saved
    /// to this machine's config, and each control resets to its default on a right click. Width
    /// and fill depth are the road settings'.
    /// </summary>
    internal sealed class BridgeSettingsViewModel : ObservableObject
    {
        readonly BridgeSettingsConfig _config;

        public BridgeSettingsViewModel(BridgeSettingsConfig config)
        {
            _config = config;
            ResetStructureMaterial = () => StructureMaterial = BridgeSettingsConfig.Defaults.StructureMaterial;
            ResetPavementMaterial = () => PavementMaterial = BridgeSettingsConfig.Defaults.PavementMaterial;
            ResetSegment = () => SegmentMeters = BridgeSettingsConfig.Defaults.SegmentMeters;
            ResetDesign = () => Design = BridgeSettingsConfig.Defaults.Design;
            // A saved material another session's mods provided may be missing here.
            List<string> materials = VoxelMaterialNames.RoadOptions();
            Materials = materials;
            _config.StructureMaterial = VoxelMaterialNames.Pick(materials, _config.StructureMaterial);
            _config.PavementMaterial = VoxelMaterialNames.Pick(materials, _config.PavementMaterial);
        }

        /// <summary>The materials the structure and pavement lists offer.</summary>
        [PreviewWith("Soil", "Stone_01", "Asphalt_With_A_Very_Long_Material_Name")]
        public IReadOnlyList<string> Materials { get; private set; }

        /// <summary>The bridge styles the style list offers.</summary>
        [PreviewWith(3)]
        public IReadOnlyList<BridgeDesignOption> Designs { get; } = new[]
        {
            new BridgeDesignOption(BridgeDesign.Auto), new BridgeDesignOption(BridgeDesign.Beam), new BridgeDesignOption(BridgeDesign.Arch)
        };

        [PreviewWith("Stone_01")]
        public string StructureMaterial
        {
            get { return _config.StructureMaterial; }
            set
            {
                if (string.IsNullOrWhiteSpace(value) ||
                    string.Equals(_config.StructureMaterial, value, StringComparison.Ordinal)) return;
                _config.StructureMaterial = value;
                Changed(nameof(StructureMaterial), value);
            }
        }

        [PreviewWith("Asphalt_With_A_Very_Long_Material_Name")]
        public string PavementMaterial
        {
            get { return _config.PavementMaterial; }
            set
            {
                if (string.IsNullOrWhiteSpace(value) ||
                    string.Equals(_config.PavementMaterial, value, StringComparison.Ordinal)) return;
                _config.PavementMaterial = value;
                Changed(nameof(PavementMaterial), value);
            }
        }

        public float SegmentMeters
        {
            get { return _config.SegmentMeters; }
            set
            {
                if (Math.Abs(_config.SegmentMeters - value) < 1e-4f) return;
                _config.SegmentMeters = value;
                Changed(nameof(SegmentMeters), value);
                RaisePropertyChanged<string>(nameof(SegmentLabel));
            }
        }

        public BridgeDesign Design
        {
            get { return _config.Design; }
            set
            {
                if (_config.Design == value) return;
                _config.Design = value;
                Changed(nameof(Design), value);
                RaisePropertyChanged<BridgeDesignOption>(nameof(DesignOption));
            }
        }

        /// <summary>The style list's selection: the option for <see cref="Design"/>.</summary>
        public BridgeDesignOption DesignOption
        {
            get
            {
                for (int i = 0; i < Designs.Count; i++)
                {
                    if (Designs[i].Design == Design)
                        return Designs[i];
                }
                return null;
            }
            set
            {
                if (value != null)
                    Design = value.Design;
            }
        }

        public float MinSegment => (float)RoadLimits.MinSegmentDistanceMeters;
        public float MaxSegment => (float)RoadLimits.MaxSegmentDistanceMeters;
        public string SegmentLabel => LocHelper.Format("HighwayEngineer_Settings_SegmentLabel", Math.Round(SegmentMeters));

        /// <summary>The style list's label for a design.</summary>
        public static string DesignName(BridgeDesign design)
        {
            switch (design)
            {
                case BridgeDesign.Beam: return LocHelper.GetLoc("HighwayEngineer_BridgeDesign_Beam");
                case BridgeDesign.Arch: return LocHelper.GetLoc("HighwayEngineer_BridgeDesign_Arch");
                default: return LocHelper.GetLoc("HighwayEngineer_BridgeDesign_Auto");
            }
        }

        // Right click on a control restores its default.
        public Action ResetStructureMaterial { get; private set; }
        public Action ResetPavementMaterial { get; private set; }
        public Action ResetSegment { get; private set; }
        public Action ResetDesign { get; private set; }

        void Changed<T>(string property, T value)
        {
            RaisePropertyChanged<T>(property);
            MinimapLocalConfig.RequestSave();
        }
    }

    /// <summary>An entry of the bridge style list.</summary>
    internal sealed class BridgeDesignOption : ObservableObject
    {
        public BridgeDesignOption(BridgeDesign design)
        {
            Design = design;
            Name = BridgeSettingsViewModel.DesignName(design);
        }

        public BridgeDesign Design { get; private set; }

        [PreviewWith("Auto", "Beam", "Arch")]
        public string Name { get; private set; }
    }
}
