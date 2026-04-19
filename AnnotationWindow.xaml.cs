using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KunWhiteboard
{
    public partial class AnnotationWindow : Window
    {
        private readonly UndoManager _undoManager = new();
        private bool _isSelectMode = true;
        private bool _isEraserMode = false;
        private bool _isUpdatingFromUndoRedo = false;
        private bool _isDraggingBall = false;
        private System.Windows.Point _dragStart;
        private bool _toolbarVisible = true;

        public AnnotationWindow()
        {
            InitializeComponent();
            LoadIcons();
            this.Loaded += (s, e) =>
            {
                SetSelectMode();
                _undoManager.Clear();
                _undoManager.PushState(AnnotationInkCanvas.Strokes);
            };
        }

        private void LoadIcons()
        {
            string fbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "fb");
            LoadButtonIcon(AnnoSelectBtn, "select.png", fbPath);
            LoadButtonIcon(AnnoPenBtn, "brush.png", fbPath);
            LoadButtonIcon(AnnoEraserBtn, "eraser.png", fbPath);
            LoadButtonIcon(AnnoUndoBtn, "undo.png", fbPath);
            LoadButtonIcon(AnnoRedoBtn, "redo.png", fbPath);
            LoadButtonIcon(AnnoBackBtn, "back.png", fbPath);
            LoadBallIcon(System.IO.Path.Combine(fbPath, "floating_ball_icon.png"));
        }

        private void LoadButtonIcon(System.Windows.Controls.Button btn, string fileName, string fbPath)
        {
            string path = System.IO.Path.Combine(fbPath, fileName);
            if (File.Exists(path))
            {
                var img = new BitmapImage(new Uri(path));
                btn.Content = new System.Windows.Controls.Image { Source = img, Width = 24, Height = 24 };
            }
            else
            {
                btn.Content = btn.Tag?.ToString() ?? "";
            }
        }

        private void LoadBallIcon(string path)
        {
            if (File.Exists(path))
            {
                BallImage.Source = new BitmapImage(new Uri(path));
            }
            else
            {
                BallIcon.Background = System.Windows.Media.Brushes.White;
            }
        }

        private void Ball_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _isDraggingBall = true;
            _dragStart = e.GetPosition(this);
            FloatingBallContainer.CaptureMouse();
            e.Handled = true;
        }

        private void Ball_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_isDraggingBall)
            {
                System.Windows.Point current = e.GetPosition(this);
                double deltaX = current.X - _dragStart.X;
                double deltaY = current.Y - _dragStart.Y;
                FloatingBallContainer.Margin = new Thickness(
                    FloatingBallContainer.Margin.Left + deltaX,
                    FloatingBallContainer.Margin.Top + deltaY,
                    0, 0);
                _dragStart = current;
            }
        }

        private void Ball_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _isDraggingBall = false;
            FloatingBallContainer.ReleaseMouseCapture();
        }

        private void BallIcon_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _toolbarVisible = !_toolbarVisible;
            ToolbarPanel.Visibility = _toolbarVisible ? Visibility.Visible : Visibility.Collapsed;
            e.Handled = true;
        }

        private void AnnoSelectBtn_Click(object sender, RoutedEventArgs e)
        {
            SetSelectMode();
            _isEraserMode = false;
        }

        private void AnnoPenBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_isSelectMode && !_isEraserMode)
            {
                AnnoBrushPopup.IsOpen = true;
            }
            else
            {
                SetPenMode();
                _isEraserMode = false;
            }
        }

        private void AnnoEraserBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_isEraserMode)
            {
                AnnoEraserPopup.IsOpen = true;
                AnnoEraserSlider.Value = 0;
            }
            else
            {
                SetEraserMode();
                _isEraserMode = true;
            }
        }

        private void SetSelectMode()
        {
            _isSelectMode = true;
            AnnotationInkCanvas.EditingMode = InkCanvasEditingMode.None;
            AnnotationInkCanvas.IsHitTestVisible = false;
            this.Background = System.Windows.Media.Brushes.Transparent;
        }

        private void SetPenMode()
        {
            _isSelectMode = false;
            AnnotationInkCanvas.EditingMode = InkCanvasEditingMode.Ink;
            AnnotationInkCanvas.IsHitTestVisible = true;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
        }

        private void SetEraserMode()
        {
            _isSelectMode = false;
            AnnotationInkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            AnnotationInkCanvas.IsHitTestVisible = true;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
        }

        private void AnnoBrushSize_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag != null)
            {
                if (double.TryParse(btn.Tag.ToString(), out double size))
                {
                    AnnotationInkCanvas.DefaultDrawingAttributes.Width = size;
                    AnnotationInkCanvas.DefaultDrawingAttributes.Height = size;
                    SetPenMode();
                    AnnoBrushPopup.IsOpen = false;
                }
            }
        }

        private void AnnoPresetColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag != null)
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(btn.Tag.ToString()!);
                AnnotationInkCanvas.DefaultDrawingAttributes.Color = color;
                SetPenMode();
                AnnoBrushPopup.IsOpen = false;
            }
        }

        private void AnnoCustomColorBtn_Click(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.ColorDialog();
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var color = System.Windows.Media.Color.FromArgb(dialog.Color.A, dialog.Color.R, dialog.Color.G, dialog.Color.B);
                AnnotationInkCanvas.DefaultDrawingAttributes.Color = color;
                SetPenMode();
                AnnoBrushPopup.IsOpen = false;
            }
        }

        private void AnnoEraserSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (AnnoEraserSlider.Value >= 100)
            {
                ClearCanvas();
                AnnoEraserPopup.IsOpen = false;
            }
        }

        private void AnnoUndoBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_undoManager.CanUndo)
            {
                _isUpdatingFromUndoRedo = true;
                var prev = _undoManager.Undo(AnnotationInkCanvas.Strokes);
                if (prev != null)
                {
                    AnnotationInkCanvas.Strokes.Clear();
                    foreach (var stroke in prev)
                        AnnotationInkCanvas.Strokes.Add(stroke);
                }
                _isUpdatingFromUndoRedo = false;
            }
        }

        private void AnnoRedoBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_undoManager.CanRedo)
            {
                _isUpdatingFromUndoRedo = true;
                var next = _undoManager.Redo(AnnotationInkCanvas.Strokes);
                if (next != null)
                {
                    AnnotationInkCanvas.Strokes.Clear();
                    foreach (var stroke in next)
                        AnnotationInkCanvas.Strokes.Add(stroke);
                }
                _isUpdatingFromUndoRedo = false;
            }
        }

        private void AnnoBackBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void AnnotationInkCanvas_StrokeCollected(object sender, InkCanvasStrokeCollectedEventArgs e)
        {
            if (!_isUpdatingFromUndoRedo)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!_isUpdatingFromUndoRedo)
                        _undoManager.PushState(AnnotationInkCanvas.Strokes);
                }), System.Windows.Threading.DispatcherPriority.Background);
            }
        }

        private void ClearCanvas()
        {
            AnnotationInkCanvas.Strokes.Clear();
            _undoManager.Clear();
            _undoManager.PushState(AnnotationInkCanvas.Strokes);
        }
    }
}