using RaceElement.Util.Settings;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace RaceElement.Controls;

/// <summary>
/// Interaction logic for SettingsTab.xaml
/// </summary>
public partial class SettingsTab : UserControl
{
    public static SettingsTab Instance { get; private set; }

    private readonly GpuSettings _gpuSettings;
    private bool _loadingSettings;

    public SettingsTab()
    {
        InitializeComponent();
        Instance = this;
        _gpuSettings = new();

        toggleGpuAcceleration.Checked += ToggleGpuAcceleration_Checked;
        toggleGpuAcceleration.Unchecked += ToggleGpuAcceleration_Unchecked;

        this.Loaded += (s, e) => LoadSettings();
    }

    private void ToggleGpuAcceleration_Checked(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings)
            return;
        SaveSettings();
        MainWindow.Instance.EnqueueSnackbarMessage("GPU acceleration enabled. Takes effect on restart.");
    }

    private void ToggleGpuAcceleration_Unchecked(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings)
            return;
        SaveSettings();
        MainWindow.Instance.EnqueueSnackbarMessage("GPU acceleration disabled. Takes effect on restart.");
    }

    private void LoadSettings()
    {
        try
        {
            _loadingSettings = true;
            var settings = _gpuSettings.Get();
            toggleGpuAcceleration.IsChecked = settings.GpuAccelerationEnabled;
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
        }
        finally
        {
            _loadingSettings = false;
        }
    }

    private void SaveSettings()
    {
        try
        {
            var settings = _gpuSettings.Get();
            settings.GpuAccelerationEnabled = toggleGpuAcceleration.IsChecked.Value;
            _gpuSettings.Save(settings);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
        }
    }
}