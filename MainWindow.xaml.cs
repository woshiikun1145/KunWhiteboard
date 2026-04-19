using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KunWhiteboard
{
    public partial class MainWindow : Window
    {
        private readonly UndoManager _undoManager = new();
        private bool _isEraserMode = false;
        private bool _isSelectMode = true;
        private bool _isUpdatingFromUndoRedo = false;
        private System.Windows.Media.Color _currentBgColor = System.Windows.Media.Color.FromRgb(0x14, 0x27, 0x0E);
        private string _assetsPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");

        public MainWindow()
        {
            InitializeComponent();
            this.Loaded += (s, e) =>
            {
                SetSelectMode();
                UpdateBackground();
                _undoManager.Clear();
                _undoManager.PushState(MainInkCanvas.Strokes);

                // 启动提示
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    System.Windows.MessageBox.Show("尚存在一些已知的问题，例如：撤销/重做功能尚存在问题。\n还有刘老师你能不能把记下来没得给我个录音啊", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            };
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is not System.Windows.Controls.Button)
                this.DragMove();
        }

        private void AudioBtn_Click(object sender, RoutedEventArgs e)
        {
            string audioPath = System.IO.Path.Combine(_assetsPath, "jxlmd.mp3");
            if (File.Exists(audioPath))
            {
                try
                {
                    var process = new Process();
                    process.StartInfo = new ProcessStartInfo(audioPath) { UseShellExecute = true };
                    process.Start();
                }
                catch
                {
                    System.Windows.MessageBox.Show("无法播放音频文件。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                System.Windows.MessageBox.Show($"音频文件不存在：{audioPath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SelectBtn_Click(object sender, RoutedEventArgs e)
        {
            SetSelectMode();
            _isEraserMode = false;
            UpdateButtonStyles();
        }

        private void PenBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_isSelectMode && !_isEraserMode)
            {
                BrushPopup.IsOpen = true;
            }
            else
            {
                SetPenMode();
                _isEraserMode = false;
                UpdateButtonStyles();
            }
        }

        private void EraserBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_isEraserMode)
            {
                EraserPopup.IsOpen = true;
                EraserSlider.Value = 0;
            }
            else
            {
                SetEraserMode();
                _isEraserMode = true;
                UpdateButtonStyles();
            }
        }

        private void SetSelectMode()
        {
            _isSelectMode = true;
            MainInkCanvas.EditingMode = InkCanvasEditingMode.None;
            MainInkCanvas.IsHitTestVisible = false;
        }

        private void SetPenMode()
        {
            _isSelectMode = false;
            MainInkCanvas.EditingMode = InkCanvasEditingMode.Ink;
            MainInkCanvas.IsHitTestVisible = true;
        }

        private void SetEraserMode()
        {
            _isSelectMode = false;
            MainInkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            MainInkCanvas.IsHitTestVisible = true;
        }

        private void BrushSize_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag != null)
            {
                if (double.TryParse(btn.Tag.ToString(), out double size))
                {
                    MainInkCanvas.DefaultDrawingAttributes.Width = size;
                    MainInkCanvas.DefaultDrawingAttributes.Height = size;
                    SetPenMode();
                    BrushPopup.IsOpen = false;
                }
            }
        }

        private void PresetColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag != null)
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(btn.Tag.ToString()!);
                MainInkCanvas.DefaultDrawingAttributes.Color = color;
                SetPenMode();
                BrushPopup.IsOpen = false;
            }
        }

        private void CustomColorBtn_Click(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.ColorDialog();
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var color = System.Windows.Media.Color.FromArgb(dialog.Color.A, dialog.Color.R, dialog.Color.G, dialog.Color.B);
                MainInkCanvas.DefaultDrawingAttributes.Color = color;
                SetPenMode();
                BrushPopup.IsOpen = false;
            }
        }

        private void EraserSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (EraserSlider.Value >= 100)
            {
                ClearCanvas();
                EraserPopup.IsOpen = false;
            }
        }

        private void UndoBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_undoManager.CanUndo)
            {
                _isUpdatingFromUndoRedo = true;
                var prev = _undoManager.Undo(MainInkCanvas.Strokes);
                if (prev != null)
                {
                    MainInkCanvas.Strokes.Clear();
                    foreach (var stroke in prev)
                        MainInkCanvas.Strokes.Add(stroke);
                }
                _isUpdatingFromUndoRedo = false;
            }
        }

        private void RedoBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_undoManager.CanRedo)
            {
                _isUpdatingFromUndoRedo = true;
                var next = _undoManager.Redo(MainInkCanvas.Strokes);
                if (next != null)
                {
                    MainInkCanvas.Strokes.Clear();
                    foreach (var stroke in next)
                        MainInkCanvas.Strokes.Add(stroke);
                }
                _isUpdatingFromUndoRedo = false;
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Kun白板文件 (*.kwb-wbdata)|*.kwb-wbdata|PNG图片 (*.png)|*.png",
                DefaultExt = ".kwb-wbdata"
            };
            if (dialog.ShowDialog() == true)
            {
                SaveToFile(dialog.FileName);
            }
        }

        private void LoadBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Kun白板文件 (*.kwb-wbdata)|*.kwb-wbdata|PNG图片 (*.png)|*.png"
            };
            if (dialog.ShowDialog() == true)
            {
                LoadFromFile(dialog.FileName);
                _undoManager.Clear();
                _undoManager.PushState(MainInkCanvas.Strokes);
            }
        }

        private void SaveToFile(string path)
        {
            var rtb = new RenderTargetBitmap(
                (int)MainInkCanvas.ActualWidth, (int)MainInkCanvas.ActualHeight,
                96, 96, PixelFormats.Pbgra32);
            rtb.Render(MainInkCanvas);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = new FileStream(path, FileMode.Create);
            encoder.Save(fs);
        }

        private void LoadFromFile(string path)
        {
            try
            {
                var img = new BitmapImage(new Uri(path));
                var brush = new ImageBrush(img);
                MainInkCanvas.Background = brush;
            }
            catch { }
        }

        private void BgBtn_Click(object sender, RoutedEventArgs e)
        {
            _currentBgColor = _currentBgColor == System.Windows.Media.Color.FromRgb(0x14, 0x27, 0x0E)
                ? Colors.White
                : System.Windows.Media.Color.FromRgb(0x14, 0x27, 0x0E);
            this.Background = new SolidColorBrush(_currentBgColor);
        }

        private void UpdateBackground()
        {
            this.Background = new SolidColorBrush(_currentBgColor);
        }

        private void AnnotationBtn_Click(object sender, RoutedEventArgs e)
        {
            var annotationWindow = new AnnotationWindow();
            annotationWindow.Show();
            this.Hide();
            annotationWindow.Closed += (s, args) => this.Show();
        }

        private void ExitBtn_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void MainInkCanvas_StrokeCollected(object sender, InkCanvasStrokeCollectedEventArgs e)
        {
            if (!_isUpdatingFromUndoRedo)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!_isUpdatingFromUndoRedo)
                        _undoManager.PushState(MainInkCanvas.Strokes);
                }), System.Windows.Threading.DispatcherPriority.Background);
            }
        }

        private void ClearCanvas()
        {
            MainInkCanvas.Strokes.Clear();
            _undoManager.Clear();
            _undoManager.PushState(MainInkCanvas.Strokes);
        }

        private void UpdateButtonStyles()
        {
            SelectBtn.Background = _isSelectMode ? System.Windows.Media.Brushes.SkyBlue : System.Windows.Media.Brushes.LightGray;
            PenBtn.Background = (!_isSelectMode && !_isEraserMode) ? System.Windows.Media.Brushes.SkyBlue : System.Windows.Media.Brushes.LightGray;
            EraserBtn.Background = _isEraserMode ? System.Windows.Media.Brushes.SkyBlue : System.Windows.Media.Brushes.LightGray;
        }
    }
}