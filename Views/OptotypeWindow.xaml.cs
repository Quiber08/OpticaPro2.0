using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace OpticaProWPF.Views
{
    public partial class OptotypeWindow : Window
    {
        private readonly List<string> _acuities = new List<string>
        {
            "20/200", "20/100", "20/70", "20/50", "20/40", "20/30", "20/25", "20/20", "20/15", "20/10"
        };

        private readonly double[] _sizes6m = { 500, 250, 175, 125, 100, 75, 62, 50, 37, 25 };
        private readonly double[] _sizes3m = { 250, 125, 87, 62, 50, 37, 31, 25, 18, 12 };

        private int _currentIndex = 0;
        private readonly Random _random = new Random();
        private string _mode = "Letras";
        private bool _isSingleCharMode = false;

        public OptotypeWindow()
        {
            InitializeComponent();
            this.PreviewKeyDown += OnKeyDown; // WPF usa PreviewKeyDown para interceptar teclas antes que el foco
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (MainViewbox == null || CmbDistance == null) return;

            LblFloatingAcuity.Text = _mode == "Daltonismo" ? "TEST COLOR" : _acuities[_currentIndex];

            if (_mode == "Daltonismo")
            {
                MainViewbox.Visibility = Visibility.Collapsed;
                IshiharaViewbox.Visibility = Visibility.Visible;
            }
            else
            {
                MainViewbox.Visibility = Visibility.Visible;
                IshiharaViewbox.Visibility = Visibility.Collapsed;

                double[] currentSizes = (CmbDistance.SelectedIndex == 0) ? _sizes6m : _sizes3m;
                MainViewbox.Height = currentSizes[_currentIndex];
            }
            GenerateRandomContent();
        }

        private void GenerateRandomContent()
        {
            if (_mode == "Daltonismo") { GenerateIshiharaTest(); return; }

            int count = _isSingleCharMode ? 1 : (_currentIndex > 4 ? 5 : 3);
            var items = new List<OptotypeChar>();

            for (int i = 0; i < count; i++)
            {
                if (_mode.Contains("Letras")) items.Add(new OptotypeChar { Character = "CDEFLOPTZ"[_random.Next(9)].ToString() });
                else if (_mode.Contains("E")) items.Add(new OptotypeChar { Character = "E", Angle = new[] { 0, 90, 180, 270 }[_random.Next(4)] });
                else if (_mode.Contains("Números")) items.Add(new OptotypeChar { Character = _random.Next(2, 9).ToString() });
                else items.Add(new OptotypeChar { Character = new[] { "●", "■", "★", "♥" }[_random.Next(4)] });
            }
            OptotypeList.ItemsSource = items;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Up: _currentIndex = Math.Max(0, _currentIndex - 1); UpdateDisplay(); break;
                case Key.Down: _currentIndex = Math.Min(_acuities.Count - 1, _currentIndex + 1); UpdateDisplay(); break;
                case Key.Space: GenerateRandomContent(); break;
                case Key.Escape: this.Close(); break;
                case Key.D: TglDuochrome.IsChecked = !TglDuochrome.IsChecked; break;
                case Key.S: TglSingleChar.IsChecked = !TglSingleChar.IsChecked; break;
            }
        }

        private void DirectAcuity_Click(object sender, RoutedEventArgs e)
        {
            _currentIndex = int.Parse((sender as Button).Tag.ToString());
            UpdateDisplay();
        }

        private void TglDuochrome_Toggled(object sender, RoutedEventArgs e) => DuochromeLayer.Visibility = TglDuochrome.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        private void TglSingleChar_Toggled(object sender, RoutedEventArgs e) { _isSingleCharMode = TglSingleChar.IsChecked == true; GenerateRandomContent(); }
        private void BtnRandom_Click(object sender, RoutedEventArgs e) => GenerateRandomContent();
        private void BtnClose_Click(object sender, RoutedEventArgs e) => this.Close();
        private void CmbDistance_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateDisplay();
        private void CmbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbType.SelectedItem is ComboBoxItem item)
            {
                _mode = item.Content.ToString();
                UpdateDisplay();
            }
        }

        // Simulación básica de Ishihara para WPF
        private void GenerateIshiharaTest()
        {
            IshiharaCanvas.Children.Clear();
            for (int i = 0; i < 500; i++)
            {
                var el = new Ellipse { Width = _random.Next(5, 15), Height = 10, Fill = new SolidColorBrush(Color.FromRgb((byte)_random.Next(100, 255), (byte)_random.Next(100), (byte)_random.Next(100))) };
                Canvas.SetLeft(el, _random.Next(0, 550));
                Canvas.SetTop(el, _random.Next(0, 550));
                IshiharaCanvas.Children.Add(el);
            }
        }
    }

    public class OptotypeChar
    {
        public string Character { get; set; }
        public int Angle { get; set; } = 0;
    }
}