using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Models;
using Master.Services;

namespace Master.Controls
{
    public class ProfileControl : UserControl
    {
        private IconPictureBox _picHeaderIcon;
        private Label _lblHeaderTitle;
        private Label _lblHeaderSubtitle;

        private GroupBox _grpSelector;
        private Label _lblSelectPrompt;
        private ComboBox _cmbProfiles;
        private IconButton _btnApply;
        private IconButton _btnSaveCurrent;
        private IconButton _btnNew;
        private IconButton _btnDuplicate;
        private IconButton _btnRename;
        private IconButton _btnDelete;

        private GroupBox _grpSummary;
        private Label _lblSummaryName;
        private Label _lblSummaryDesc;
        private Label _lblSummaryUpdated;

        private Label _lblVideoTitle;
        private Label _lblVideoDetails;
        private Label _lblAudioTitle;
        private Label _lblAudioDetails;
        private Label _lblHudTitle;
        private Label _lblHudDetails;
        private Label _lblVisualTitle;
        private Label _lblVisualDetails;

        public event Action<UserProfile>? OnProfileApplied;

        public ProfileControl()
        {
            InitializeComponents();
            ProfileManagerService.OnProfilesChanged += RefreshProfileList;
            ProfileManagerService.OnProfileApplied += (p) => RefreshSummary();
            RefreshProfileList();
            ApplyTheme(Master.biblioteca.DayNight == 1);
        }

        private void InitializeComponents()
        {
            this.SuspendLayout();
            this.Size = new Size(500, 385);

            // 1. Header
            _picHeaderIcon = new IconPictureBox
            {
                Location = new Point(10, 8),
                Size = new Size(24, 24),
                IconChar = IconChar.UserGear,
                IconSize = 22,
                IconColor = Color.FromArgb(0, 200, 255),
                BackColor = Color.Transparent
            };

            _lblHeaderTitle = new Label
            {
                Location = new Point(38, 8),
                Size = new Size(300, 16),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "PERFIL E PRESETS DO USUÁRIO",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lblHeaderSubtitle = new Label
            {
                Location = new Point(38, 24),
                Size = new Size(450, 14),
                Font = new Font("Segoe UI", 7F),
                ForeColor = Color.FromArgb(140, 140, 140),
                Text = "Gerencie presets personalizados para gravação de jogos, tutoriais ou apresentações",
                TextAlign = ContentAlignment.MiddleLeft
            };

            // 2. Profile Selector & Actions Box
            _grpSelector = new GroupBox
            {
                Location = new Point(12, 42),
                Size = new Size(506, 76),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Text = "Gerenciamento de Perfis"
            };

            _lblSelectPrompt = new Label
            {
                Location = new Point(8, 16),
                Size = new Size(68, 21),
                Text = "Selecionar:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbProfiles = new ComboBox
            {
                Location = new Point(78, 16),
                Size = new Size(244, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.5F)
            };
            _cmbProfiles.SelectedIndexChanged += (s, e) => RefreshSummary();

            _btnApply = new IconButton
            {
                Location = new Point(328, 15),
                Size = new Size(84, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.Check,
                IconSize = 12,
                IconColor = Color.FromArgb(0, 220, 140),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Aplicar"
            };
            _btnApply.FlatAppearance.BorderColor = Color.FromArgb(0, 160, 100);
            _btnApply.Click += (s, e) => ApplySelectedProfile();

            _btnSaveCurrent = new IconButton
            {
                Location = new Point(416, 15),
                Size = new Size(82, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.FloppyDisk,
                IconSize = 12,
                IconColor = Color.FromArgb(0, 180, 255),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Salvar"
            };
            _btnSaveCurrent.FlatAppearance.BorderColor = Color.FromArgb(0, 140, 200);
            _btnSaveCurrent.Click += (s, e) => SaveCurrentSettingsToProfile();

            // Bottom Buttons
            _btnNew = new IconButton
            {
                Location = new Point(8, 44),
                Size = new Size(116, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F),
                IconChar = IconChar.Plus,
                IconSize = 12,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Novo Perfil"
            };
            _btnNew.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnNew.Click += (s, e) => CreateNewProfile();

            _btnDuplicate = new IconButton
            {
                Location = new Point(130, 44),
                Size = new Size(116, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F),
                IconChar = IconChar.Clone,
                IconSize = 12,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Duplicar"
            };
            _btnDuplicate.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnDuplicate.Click += (s, e) => DuplicateSelectedProfile();

            _btnRename = new IconButton
            {
                Location = new Point(252, 44),
                Size = new Size(116, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F),
                IconChar = IconChar.PenToSquare,
                IconSize = 12,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Renomear"
            };
            _btnRename.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnRename.Click += (s, e) => RenameSelectedProfile();

            _btnDelete = new IconButton
            {
                Location = new Point(374, 44),
                Size = new Size(124, 23),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F),
                IconChar = IconChar.TrashCan,
                IconSize = 12,
                IconColor = Color.FromArgb(255, 90, 90),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Excluir"
            };
            _btnDelete.FlatAppearance.BorderColor = Color.FromArgb(120, 50, 50);
            _btnDelete.Click += (s, e) => DeleteSelectedProfile();

            _grpSelector.Controls.Add(_lblSelectPrompt);
            _grpSelector.Controls.Add(_cmbProfiles);
            _grpSelector.Controls.Add(_btnApply);
            _grpSelector.Controls.Add(_btnSaveCurrent);
            _grpSelector.Controls.Add(_btnNew);
            _grpSelector.Controls.Add(_btnDuplicate);
            _grpSelector.Controls.Add(_btnRename);
            _grpSelector.Controls.Add(_btnDelete);

            // 3. Summary GroupBox
            _grpSummary = new GroupBox
            {
                Location = new Point(12, 122),
                Size = new Size(506, 260),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Text = "Resumo das Configurações do Preset"
            };

            _lblSummaryName = new Label
            {
                Location = new Point(10, 18),
                Size = new Size(340, 20),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 220, 160),
                Text = "Perfil 1 - Padrão"
            };

            _lblSummaryUpdated = new Label
            {
                Location = new Point(356, 18),
                Size = new Size(140, 18),
                Font = new Font("Segoe UI", 7F),
                ForeColor = Color.FromArgb(140, 140, 140),
                Text = "Atualizado: Agora",
                TextAlign = ContentAlignment.MiddleRight
            };

            _lblSummaryDesc = new Label
            {
                Location = new Point(10, 38),
                Size = new Size(486, 30),
                Font = new Font("Segoe UI", 7.8F),
                ForeColor = Color.FromArgb(180, 180, 180),
                Text = "Descrição do perfil..."
            };

            // Section 1: Video
            _lblVideoTitle = new Label
            {
                Location = new Point(10, 72),
                Size = new Size(486, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 190, 255),
                Text = "📹 GRAVAÇÃO DE VÍDEO"
            };

            _lblVideoDetails = new Label
            {
                Location = new Point(20, 90),
                Size = new Size(476, 28),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Fonte: Tela Principal | Resolução: 1080p | Qualidade: 100%"
            };

            // Section 2: Audio
            _lblAudioTitle = new Label
            {
                Location = new Point(10, 120),
                Size = new Size(486, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 190, 255),
                Text = "🔊 ÁUDIO & MIXAGEM"
            };

            _lblAudioDetails = new Label
            {
                Location = new Point(20, 138),
                Size = new Size(476, 28),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Loopback PC: Ativado | Microfone: Headset | Áudio Separado: Desativado"
            };

            // Section 3: HUD & Overlay
            _lblHudTitle = new Label
            {
                Location = new Point(10, 168),
                Size = new Size(486, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 190, 255),
                Text = "🎯 COMPORTAMENTO & NOTIFICAÇÕES"
            };

            _lblHudDetails = new Label
            {
                Location = new Point(20, 186),
                Size = new Size(476, 28),
                Font = new Font("Segoe UI", 7.8F),
                Text = "HUD Flutuante: Ativo | Radar Mouse: Ativo | Silenciar Notificações: Sim"
            };

            // Section 4: Visual & Theme
            _lblVisualTitle = new Label
            {
                Location = new Point(10, 216),
                Size = new Size(486, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 190, 255),
                Text = "🎨 APARÊNCIA DO SISTEMA"
            };

            _lblVisualDetails = new Label
            {
                Location = new Point(20, 233),
                Size = new Size(476, 18),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Tema: Escuro | Borda: #00FF00 (1%) | Opacidade Sistema: 100%"
            };

            _grpSummary.Controls.Add(_lblSummaryName);
            _grpSummary.Controls.Add(_lblSummaryUpdated);
            _grpSummary.Controls.Add(_lblSummaryDesc);
            _grpSummary.Controls.Add(_lblVideoTitle);
            _grpSummary.Controls.Add(_lblVideoDetails);
            _grpSummary.Controls.Add(_lblAudioTitle);
            _grpSummary.Controls.Add(_lblAudioDetails);
            _grpSummary.Controls.Add(_lblHudTitle);
            _grpSummary.Controls.Add(_lblHudDetails);
            _grpSummary.Controls.Add(_lblVisualTitle);
            _grpSummary.Controls.Add(_lblVisualDetails);

            this.Controls.Add(_picHeaderIcon);
            this.Controls.Add(_lblHeaderTitle);
            this.Controls.Add(_lblHeaderSubtitle);
            this.Controls.Add(_grpSelector);
            this.Controls.Add(_grpSummary);

            this.ResumeLayout(false);
        }

        public void RefreshProfileList()
        {
            var selectedId = (_cmbProfiles.SelectedItem as ProfileComboItem)?.Id ?? ProfileManagerService.ActiveProfileId;

            _cmbProfiles.Items.Clear();
            foreach (var profile in ProfileManagerService.Profiles)
            {
                bool isActive = profile.Id == ProfileManagerService.ActiveProfileId;
                string display = isActive ? $"★ {profile.Name} (Ativo)" : profile.Name;
                _cmbProfiles.Items.Add(new ProfileComboItem { Id = profile.Id, Name = profile.Name, Display = display });
            }

            for (int i = 0; i < _cmbProfiles.Items.Count; i++)
            {
                if (((ProfileComboItem)_cmbProfiles.Items[i]).Id == selectedId)
                {
                    _cmbProfiles.SelectedIndex = i;
                    break;
                }
            }

            if (_cmbProfiles.SelectedIndex < 0 && _cmbProfiles.Items.Count > 0)
            {
                _cmbProfiles.SelectedIndex = 0;
            }

            RefreshSummary();
        }

        private void RefreshSummary()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            var profile = item != null 
                ? ProfileManagerService.Profiles.FirstOrDefault(p => p.Id == item.Id) 
                : ProfileManagerService.GetActiveProfile();

            if (profile == null) return;

            bool isActive = profile.Id == ProfileManagerService.ActiveProfileId;
            _lblSummaryName.Text = isActive ? $"★ {profile.Name} [ATIVO]" : profile.Name;
            _lblSummaryName.ForeColor = isActive ? Color.FromArgb(0, 220, 140) : Color.FromArgb(200, 200, 200);
            _lblSummaryUpdated.Text = $"Modificado: {profile.UpdatedAt:dd/MM/yyyy HH:mm}";
            _lblSummaryDesc.Text = string.IsNullOrWhiteSpace(profile.Description) ? "Preset personalizado com configurações salvas." : profile.Description;

            var s = profile.Settings;
            _lblVideoDetails.Text = $"Fonte: {(string.IsNullOrEmpty(s.RecorderCaptureSource) ? "Tela Principal" : s.RecorderCaptureSource)} | Resolução: {s.RecorderResolutionPreset} | Qualidade: {s.RecorderQuality} | Cursor: {(s.RecorderCaptureCursor ? "Sim" : "Não")}";
            _lblAudioDetails.Text = $"Som PC (Loopback): {(s.RecorderEnableLoopback ? "Ativo" : "Desativado")} | Microfone: {(string.IsNullOrEmpty(s.RecorderMicDevice) ? "Padrão" : s.RecorderMicDevice)} | Gravar Separado: {(s.RecorderSeparateAudio ? "Sim (.wav)" : "Não")}";
            _lblHudDetails.Text = $"HUD Flutuante: {(s.ShowRecordingHud ? "Ativo" : "Oculto")} | Atalho Cores: {s.HotkeyColorPicker} | Silenciar: {(s.MuteNotifications ? "Sim" : "Não")}";
            _lblVisualDetails.Text = $"Tema: {(s.DayNight == 1 ? "Escuro" : "Claro")} | Borda: {s.BorderColorHex} ({s.BorderSize}%) | Opacidade Sistema: {(int)(s.SystemOpacity * 100)}%";

            _btnDelete.Enabled = ProfileManagerService.Profiles.Count > 1;
        }

        private void ApplySelectedProfile()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            if (item == null) return;

            if (ProfileManagerService.ApplyProfile(item.Id))
            {
                var profile = ProfileManagerService.GetActiveProfile();
                Master.biblioteca.Notification("success", "Perfil Carregado", $"O perfil '{profile?.Name}' foi aplicado com sucesso!");
                RefreshProfileList();
                OnProfileApplied?.Invoke(profile!);
            }
        }

        private void SaveCurrentSettingsToProfile()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            if (item == null) return;

            var profile = ProfileManagerService.Profiles.FirstOrDefault(p => p.Id == item.Id);
            if (profile != null)
            {
                profile.Settings = JsonConfigService.Settings.Clone();
                profile.UpdatedAt = DateTime.Now;
                ProfileManagerService.SaveProfiles();
                Master.biblioteca.Notification("success", "Perfil Atualizado", $"Configurações atuais salvas no perfil '{profile.Name}'!");
                RefreshSummary();
            }
        }

        private void CreateNewProfile()
        {
            string profileName = PromptDialog("Novo Perfil", "Digite um nome para o novo perfil:", $"Perfil {ProfileManagerService.Profiles.Count + 1}");
            if (!string.IsNullOrWhiteSpace(profileName))
            {
                var created = ProfileManagerService.CreateProfile(profileName);
                ProfileManagerService.ApplyProfile(created.Id);
                Master.biblioteca.Notification("success", "Perfil Criado", $"Perfil '{created.Name}' criado e ativado!");
                RefreshProfileList();
                OnProfileApplied?.Invoke(created);
            }
        }

        private void DuplicateSelectedProfile()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            if (item == null) return;

            string newName = PromptDialog("Duplicar Perfil", "Nome da cópia:", $"{item.Name} (Cópia)");
            if (!string.IsNullOrWhiteSpace(newName))
            {
                var copy = ProfileManagerService.DuplicateProfile(item.Id, newName);
                if (copy != null)
                {
                    Master.biblioteca.Notification("success", "Perfil Duplicado", $"Cópia '{copy.Name}' criada com sucesso!");
                    RefreshProfileList();
                }
            }
        }

        private void RenameSelectedProfile()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            if (item == null) return;

            string newName = PromptDialog("Renomear Perfil", "Novo nome do perfil:", item.Name);
            if (!string.IsNullOrWhiteSpace(newName))
            {
                var profile = ProfileManagerService.Profiles.FirstOrDefault(p => p.Id == item.Id);
                if (profile != null)
                {
                    profile.Name = newName.Trim();
                    profile.UpdatedAt = DateTime.Now;
                    ProfileManagerService.SaveProfiles();
                    Master.biblioteca.Notification("info", "Perfil Renomeado", $"Perfil renomeado para '{profile.Name}'!");
                    RefreshProfileList();
                }
            }
        }

        private void DeleteSelectedProfile()
        {
            var item = _cmbProfiles.SelectedItem as ProfileComboItem;
            if (item == null) return;

            if (ProfileManagerService.Profiles.Count <= 1)
            {
                Master.biblioteca.Notification("warning", "Aviso", "Você precisa manter pelo menos um perfil.");
                return;
            }

            var confirm = MessageBox.Show($"Deseja realmente excluir o perfil '{item.Name}'?", "Confirmar Exclusão", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                ProfileManagerService.DeleteProfile(item.Id);
                Master.biblioteca.Notification("info", "Perfil Excluído", $"Perfil '{item.Name}' foi removido.");
                RefreshProfileList();
            }
        }

        private static string PromptDialog(string title, string prompt, string defaultValue = "")
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.Size = new Size(380, 160);
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.MinimizeBox = false;
                form.MaximizeBox = false;
                form.BackColor = Color.FromArgb(30, 30, 30);
                form.ForeColor = Color.White;

                var lbl = new Label { Left = 20, Top = 15, Width = 320, Text = prompt, ForeColor = Color.White };
                var txt = new TextBox { Left = 20, Top = 45, Width = 320, Text = defaultValue, BackColor = Color.FromArgb(45, 45, 45), ForeColor = Color.White };
                var btnOk = new Button { Text = "OK", Left = 175, Width = 80, Top = 80, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.FromArgb(0, 120, 80) };
                var btnCancel = new Button { Text = "Cancelar", Left = 260, Width = 80, Top = 80, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.FromArgb(60, 60, 60) };

                form.Controls.Add(lbl);
                form.Controls.Add(txt);
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;

                return form.ShowDialog() == DialogResult.OK ? txt.Text : "";
            }
        }

        public void ApplyTheme(bool isDark)
        {
            Color bg = isDark ? Color.FromArgb(18, 20, 24) : Color.FromArgb(240, 242, 246);
            Color fg = isDark ? Color.White : Color.FromArgb(20, 25, 35);
            Color secFg = isDark ? Color.FromArgb(180, 180, 180) : Color.FromArgb(70, 75, 85);
            Color boxBg = isDark ? Color.FromArgb(30, 32, 38) : Color.White;

            this.BackColor = bg;
            _lblHeaderTitle.ForeColor = fg;
            _grpSelector.ForeColor = secFg;
            _grpSummary.ForeColor = secFg;
            _lblSelectPrompt.ForeColor = fg;

            _cmbProfiles.BackColor = boxBg;
            _cmbProfiles.ForeColor = fg;

            _lblVideoDetails.ForeColor = secFg;
            _lblAudioDetails.ForeColor = secFg;
            _lblHudDetails.ForeColor = secFg;
            _lblVisualDetails.ForeColor = secFg;
        }

        public void ApplyLanguage()
        {
            // Future bilingual tokens if needed
        }

        private class ProfileComboItem
        {
            public string Id { get; set; } = "";
            public string Name { get; set; } = "";
            public string Display { get; set; } = "";
            public override string ToString() => Display;
        }
    }
}
