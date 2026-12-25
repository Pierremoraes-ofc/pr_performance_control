using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Master.Controls;

namespace Master.Services;

internal static class AuxiliaryTaskbarTools
{
    internal static void OpenTool(string executable)
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, executable))
        {
            UseShellExecute = true
        });
    }

    internal static void Power(IWin32Window owner, bool restart)
    {
        string action = restart ? "Reiniciar" : "Desligar";
        if (MessageBox.Show(owner, $"{action} o computador agora?", action, MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"))
        {
            UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden
        };
        info.ArgumentList.Add(restart ? "/r" : "/s");
        info.ArgumentList.Add("/t");
        info.ArgumentList.Add("0");
        using var process = Process.Start(info);
    }

    internal static void Suspend(IWin32Window owner)
    {
        if (MessageBox.Show(owner, "Suspender o computador agora?", "Suspender", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes &&
            !Application.SetSuspendState(PowerState.Suspend, false, false))
            throw new InvalidOperationException("O Windows não conseguiu suspender o computador.");
    }

    internal static void ScheduleDiskOptimization(IWin32Window owner)
    {
        using var dialog = new Form
        {
            Text = "Agendar otimização de disco", ClientSize = new Size(390, 230), StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false
        };
        var drive = new ComboBox { Bounds = new Rectangle(145, 16, 227, 24), DropDownStyle = ComboBoxStyle.DropDownList };
        drive.Items.AddRange(DriveInfo.GetDrives().Where(item => item.DriveType == DriveType.Fixed && item.IsReady)
            .Select(item => (object)item.Name.TrimEnd('\\')).ToArray());
        var day = new ComboBox { Bounds = new Rectangle(145, 53, 227, 24), DropDownStyle = ComboBoxStyle.DropDownList };
        day.Items.AddRange(["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"]);
        day.SelectedIndex = 0;
        if (drive.Items.Count > 0) drive.SelectedIndex = 0;
        var time = new DateTimePicker { Bounds = new Rectangle(145, 90, 227, 24), Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm", ShowUpDown = true, Value = DateTime.Today.AddHours(3) };
        var status = new Label { Bounds = new Rectangle(15, 126, 360, 53), Text =
            "O Windows executará semanalmente a otimização adequada à unidade. Salvar substitui o agendamento PR dessa unidade." };
        var save = new Button { Text = "Salvar agendamento", Bounds = new Rectangle(192, 182, 180, 30), Enabled = drive.Items.Count > 0 };
        var cancel = new Button { Text = "Cancelar", Bounds = new Rectangle(15, 182, 94, 30), DialogResult = DialogResult.Cancel };
        save.Tag = "theme-primary";
        dialog.Controls.AddRange([Label("Unidade", 20), Label("Dia da semana", 57), Label("Horário", 94),
            drive, day, time, status, save, cancel]);
        dialog.CancelButton = cancel;
        dialog.AcceptButton = save;
        save.Click += async (_, _) =>
        {
            if (drive.SelectedItem is not string selected) return;
            save.Enabled = false;
            try
            {
                using var scheduled = Process.Start(CreateOptimizationCommand(selected, (DayOfWeek)day.SelectedIndex, time.Value));
                if (scheduled == null) throw new InvalidOperationException("O Agendador do Windows não foi aberto.");
                await scheduled.WaitForExitAsync();
                if (dialog.IsDisposed) return;
                if (scheduled.ExitCode != 0)
                    status.Text = "O Agendador do Windows recusou a tarefa. Revise as permissões da conta.";
                else
                {
                    MessageBox.Show(dialog, "Otimização semanal agendada.", "Agendador do Windows");
                    dialog.Close();
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { if (!dialog.IsDisposed) status.Text = "Solicitação de administrador cancelada."; }
            catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { if (!dialog.IsDisposed) status.Text = ex.Message; }
            finally { if (!save.IsDisposed) save.Enabled = true; }
        };
        PanelTheme.Apply(dialog);
        dialog.ShowDialog(owner);

        static Label Label(string text, int y) => new() { Text = text, Location = new Point(15, y), AutoSize = true };
    }

    internal static ProcessStartInfo CreateOptimizationCommand(string volume, DayOfWeek day, DateTime time)
    {
        if (volume.Length != 2 || !char.IsAsciiLetter(volume[0]) || volume[1] != ':' || (int)day is < 0 or > 6)
            throw new ArgumentException("Selecione uma unidade local e um dia da semana.");
        string drive = volume.ToUpperInvariant();
        string[] weekdays = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
        {
            UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden
        };
        string program = Path.Combine(Environment.SystemDirectory, "defrag.exe");
        string[] arguments = ["/Create", "/TN", $"PR Performance - Otimizar {drive[0]}", "/TR", $"\"{program}\" {drive} /O",
            "/SC", "WEEKLY", "/D", weekdays[(int)day], "/ST", time.ToString("HH:mm", CultureInfo.InvariantCulture),
            "/RU", "SYSTEM", "/RL", "HIGHEST", "/F"];
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }
}
