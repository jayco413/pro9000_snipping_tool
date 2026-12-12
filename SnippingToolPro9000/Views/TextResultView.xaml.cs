using System.Windows.Controls;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// A text tab's content: the recognized text in a text area, so any part of it can be selected, corrected and
    /// copied.
    /// </summary>
    public partial class TextResultView : UserControl
    {
        public TextResultView()
        {
            InitializeComponent();
        }

        public event EventHandler? TextChanged;

        public string Text
        {
            get => Editor.Text;
            set => Editor.Text = value;
        }

        public string SelectedText => Editor.SelectedText;

        public void FocusText() => Editor.Focus();

        private void OnTextChanged(object sender, TextChangedEventArgs e) => TextChanged?.Invoke(this, EventArgs.Empty);
    }
}
