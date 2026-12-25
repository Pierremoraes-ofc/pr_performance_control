using Master.Controls;
using Master.Services;

namespace Master;

public partial class Sistemas
{
    private readonly ThemedCheckBox _keepWidgetsOnDesktop = new();
    private bool _loadingStartupSetting;

    private void BuildDesktopVisibilitySetting()
    {
        groupBox3.Height = 148;
        _keepWidgetsOnDesktop.Text = LanguageManager.Get("rato.setting.keep_widgets_on_desktop");
        _keepWidgetsOnDesktop.SetBounds(6, 111, groupBox3.ClientSize.Width - 12, 30);
        _keepWidgetsOnDesktop.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _keepWidgetsOnDesktop.Font = checkBox_start_system.Font;
        _keepWidgetsOnDesktop.Checked = JsonConfigService.Settings.KeepWidgetsOnShowDesktop;
        _keepWidgetsOnDesktop.CheckedChanged += (_, _) =>
        {
            JsonConfigService.Settings.KeepWidgetsOnShowDesktop = _keepWidgetsOnDesktop.Checked;
            JsonConfigService.SaveSettings();
            DesktopWidgetVisibility.SetEnabled(_keepWidgetsOnDesktop.Checked);
        };
        groupBox3.Controls.Add(_keepWidgetsOnDesktop);
        DesktopWidgetVisibility.SetEnabled(_keepWidgetsOnDesktop.Checked);
    }

    private void LoadStartupSetting()
    {
        var settings = JsonConfigService.Settings;
        try
        {
            bool registered = StartupManager.EnsureRegistration(settings.StartWithWindows);
            if (settings.StartWithWindows != registered)
            {
                settings.StartWithWindows = registered;
                JsonConfigService.SaveSettings();
            }
            SetStartupCheckbox(registered);
        }
        catch (Exception ex) when (StartupManager.IsRegistrationError(ex))
        {
            System.Diagnostics.Debug.WriteLine(ex);
            SetStartupCheckbox(settings.StartWithWindows);
        }
    }

    private void SetStartupCheckbox(bool enabled)
    {
        _loadingStartupSetting = true;
        try { checkBox_start_system.Checked = enabled; }
        finally { _loadingStartupSetting = false; }
    }
}
