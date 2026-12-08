using MaterialDesignThemes.Wpf;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static RaceElement.HUD.Overlay.Configuration.OverlayConfiguration;

namespace RaceElement.Controls.HUD.Controls.ValueControls;

internal sealed class ColorValueControl : IValueControl<System.Drawing.Color>
{
    System.Drawing.Color IValueControl<System.Drawing.Color>.Value { get; set; }

    private readonly ConfigField _field;
    public FrameworkElement Control => _grid;
    private readonly Grid _grid;

    public ColorValueControl(ConfigField configField)
    {
        _field = configField;
        _grid = new Grid()
        {
            Width = ControlConstants.ControlWidth,
            Height = 3 * RgbInputPanel.RowHeight, // one row per color channel
            Margin = new Thickness(0, 0, 7, 0),
            Background = new SolidColorBrush(Color.FromArgb(140, 2, 2, 2)),
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
        };

        // add columns for the color picker and RGB inputs
        // same proportions as the slider controls
        _grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(2, GridUnitType.Star) });
        _grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(10, GridUnitType.Star) });

        ColorPicker colorPicker = new()
        {
            HueSliderPosition = Dock.Bottom,
            Margin = new Thickness(0, 0, 0, -7),
        };
        System.Drawing.Color loadedColor = FromToString(configField.Value.ToString());
        colorPicker.Color = Color.FromArgb(loadedColor.A, loadedColor.R, loadedColor.G, loadedColor.B);

        _grid.Children.Add(colorPicker);
        Grid.SetColumn(colorPicker, 1);

        RgbInputPanel rgbInput = new();
        rgbInput.SetColor(colorPicker.Color);

        _grid.Children.Add(rgbInput);
        Grid.SetColumn(rgbInput, 0);

        // apply the entered RGB values to the color picker and save them, picker alpha stays unchanged
        rgbInput.RgbEntered += (r, g, b) =>
        {
            colorPicker.Color = Color.FromArgb(colorPicker.Color.A, r, g, b);
            SaveColor();
        };

        // show the RGB inputs only while hovering the control
        _grid.MouseEnter += (s, e) => rgbInput.ShowInputs();
        _grid.MouseLeave += (s, e) => rgbInput.ShowLabels();

        // when a color is picked, save it and update the RGB inputs
        // changes are detected on mouse release or on key release for keyboard control of the hue slider
        colorPicker.PreviewMouseLeftButtonUp += (s, e) => OnColorPicked();
        colorPicker.PreviewKeyUp += (s, e) =>
        {
            if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown)
            {
                OnColorPicked();
            }
        };

        void OnColorPicked()
        {
            SaveColor();
            rgbInput.SetColor(colorPicker.Color);
        }

        void SaveColor()
        {
            var drawingColor = System.Drawing.Color.FromArgb(colorPicker.Color.A, colorPicker.Color.R, colorPicker.Color.G, colorPicker.Color.B);
            _field.Value = drawingColor.ToString();

            Save();
        }
    }

    private System.Drawing.Color FromToString(string value)
    {
        try
        {
            if (value.Contains("#") || (value.Contains("[") && !value.Contains("A=")))
            {
                string replacement = value.Replace("Color [", "");
                replacement = replacement.Replace("]", "");
                System.Drawing.Color color = (System.Drawing.Color)new System.Drawing.ColorConverter().ConvertFromString(replacement);
                return color;
            }

            if (value.Contains("A") && value.Contains("R") && value.Contains("G") && value.Contains("B"))
            {
                try
                {
                    int a = int.Parse(value.Split('A')[1].Split(',')[0].Replace("=", ""));
                    int r = int.Parse(value.Split('R')[1].Split(',')[0].Replace("=", ""));
                    int g = int.Parse(value.Split('G')[1].Split(',')[0].Replace("=", ""));
                    int b = int.Parse(value.Split('B')[1].Split(']')[0].Replace("=", ""));
                    return System.Drawing.Color.FromArgb(a, r, g, b);
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e.StackTrace);
                    return System.Drawing.Color.Red;
                }
            }
            else
            {
                try
                {
                    string[] split = value.Split(',');
                    int r = int.Parse(split[0]);
                    int g = int.Parse(split[1]);
                    int b = int.Parse(split[2]);
                    return System.Drawing.Color.FromArgb(255, r, g, b);
                }
                catch (Exception ea)
                {
                    Debug.WriteLine(ea);
                    return System.Drawing.Color.Red;
                }
            }
        }
        catch (Exception e) { Debug.WriteLine(e.StackTrace); }
        return System.Drawing.Color.Red;
    }

    public void Save()
    {
        ConfigurationControls.SaveOverlayConfigField(_field);
    }

    /// <summary>
    /// Three text boxes with validation for the red, green and blue channel values. Shown as labels until hovered.<br/>
    /// Raises the <see cref="RgbEntered"/> event when the user commits valid values.
    /// </summary>
    private sealed class RgbInputPanel : StackPanel
    {
        public const int RowHeight = 24;

        private readonly Label _redLabel;
        private readonly Label _greenLabel;
        private readonly Label _blueLabel;

        private readonly TextBox _redBox;
        private readonly TextBox _greenBox;
        private readonly TextBox _blueBox;

        /// <summary>
        /// Last valid RGB values. The labels and text boxes are restored to these on invalid input.
        /// </summary>
        private (byte R, byte G, byte B) _current;

        /// <summary>
        /// Raised when new RGB values are committed.
        /// </summary>
        public event Action<byte, byte, byte>? RgbEntered;

        public RgbInputPanel()
        {
            Orientation = Orientation.Vertical;
            VerticalAlignment = VerticalAlignment.Center;

            Children.Add(CreateRow("R", "Red", out _redLabel, out _redBox));
            Children.Add(CreateRow("G", "Green", out _greenLabel, out _greenBox));
            Children.Add(CreateRow("B", "Blue", out _blueLabel, out _blueBox));

            foreach (TextBox box in (TextBox[])[_redBox, _greenBox, _blueBox])
            {
                // pasting does not raise PreviewTextInput, so it is validated here
                DataObject.AddPastingHandler(box, (s, e) =>
                {
                    e.CancelCommand();
                    PasteChannel(box, e.DataObject.GetData(DataFormats.UnicodeText) as string);
                });

                // read box values only on mouse leave, lost focus or the enter key to avoid reading half-typed values
                box.LostFocus += (s, e) => ApplyBoxes();
                box.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Enter)
                    {
                        ApplyBoxes();
                    }
                };
            }
        }

        /// <summary>
        /// Sets the displayed RGB values from <paramref name="color"/>. Alpha is ignored.
        /// </summary>
        public void SetColor(Color color)
        {
            _current = (color.R, color.G, color.B);
            ShowCurrent();
        }

        /// <summary>
        /// Swaps labels for text boxes.
        /// </summary>
        public void ShowInputs()
        {
            SetInputsVisible(true);
            ShowCurrent();
        }

        /// <summary>
        /// Swaps text boxes for labels and commits the entered values.
        /// </summary>
        public void ShowLabels()
        {
            SetInputsVisible(false);
            ApplyBoxes();
        }

        /// <summary>
        /// Sets the visibility of text boxes and labels based on <paramref name="visible"/>.
        /// </summary>
        private void SetInputsVisible(bool visible)
        {
            _redLabel.Visibility = _greenLabel.Visibility = _blueLabel.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
            _redBox.Visibility = _greenBox.Visibility = _blueBox.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Renders the RGB values of <see cref="_current"/> inside the labels and text boxes.
        /// </summary>
        private void ShowCurrent()
        {
            _redLabel.Content = _current.R;
            _greenLabel.Content = _current.G;
            _blueLabel.Content = _current.B;

            _redBox.Text = _current.R.ToString();
            _greenBox.Text = _current.G.ToString();
            _blueBox.Text = _current.B.ToString();
        }

        /// <summary>
        /// Commits valid RGB values of the text boxes to <see cref="_current"/> and raises <see cref="RgbEntered"/> when they change.
        /// </summary>
        private void ApplyBoxes()
        {
            // accept whole numbers from 0-255
            if (byte.TryParse(_redBox.Text, out byte r) && byte.TryParse(_greenBox.Text, out byte g) && byte.TryParse(_blueBox.Text, out byte b))
            {
                if ((r, g, b) != _current)
                {
                    _current = (r, g, b);
                    RgbEntered?.Invoke(r, g, b);
                }
            }

            // restore the last valid values or normalize valid ones (e.g. 007 -> 7)
            ShowCurrent();
        }

        /// <summary>
        /// Replaces the value of <paramref name="box"/> with the trimmed pasted text when it is<br/>
        /// a whole number from 0-255, otherwise the box is reset to its last valid value.
        /// </summary>
        private void PasteChannel(TextBox box, string? text)
        {
            if (text != null && byte.TryParse(text.Trim(), out byte value))
            {
                box.Text = value.ToString();
                box.CaretIndex = box.Text.Length;
                return;
            }

            ShowCurrent();
        }

        /// <summary>
        /// Creates a row of a single color channel. The label and text box share the same space with only one being visible at a time.
        /// </summary>
        /// <param name="channel">Letter shown in front of the value (e.g. R).</param>
        /// <param name="toolTip">Tooltip text shown on the text box (e.g. the channel name).</param>
        /// <param name="label">The created label of the value.</param>
        /// <param name="box">The created text box of the value.</param>
        private static DockPanel CreateRow(string channel, string toolTip, out Label label, out TextBox box)
        {
            DockPanel row = new() { Height = RowHeight };
            TextBlock letter = new()
            {
                Text = channel,
                Width = 12,
                Margin = new Thickness(7, 0, 0, 0),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
            };
            DockPanel.SetDock(letter, Dock.Left);
            row.Children.Add(letter);

            label = CreateLabel();
            box = CreateBox(toolTip);
            Grid valueSpaceGrid = new();
            valueSpaceGrid.Children.Add(label);
            valueSpaceGrid.Children.Add(box);
            row.Children.Add(valueSpaceGrid);

            return row;
        }

        /// <summary>
        /// Creates a right aligned label for a single color channel.
        /// </summary>
        private static Label CreateLabel()
        {
            return new Label()
            {
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                HorizontalContentAlignment = HorizontalAlignment.Right,
            };
        }

        /// <summary>
        /// Creates a hidden text box for a single color channel with digit-only typing and select-all on focus.
        /// </summary>
        /// <param name="toolTip">Tooltip text shown on the box (e.g. the channel name).</param>
        private static TextBox CreateBox(string toolTip)
        {
            TextBox box = new()
            {
                Visibility = Visibility.Collapsed,
                MaxLength = 3,
                TextAlignment = TextAlignment.Right,
                ContextMenu = null,
                Background = Brushes.Black,
                ToolTip = toolTip,
            };
            ToolTipService.SetInitialShowDelay(box, 0);
            TextFieldAssist.SetCharacterCounterVisibility(box, Visibility.Collapsed);

            // block non-digit typing
            box.PreviewTextInput += (s, e) => e.Handled = !e.Text.All(char.IsAsciiDigit);

            // select the whole value on keyboard focus ...
            box.GotKeyboardFocus += (s, e) => box.SelectAll();
            // ... and on mouse click (WPF otherwise puts the caret on mouse-up and drops the selection)
            box.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!box.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    box.Focus();
                }
            };

            return box;
        }
    }
}
