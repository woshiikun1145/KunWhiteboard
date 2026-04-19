using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Media;

namespace KunWhiteboard
{
    public partial class InkWindow : Window
    {
        [DllImport("user32.dll", SetLastError = true)]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;

        public enum EditingMode { None, Ink, Erase }

        public InkWindow()
        {
            InitializeComponent();
            this.Loaded += (s, e) =>
            {
                SetClickThrough(true);
            };
            MainInkCanvas.DefaultDrawingAttributes.Color = Colors.Red;
            MainInkCanvas.DefaultDrawingAttributes.Width = 4;
            MainInkCanvas.DefaultDrawingAttributes.Height = 4;
            MainInkCanvas.DefaultDrawingAttributes.FitToCurve = true;
        }

        public void SetClickThrough(bool enable)
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int style = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (enable)
                SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_LAYERED);
            else
                SetWindowLong(hwnd, GWL_EXSTYLE, (style & ~WS_EX_TRANSPARENT) | WS_EX_LAYERED);
        }

        public void SetEditingMode(EditingMode mode)
        {
            switch (mode)
            {
                case EditingMode.None:
                    MainInkCanvas.EditingMode = InkCanvasEditingMode.None;
                    break;
                case EditingMode.Ink:
                    MainInkCanvas.EditingMode = InkCanvasEditingMode.Ink;
                    break;
                case EditingMode.Erase:
                    MainInkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
                    break;
            }
        }

        public void Undo()
        {
            if (MainInkCanvas.Strokes.Count > 0)
                MainInkCanvas.Strokes.RemoveAt(MainInkCanvas.Strokes.Count - 1);
        }

        public void Redo()
        {
            // 暂不实现
        }

        public void Clear()
        {
            MainInkCanvas.Strokes.Clear();
        }
    }
}