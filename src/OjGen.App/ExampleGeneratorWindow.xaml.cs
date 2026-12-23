using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OjGen.Core;
using OjGen.Gui.Services;

namespace OjGen.Gui;

public partial class ExampleGeneratorWindow : Window
{
    private readonly Settings _st;
    private ConfigModel? _model;
    private ParamForm? _form;
    private ExampleGenerationResult? _lastResult;

    public ExampleGeneratorWindow(Settings settings)
    {
        InitializeComponent();
        _st = settings;
        cmbProblem.ItemsSource = Problems.All;
        cmbProblem.SelectedIndex = 0;
    }

    public void SetInitialProblem(Problem problem, Config config)
    {
        cmbProblem.SelectedItem = problem;
        if (problem != null)
        {
            _model = new ConfigModel(problem, config);
            _form = new ParamForm(_model, paramHost);
        }
    }

    private void CmbProblem_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (cmbProblem.SelectedItem is not Problem p) return;
        if (_model != null && _model.Problem.Id == p.Id) return;

        _model = new ConfigModel(p, p.DefaultConfig());
        _form = new ParamForm(_model, paramHost);
    }

    private void BtnRefreshProblems_Click(object sender, RoutedEventArgs e)
    {
        // Force refresh of problem list
        cmbProblem.ItemsSource = null;
        cmbProblem.ItemsSource = Problems.All;
    }

    private void CmbFormat_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Just for UI update if needed
    }

    private void BtnBrowseSolution_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Chọn lời giải chuẩn để sinh output",
            Filter = "Lời giải (*.c;*.cpp;*.cc;*.cxx;*.py;*.java;*.kt;*.pas;*.pp;*.cs;*.rs;*.go;*.exe;*.ojrun.json)|*.c;*.cpp;*.cc;*.cxx;*.c++;*.py;*.java;*.kt;*.pas;*.pp;*.cs;*.rs;*.go;*.exe;*.ojrun.json|Tất cả file (*.*)|*.*",
            CheckFileExists = true,
        };
        if (dlg.ShowDialog(this) == true) txtSolution.Text = dlg.FileName;
    }

    private async void BtnGenerate_Click(object sender, RoutedEventArgs e)
    {
        if (_model == null) return;

        if (!int.TryParse(txtCount.Text, out int count) || count < 1 || count > 10)
        {
            MessageBox.Show(this, "Số ví dụ phải là số nguyên từ 1 đến 10.", "Tham số không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ulong seed = 0;
        if (!string.IsNullOrWhiteSpace(txtSeed.Text) && !Util.ParseULL(txtSeed.Text, out seed))
        {
            MessageBox.Show(this, "Seed phải là số nguyên không âm.", "Seed không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string? solutionPath = string.IsNullOrWhiteSpace(txtSolution.Text) ? null : txtSolution.Text;
        if (solutionPath != null && !File.Exists(solutionPath))
        {
            MessageBox.Show(this, "Không tìm thấy file lời giải: " + solutionPath, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        ExampleOutputFormat format = GetSelectedFormat();
        bool includeOutput = chkIncludeOutput.IsChecked == true;
        bool includeExplanation = chkIncludeExplanation.IsChecked == true;

        btnGenerate.IsEnabled = false;
        btnSave.IsEnabled = false;
        lblStatus.Text = "Đang sinh ví dụ…";

        try
        {
            var options = new ExampleGenerationOptions
            {
                Problem = _model.Problem,
                Config = _model.Effective(),
                ExampleCount = count,
                Seed = seed,
                OutputFormat = format,
                IncludeOutput = includeOutput,
                IncludeExplanation = includeExplanation,
                SolutionPath = solutionPath,
                Settings = _st,
                Log = new UiLog(Dispatcher),
            };

            _lastResult = await Task.Run(() => ExampleGenerator.Run(options));

            if (_lastResult.Ok)
            {
                txtPreview.Text = _lastResult.FormattedOutput;
                lblStatus.Text = $"Đã sinh {_lastResult.Examples.Count} ví dụ trong {_lastResult.Elapsed.TotalSeconds:F2}s. Định dạng: {format}.";
                btnSave.IsEnabled = true;
            }
            else
            {
                txtPreview.Text = "LỖI: " + _lastResult.Error;
                lblStatus.Text = "Sinh ví dụ thất bại.";
                MessageBox.Show(this, _lastResult.Error, "Lỗi sinh ví dụ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            txtPreview.Text = "LỖI: " + ex.Message;
            lblStatus.Text = "Lỗi không mong đợi.";
            MessageBox.Show(this, "Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            btnGenerate.IsEnabled = true;
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (_lastResult == null || !_lastResult.Ok) return;

        string ext = GetFileExtension();
        var dialog = new SaveFileDialog
        {
            Title = "Lưu ví dụ mẫu",
            Filter = $"{ext.ToUpper()} file (*{ext})|*{ext}|Tất cả file (*.*)|*.*",
            DefaultExt = ext,
            AddExtension = true,
            FileName = $"examples_{_model?.Problem.Id}_{DateTime.Now:yyyyMMdd_HHmm}{ext}",
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            AtomicFile.WriteAllText(dialog.FileName, _lastResult.FormattedOutput, new UTF8Encoding(false));
            lblStatus.Text = "Đã lưu: " + dialog.FileName;
            MessageBox.Show(this, "Đã lưu ví dụ mẫu ra:\n" + dialog.FileName, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);

            if (chkOpenAfterSave.IsChecked == true)
            {
                OpenPath(dialog.FileName);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không lưu được file: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private ExampleOutputFormat GetSelectedFormat()
    {
        if (cmbFormat.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            return Enum.Parse<ExampleOutputFormat>(tag, true);
        }
        return ExampleOutputFormat.Markdown;
    }

    private string GetFileExtension()
    {
        return GetSelectedFormat() switch
        {
            ExampleOutputFormat.Markdown => ".md",
            ExampleOutputFormat.Latex => ".tex",
            ExampleOutputFormat.Html => ".html",
            ExampleOutputFormat.PlainText => ".txt",
            _ => ".md",
        };
    }

    private static void OpenPath(string path)
    {
        try { Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show("Không mở được: " + path + "\n" + ex.Message); }
    }
}