namespace Master
{
    partial class FormMenu
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMenu));
            panelLogo = new Panel();
            pictureBox1 = new PictureBox();
            lblTitle = new Label();
            panel1 = new Panel();
            icon_tools = new FontAwesome.Sharp.IconButton();
            panel_menu_tools = new Panel();
            icon_tools_screenrecorder = new FontAwesome.Sharp.IconButton();
            icon_tools_colorpicker = new FontAwesome.Sharp.IconButton();
            icon_desktop = new FontAwesome.Sharp.IconButton();
            panel_menu_desktop = new Panel();
            icon_desktop_extras = new FontAwesome.Sharp.IconButton();
            icon_desktop_motherboard = new FontAwesome.Sharp.IconButton();
            icon_desktop_usb = new FontAwesome.Sharp.IconButton();
            icon_desktop_disks = new FontAwesome.Sharp.IconButton();
            icon_desktop_network = new FontAwesome.Sharp.IconButton();
            icon_desktop_ram = new FontAwesome.Sharp.IconButton();
            icon_desktop_gpu = new FontAwesome.Sharp.IconButton();
            icon_desktop_cpu = new FontAwesome.Sharp.IconButton();
            icon_home = new FontAwesome.Sharp.IconButton();
            icon_system = new FontAwesome.Sharp.IconButton();
            panel_menu_system = new Panel();
            icon_system_info = new FontAwesome.Sharp.IconButton();
            icon_profile = new FontAwesome.Sharp.IconButton();
            icon_setting = new FontAwesome.Sharp.IconButton();
            panelLogo.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            panel_menu_tools.SuspendLayout();
            panel_menu_system.SuspendLayout();
            panel_menu_desktop.SuspendLayout();
            SuspendLayout();
            // 
            // panelLogo
            // 
            panelLogo.Controls.Add(pictureBox1);
            panelLogo.Controls.Add(lblTitle);
            panelLogo.Dock = DockStyle.Top;
            panelLogo.Location = new Point(0, 0);
            panelLogo.Name = "panelLogo";
            panelLogo.Size = new Size(234, 81);
            panelLogo.TabIndex = 0;
            panelLogo.MouseDown += panelLogo_MouseDown;
            panelLogo.MouseMove += panelLogo_MouseMove;
            panelLogo.MouseUp += panelLogo_MouseUp;
            // 
            // pictureBox1
            // 
            pictureBox1.Image = (Image)resources.GetObject("pictureBox1.Image");
            pictureBox1.Location = new Point(6, 18);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(28, 28);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 0;
            pictureBox1.TabStop = false;
            pictureBox1.MouseDown += panelLogo_MouseDown;
            pictureBox1.MouseMove += panelLogo_MouseMove;
            pictureBox1.MouseUp += panelLogo_MouseUp;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Source Code Pro", 9.5F, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(38, 16);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(160, 32);
            lblTitle.TabIndex = 1;
            lblTitle.Text = "PR PERFORMANCE\nCONTROL";
            lblTitle.MouseDown += panelLogo_MouseDown;
            lblTitle.MouseMove += panelLogo_MouseMove;
            lblTitle.MouseUp += panelLogo_MouseUp;
            // 
            // panel1
            // 
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(0, 365);
            panel1.Name = "panel1";
            panel1.Size = new Size(234, 196);
            panel1.TabIndex = 13;
            panel1.MouseDown += panelLogo_MouseDown;
            panel1.MouseMove += panelLogo_MouseMove;
            panel1.MouseUp += panelLogo_MouseUp;
            // 
            // icon_home
            // 
            icon_home.Dock = DockStyle.Top;
            icon_home.FlatStyle = FlatStyle.Flat;
            icon_home.FlatAppearance.BorderSize = 0;
            icon_home.ForeColor = Color.White;
            icon_home.IconChar = FontAwesome.Sharp.IconChar.House;
            icon_home.IconColor = Color.White;
            icon_home.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_home.IconSize = 25;
            icon_home.ImageAlign = ContentAlignment.MiddleLeft;
            icon_home.Location = new Point(0, 81);
            icon_home.Name = "icon_home";
            icon_home.Size = new Size(234, 30);
            icon_home.TabIndex = 17;
            icon_home.Text = "icon_home";
            icon_home.TextAlign = ContentAlignment.MiddleRight;
            icon_home.UseVisualStyleBackColor = true;
            icon_home.Click += icon_home_Click;
            icon_home.MouseHover += icon_home_MouseHover;
            // 
            // icon_system
            // 
            icon_system.Dock = DockStyle.Top;
            icon_system.FlatStyle = FlatStyle.Flat;
            icon_system.FlatAppearance.BorderSize = 0;
            icon_system.ForeColor = Color.White;
            icon_system.IconChar = FontAwesome.Sharp.IconChar.Microchip;
            icon_system.IconColor = Color.White;
            icon_system.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_system.IconSize = 25;
            icon_system.ImageAlign = ContentAlignment.MiddleLeft;
            icon_system.Location = new Point(0, 111);
            icon_system.Name = "icon_system";
            icon_system.Size = new Size(234, 30);
            icon_system.TabIndex = 19;
            icon_system.Text = "SISTEMA";
            icon_system.TextAlign = ContentAlignment.MiddleRight;
            icon_system.UseVisualStyleBackColor = true;
            icon_system.Click += icon_system_Click;
            icon_system.MouseHover += icon_system_MouseHover;
            // 
            // panel_menu_system
            // 
            panel_menu_system.BackColor = Color.FromArgb(50, 50, 50);
            panel_menu_system.Controls.Add(icon_system_info);
            panel_menu_system.Dock = DockStyle.Top;
            panel_menu_system.Location = new Point(0, 141);
            panel_menu_system.Name = "panel_menu_system";
            panel_menu_system.Size = new Size(234, 35);
            panel_menu_system.TabIndex = 22;
            panel_menu_system.Visible = false;
            // 
            // icon_system_info
            // 
            icon_system_info.Dock = DockStyle.Top;
            icon_system_info.FlatStyle = FlatStyle.Flat;
            icon_system_info.FlatAppearance.BorderSize = 0;
            icon_system_info.ForeColor = Color.White;
            icon_system_info.IconChar = FontAwesome.Sharp.IconChar.CircleInfo;
            icon_system_info.IconColor = Color.White;
            icon_system_info.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_system_info.IconSize = 22;
            icon_system_info.ImageAlign = ContentAlignment.MiddleLeft;
            icon_system_info.Location = new Point(0, 0);
            icon_system_info.Name = "icon_system_info";
            icon_system_info.Size = new Size(234, 35);
            icon_system_info.TabIndex = 0;
            icon_system_info.Text = "Informações";
            icon_system_info.TextAlign = ContentAlignment.MiddleRight;
            icon_system_info.UseVisualStyleBackColor = true;
            icon_system_info.Click += icon_system_info_Click;
            // 
            // icon_profile
            // 
            icon_profile.Dock = DockStyle.Top;
            icon_profile.FlatStyle = FlatStyle.Flat;
            icon_profile.FlatAppearance.BorderSize = 0;
            icon_profile.ForeColor = Color.White;
            icon_profile.IconChar = FontAwesome.Sharp.IconChar.User;
            icon_profile.IconColor = Color.White;
            icon_profile.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_profile.IconSize = 25;
            icon_profile.ImageAlign = ContentAlignment.MiddleLeft;
            icon_profile.Location = new Point(0, 335);
            icon_profile.Name = "icon_profile";
            icon_profile.Size = new Size(234, 30);
            icon_profile.TabIndex = 18;
            icon_profile.Text = "icon_profile";
            icon_profile.TextAlign = ContentAlignment.MiddleRight;
            icon_profile.UseVisualStyleBackColor = true;
            icon_profile.Click += icon_profile_Click;
            icon_profile.MouseHover += icon_profile_MouseHover;
            // 
            // icon_tools
            // 
            icon_tools.Dock = DockStyle.Top;
            icon_tools.FlatStyle = FlatStyle.Flat;
            icon_tools.FlatAppearance.BorderSize = 0;
            icon_tools.ForeColor = Color.White;
            icon_tools.IconChar = FontAwesome.Sharp.IconChar.Wrench;
            icon_tools.IconColor = Color.White;
            icon_tools.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_tools.IconSize = 25;
            icon_tools.ImageAlign = ContentAlignment.MiddleLeft;
            icon_tools.Location = new Point(0, 365);
            icon_tools.Name = "icon_tools";
            icon_tools.Size = new Size(234, 30);
            icon_tools.TabIndex = 20;
            icon_tools.Text = "icon_tools";
            icon_tools.TextAlign = ContentAlignment.MiddleRight;
            icon_tools.UseVisualStyleBackColor = true;
            icon_tools.Click += icon_tools_Click;
            icon_tools.MouseHover += icon_tools_MouseHover;
            // 
            // panel_menu_tools
            // 
            panel_menu_tools.BackColor = Color.FromArgb(50, 50, 50);
            panel_menu_tools.Controls.Add(icon_tools_screenrecorder);
            panel_menu_tools.Controls.Add(icon_tools_colorpicker);
            panel_menu_tools.Dock = DockStyle.Top;
            panel_menu_tools.Location = new Point(0, 395);
            panel_menu_tools.Name = "panel_menu_tools";
            panel_menu_tools.Size = new Size(234, 70);
            panel_menu_tools.TabIndex = 21;
            panel_menu_tools.Visible = false;
            // 
            // icon_tools_screenrecorder
            // 
            icon_tools_screenrecorder.Dock = DockStyle.Top;
            icon_tools_screenrecorder.FlatStyle = FlatStyle.Flat;
            icon_tools_screenrecorder.FlatAppearance.BorderSize = 0;
            icon_tools_screenrecorder.ForeColor = Color.White;
            icon_tools_screenrecorder.IconChar = FontAwesome.Sharp.IconChar.Video;
            icon_tools_screenrecorder.IconColor = Color.White;
            icon_tools_screenrecorder.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_tools_screenrecorder.IconSize = 22;
            icon_tools_screenrecorder.ImageAlign = ContentAlignment.MiddleLeft;
            icon_tools_screenrecorder.Location = new Point(0, 35);
            icon_tools_screenrecorder.Name = "icon_tools_screenrecorder";
            icon_tools_screenrecorder.Size = new Size(234, 35);
            icon_tools_screenrecorder.TabIndex = 1;
            icon_tools_screenrecorder.Text = "Gravador de Tela";
            icon_tools_screenrecorder.TextAlign = ContentAlignment.MiddleRight;
            icon_tools_screenrecorder.UseVisualStyleBackColor = true;
            icon_tools_screenrecorder.Click += icon_tools_screenrecorder_Click;
            // 
            // icon_tools_colorpicker
            // 
            icon_tools_colorpicker.Dock = DockStyle.Top;
            icon_tools_colorpicker.FlatStyle = FlatStyle.Flat;
            icon_tools_colorpicker.FlatAppearance.BorderSize = 0;
            icon_tools_colorpicker.ForeColor = Color.White;
            icon_tools_colorpicker.IconChar = FontAwesome.Sharp.IconChar.EyeDropper;
            icon_tools_colorpicker.IconColor = Color.White;
            icon_tools_colorpicker.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_tools_colorpicker.IconSize = 22;
            icon_tools_colorpicker.ImageAlign = ContentAlignment.MiddleLeft;
            icon_tools_colorpicker.Location = new Point(0, 0);
            icon_tools_colorpicker.Name = "icon_tools_colorpicker";
            icon_tools_colorpicker.Size = new Size(234, 35);
            icon_tools_colorpicker.TabIndex = 0;
            icon_tools_colorpicker.Text = "Color Picker";
            icon_tools_colorpicker.TextAlign = ContentAlignment.MiddleRight;
            icon_tools_colorpicker.UseVisualStyleBackColor = true;
            icon_tools_colorpicker.Click += icon_tools_colorpicker_Click;
            // 
            // icon_desktop
            // 
            icon_desktop.Dock = DockStyle.Top;
            icon_desktop.FlatStyle = FlatStyle.Flat;
            icon_desktop.FlatAppearance.BorderSize = 0;
            icon_desktop.ForeColor = Color.White;
            icon_desktop.IconChar = FontAwesome.Sharp.IconChar.Desktop;
            icon_desktop.IconColor = Color.White;
            icon_desktop.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop.IconSize = 25;
            icon_desktop.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop.Location = new Point(0, 465);
            icon_desktop.Name = "icon_desktop";
            icon_desktop.Size = new Size(234, 30);
            icon_desktop.TabIndex = 23;
            icon_desktop.Text = "ÁREA DE TRABALHO";
            icon_desktop.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop.UseVisualStyleBackColor = true;
            icon_desktop.Click += icon_desktop_Click;
            icon_desktop.MouseHover += icon_desktop_MouseHover;
            // 
            // panel_menu_desktop
            // 
            panel_menu_desktop.BackColor = Color.FromArgb(50, 50, 50);
            panel_menu_desktop.Controls.Add(icon_desktop_extras);
            panel_menu_desktop.Controls.Add(icon_desktop_motherboard);
            panel_menu_desktop.Controls.Add(icon_desktop_usb);
            panel_menu_desktop.Controls.Add(icon_desktop_disks);
            panel_menu_desktop.Controls.Add(icon_desktop_network);
            panel_menu_desktop.Controls.Add(icon_desktop_ram);
            panel_menu_desktop.Controls.Add(icon_desktop_gpu);
            panel_menu_desktop.Controls.Add(icon_desktop_cpu);
            panel_menu_desktop.Dock = DockStyle.Top;
            panel_menu_desktop.Location = new Point(0, 495);
            panel_menu_desktop.Name = "panel_menu_desktop";
            panel_menu_desktop.Size = new Size(234, 240);
            panel_menu_desktop.TabIndex = 24;
            panel_menu_desktop.Visible = false;
            // 
            // icon_desktop_cpu
            // 
            icon_desktop_cpu.Dock = DockStyle.Top;
            icon_desktop_cpu.FlatStyle = FlatStyle.Flat;
            icon_desktop_cpu.FlatAppearance.BorderSize = 0;
            icon_desktop_cpu.ForeColor = Color.White;
            icon_desktop_cpu.IconChar = FontAwesome.Sharp.IconChar.Microchip;
            icon_desktop_cpu.IconColor = Color.White;
            icon_desktop_cpu.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_cpu.IconSize = 20;
            icon_desktop_cpu.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_cpu.Location = new Point(0, 0);
            icon_desktop_cpu.Name = "icon_desktop_cpu";
            icon_desktop_cpu.Size = new Size(234, 30);
            icon_desktop_cpu.TabIndex = 0;
            icon_desktop_cpu.Text = "CPU";
            icon_desktop_cpu.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_cpu.UseVisualStyleBackColor = true;
            icon_desktop_cpu.Click += icon_desktop_cpu_Click;
            // 
            // icon_desktop_gpu
            // 
            icon_desktop_gpu.Dock = DockStyle.Top;
            icon_desktop_gpu.FlatStyle = FlatStyle.Flat;
            icon_desktop_gpu.FlatAppearance.BorderSize = 0;
            icon_desktop_gpu.ForeColor = Color.White;
            icon_desktop_gpu.IconChar = FontAwesome.Sharp.IconChar.Tv;
            icon_desktop_gpu.IconColor = Color.White;
            icon_desktop_gpu.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_gpu.IconSize = 20;
            icon_desktop_gpu.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_gpu.Location = new Point(0, 30);
            icon_desktop_gpu.Name = "icon_desktop_gpu";
            icon_desktop_gpu.Size = new Size(234, 30);
            icon_desktop_gpu.TabIndex = 1;
            icon_desktop_gpu.Text = "GPU";
            icon_desktop_gpu.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_gpu.UseVisualStyleBackColor = true;
            icon_desktop_gpu.Click += icon_desktop_gpu_Click;
            // 
            // icon_desktop_ram
            // 
            icon_desktop_ram.Dock = DockStyle.Top;
            icon_desktop_ram.FlatStyle = FlatStyle.Flat;
            icon_desktop_ram.FlatAppearance.BorderSize = 0;
            icon_desktop_ram.ForeColor = Color.White;
            icon_desktop_ram.IconChar = FontAwesome.Sharp.IconChar.Memory;
            icon_desktop_ram.IconColor = Color.White;
            icon_desktop_ram.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_ram.IconSize = 20;
            icon_desktop_ram.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_ram.Location = new Point(0, 60);
            icon_desktop_ram.Name = "icon_desktop_ram";
            icon_desktop_ram.Size = new Size(234, 30);
            icon_desktop_ram.TabIndex = 2;
            icon_desktop_ram.Text = "RAM";
            icon_desktop_ram.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_ram.UseVisualStyleBackColor = true;
            icon_desktop_ram.Click += icon_desktop_ram_Click;
            // 
            // icon_desktop_network
            // 
            icon_desktop_network.Dock = DockStyle.Top;
            icon_desktop_network.FlatStyle = FlatStyle.Flat;
            icon_desktop_network.FlatAppearance.BorderSize = 0;
            icon_desktop_network.ForeColor = Color.White;
            icon_desktop_network.IconChar = FontAwesome.Sharp.IconChar.NetworkWired;
            icon_desktop_network.IconColor = Color.White;
            icon_desktop_network.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_network.IconSize = 20;
            icon_desktop_network.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_network.Location = new Point(0, 90);
            icon_desktop_network.Name = "icon_desktop_network";
            icon_desktop_network.Size = new Size(234, 30);
            icon_desktop_network.TabIndex = 3;
            icon_desktop_network.Text = "Rede";
            icon_desktop_network.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_network.UseVisualStyleBackColor = true;
            icon_desktop_network.Click += icon_desktop_network_Click;
            // 
            // icon_desktop_disks
            // 
            icon_desktop_disks.Dock = DockStyle.Top;
            icon_desktop_disks.FlatStyle = FlatStyle.Flat;
            icon_desktop_disks.FlatAppearance.BorderSize = 0;
            icon_desktop_disks.ForeColor = Color.White;
            icon_desktop_disks.IconChar = FontAwesome.Sharp.IconChar.Hdd;
            icon_desktop_disks.IconColor = Color.White;
            icon_desktop_disks.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_disks.IconSize = 20;
            icon_desktop_disks.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_disks.Location = new Point(0, 120);
            icon_desktop_disks.Name = "icon_desktop_disks";
            icon_desktop_disks.Size = new Size(234, 30);
            icon_desktop_disks.TabIndex = 4;
            icon_desktop_disks.Text = "Discos";
            icon_desktop_disks.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_disks.UseVisualStyleBackColor = true;
            icon_desktop_disks.Click += icon_desktop_disks_Click;
            // 
            // icon_desktop_usb
            // 
            icon_desktop_usb.Dock = DockStyle.Top;
            icon_desktop_usb.FlatStyle = FlatStyle.Flat;
            icon_desktop_usb.FlatAppearance.BorderSize = 0;
            icon_desktop_usb.ForeColor = Color.White;
            icon_desktop_usb.IconChar = FontAwesome.Sharp.IconChar.Usb;
            icon_desktop_usb.IconColor = Color.White;
            icon_desktop_usb.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_usb.IconSize = 20;
            icon_desktop_usb.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_usb.Location = new Point(0, 150);
            icon_desktop_usb.Name = "icon_desktop_usb";
            icon_desktop_usb.Size = new Size(234, 30);
            icon_desktop_usb.TabIndex = 5;
            icon_desktop_usb.Text = "USB";
            icon_desktop_usb.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_usb.UseVisualStyleBackColor = true;
            icon_desktop_usb.Click += icon_desktop_usb_Click;
            // 
            // icon_desktop_motherboard
            // 
            icon_desktop_motherboard.Dock = DockStyle.Top;
            icon_desktop_motherboard.FlatStyle = FlatStyle.Flat;
            icon_desktop_motherboard.FlatAppearance.BorderSize = 0;
            icon_desktop_motherboard.ForeColor = Color.White;
            icon_desktop_motherboard.IconChar = FontAwesome.Sharp.IconChar.Server;
            icon_desktop_motherboard.IconColor = Color.White;
            icon_desktop_motherboard.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_motherboard.IconSize = 20;
            icon_desktop_motherboard.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_motherboard.Location = new Point(0, 180);
            icon_desktop_motherboard.Name = "icon_desktop_motherboard";
            icon_desktop_motherboard.Size = new Size(234, 30);
            icon_desktop_motherboard.TabIndex = 6;
            icon_desktop_motherboard.Text = "Motherboard";
            icon_desktop_motherboard.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_motherboard.UseVisualStyleBackColor = true;
            icon_desktop_motherboard.Click += icon_desktop_motherboard_Click;
            // 
            // icon_desktop_extras
            // 
            icon_desktop_extras.Dock = DockStyle.Top;
            icon_desktop_extras.FlatStyle = FlatStyle.Flat;
            icon_desktop_extras.FlatAppearance.BorderSize = 0;
            icon_desktop_extras.ForeColor = Color.White;
            icon_desktop_extras.IconChar = FontAwesome.Sharp.IconChar.PlusCircle;
            icon_desktop_extras.IconColor = Color.White;
            icon_desktop_extras.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_desktop_extras.IconSize = 20;
            icon_desktop_extras.ImageAlign = ContentAlignment.MiddleLeft;
            icon_desktop_extras.Location = new Point(0, 210);
            icon_desktop_extras.Name = "icon_desktop_extras";
            icon_desktop_extras.Size = new Size(234, 30);
            icon_desktop_extras.TabIndex = 7;
            icon_desktop_extras.Text = "Extras";
            icon_desktop_extras.TextAlign = ContentAlignment.MiddleRight;
            icon_desktop_extras.UseVisualStyleBackColor = true;
            icon_desktop_extras.Click += icon_desktop_extras_Click;
            // 
            // icon_setting
            // 
            icon_setting.Dock = DockStyle.Bottom;
            icon_setting.FlatStyle = FlatStyle.Flat;
            icon_setting.FlatAppearance.BorderSize = 0;
            icon_setting.ForeColor = Color.White;
            icon_setting.IconChar = FontAwesome.Sharp.IconChar.Gear;
            icon_setting.IconColor = Color.White;
            icon_setting.IconFont = FontAwesome.Sharp.IconFont.Auto;
            icon_setting.IconSize = 25;
            icon_setting.ImageAlign = ContentAlignment.MiddleLeft;
            icon_setting.Location = new Point(0, 531);
            icon_setting.Name = "icon_setting";
            icon_setting.Size = new Size(234, 30);
            icon_setting.TabIndex = 19;
            icon_setting.Text = "icon_setting";
            icon_setting.TextAlign = ContentAlignment.MiddleRight;
            icon_setting.UseVisualStyleBackColor = true;
            icon_setting.Click += icon_setting_Click;
            icon_setting.MouseHover += icon_setting_MouseHover;
            // 
            // FormMenu
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(40, 40, 40);
            ClientSize = new Size(234, 561);
            Controls.Add(icon_setting);
            Controls.Add(panel1);
            Controls.Add(icon_profile);
            Controls.Add(panel_menu_desktop);
            Controls.Add(icon_desktop);
            Controls.Add(panel_menu_tools);
            Controls.Add(icon_tools);
            Controls.Add(panel_menu_system);
            Controls.Add(icon_system);
            Controls.Add(icon_home);
            Controls.Add(panelLogo);
            Font = new Font("Source Code Pro", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            FormBorderStyle = FormBorderStyle.None;
            Name = "FormMenu";
            ShowInTaskbar = false;
            Text = "FormMenu";
            Load += FormMenu_Load;
            Paint += FormMenu_Paint;
            panelLogo.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            panel_menu_tools.ResumeLayout(false);
            panel_menu_system.ResumeLayout(false);
            panel_menu_desktop.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel panelLogo;
        private PictureBox pictureBox1;
        private Label lblTitle;
        private Panel panel1;
        private FontAwesome.Sharp.IconButton icon_system;
        private Panel panel_menu_system;
        private FontAwesome.Sharp.IconButton icon_system_info;
        private FontAwesome.Sharp.IconButton icon_tools;
        private Panel panel_menu_tools;
        private FontAwesome.Sharp.IconButton icon_tools_colorpicker;
        private FontAwesome.Sharp.IconButton icon_tools_screenrecorder;
        private FontAwesome.Sharp.IconButton icon_desktop;
        private Panel panel_menu_desktop;
        private FontAwesome.Sharp.IconButton icon_desktop_cpu;
        private FontAwesome.Sharp.IconButton icon_desktop_gpu;
        private FontAwesome.Sharp.IconButton icon_desktop_ram;
        private FontAwesome.Sharp.IconButton icon_desktop_network;
        private FontAwesome.Sharp.IconButton icon_desktop_disks;
        private FontAwesome.Sharp.IconButton icon_desktop_usb;
        private FontAwesome.Sharp.IconButton icon_desktop_motherboard;
        private FontAwesome.Sharp.IconButton icon_desktop_extras;
        private FontAwesome.Sharp.IconButton icon_home;
        private FontAwesome.Sharp.IconButton icon_profile;
        private FontAwesome.Sharp.IconButton icon_setting;
    }
}