using System.IO;
using System.Windows;
using CropShot.Services;
using WinForms = System.Windows.Forms;

namespace CropShot;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        FolderBox.Text = SettingsService.Current.SaveFolder;
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        using var dialog = new WinForms.FolderBrowserDialog
        {
            Description = "Choose the folder where cropped screenshots are saved.",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };
        if (Directory.Exists(FolderBox.Text))
        {
            dialog.SelectedPath = FolderBox.Text;
        }

        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
        {
            FolderBox.Text = dialog.SelectedPath;
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        string folder = FolderBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(folder))
        {
            MessageBox.Show(this, "Please choose a folder.", "CropShot",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Cannot create that folder: {ex.Message}", "CropShot",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        SettingsService.Current.SaveFolder = folder;
        SettingsService.Save();
        DialogResult = true;
        Close();
    }
}
