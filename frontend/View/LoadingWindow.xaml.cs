using System.Windows;
using System.Windows.Media.Animation;

namespace SemicolonSociety.View
{
    public partial class LoadingWindow : Window
    {
        public LoadingWindow()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                var sb = (Storyboard)this.Resources["SpinnerRotation"];
                sb.Begin();
            };
        }
    }
}
