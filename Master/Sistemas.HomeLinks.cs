using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using FontAwesome.Sharp;
using Master.Controls;


namespace Master;

public partial class Sistemas
{
    private readonly Panel _homeLinks = new() { Size = new Size(176, 44), BackColor = Color.Transparent };
    private void BuildHomeLinks()
    {
        var hints = new ToolTip();
        var portfolio = new IconButton { IconChar = IconChar.Globe, IconSize = 28 };
        var github = new IconButton { IconChar = IconChar.Github, IconFont = IconFont.Brands, IconSize = 28 };
        var coffee = new Button();
        string icon = Path.Combine(AppContext.BaseDirectory, "Resources", "buy-me-a-coffee.png");
        if (File.Exists(icon))
        {
            using var image = Image.FromFile(icon);
            coffee.Image = new Bitmap(image, 32, 32);
        }
        else coffee.Text = "☕";
        Add(portfolio, "Portfólio", "https://pierremoraes-ofc.github.io/portifolio/");
        Add(github, "GitHub", "https://github.com/Pierremoraes-ofc");
        Add(coffee, "Buy Me a Coffee", "https://buymeacoffee.com/pierremoraes");
        panel_Dashboard.Controls.Add(_homeLinks);
        panel_Dashboard.Resize += (_, _) => PositionHomeLinks();
        Disposed += (_, _) => { hints.Dispose(); coffee.Image?.Dispose(); };
        PositionHomeLinks();
        ApplyHomeLinkColors();

        void Add(Button button, string name, string url)
        {
            button.AccessibleName = name;
            button.Cursor = Cursors.Hand;
            button.Click += (_, _) =>
            {
                try { using var browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Win32Exception ex) { MessageBox.Show(this, ex.Message, name, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            hints.SetToolTip(button, name);
            button.SetBounds(_homeLinks.Controls.Count * 66, 0, 44, 44);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Tag = "theme-fixed";
            button.UseVisualStyleBackColor = false;
            _homeLinks.Controls.Add(button);
        }
    }

    private void PositionHomeLinks()
    {
        int header = panel_mini_menu.Height;
        _homeLinks.Location = new Point((panel_Dashboard.ClientSize.Width - _homeLinks.Width) / 2,
            header + (panel_Dashboard.ClientSize.Height - header - _homeLinks.Height) / 2);
    }

    private void ApplyHomeLinkColors()
    {
        Color background = panel_Dashboard.BackColor;
        foreach (Button button in _homeLinks.Controls)
        {
            button.BackColor = background;
            button.ForeColor = PanelTheme.Icon;
            button.FlatAppearance.MouseOverBackColor = background;
            button.FlatAppearance.MouseDownBackColor = background;
            if (button is IconButton icon) icon.IconColor = PanelTheme.Icon;
        }
    }
}