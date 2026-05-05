using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace TypingTutor
{
    /// <summary>
    /// Логика взаимодействия для ResultWindow.xaml
    /// </summary>
    public partial class ResultWindow : Window
    {
        public ResultWindow(string wpm, string errors)
        {
            InitializeComponent();
            FinalWpm.Text = wpm;
            FinalErrors.Text = errors;

            // Позволяем закрыть окно кнопкой Esc
            this.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
