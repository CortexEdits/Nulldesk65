using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;

namespace KeyFlow;

public partial class MainWindow : Window
{
    private NotifyIcon? tray;
    private KeyboardEngine? engine;
    public MainWindow()
    {
        InitializeComponent();
        tray = new NotifyIcon { Text = "KeyFlow", Icon = System.Drawing.SystemIcons.Application, Visible = true };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Открыть KeyFlow", null, (_, _) => ShowWindow());
        menu.Items.Add("Выход", null, (_, _) => Close());
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => ShowWindow();
    }
    private void ShowWindow() { Show(); WindowState = WindowState.Normal; Activate(); }
    private void AutoToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (AutoToggle.IsChecked == true)
        {
            engine ??= new KeyboardEngine();
            engine.Start();
            StatusText.Text = "Мониторинг клавиатуры включён";
        }
        else
        {
            engine?.Stop();
            StatusText.Text = "Автоматическое исправление выключено";
        }
    }
    private void Overview_Click(object sender, RoutedEventArgs e) => SetPage("WORKSPACE / OVERVIEW", "Всё под контролем.", "Ваш умный помощник для русского и английского.");
    private void Auto_Click(object sender, RoutedEventArgs e) => SetPage("WORKSPACE / AUTOMATION", "Автопереключение.", "Включайте и выключайте автоматический мониторинг ввода на главной панели.");
    private void Exceptions_Click(object sender, RoutedEventArgs e) => SetPage("WORKSPACE / EXCEPTIONS", "Ваши исключения.", "Список приложений и слов-исключений появится в следующей версии.");
    private void Settings_Click(object sender, RoutedEventArgs e) => SetPage("WORKSPACE / SETTINGS", "Настройки.", "Горячие клавиши, звуки и параметры запуска будут добавлены далее.");
    private void SetPage(string eyebrow, string title, string subtitle) { PageEyebrow.Text = eyebrow; PageTitle.Text = title; PageSubtitle.Text = subtitle; }
    protected override void OnStateChanged(EventArgs e) { base.OnStateChanged(e); if (WindowState == WindowState.Minimized) Hide(); }
    protected override void OnClosed(EventArgs e) { engine?.Dispose(); if (tray != null) { tray.Visible = false; tray.Dispose(); } base.OnClosed(e); }
}
