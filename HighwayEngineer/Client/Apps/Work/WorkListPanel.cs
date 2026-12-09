using Acrux.Controls;

namespace HighwayEngineer.Client.Apps.Work
{
    /// <summary>Work-in-progress flyout view; its state lives in <see cref="WorkListViewModel"/>.</summary>
    internal sealed partial class WorkListPanel : UserControl
    {
        public WorkListPanel(WorkListViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
        }
    }
}
