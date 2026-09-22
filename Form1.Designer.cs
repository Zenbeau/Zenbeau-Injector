using System.Windows.Forms;

namespace Zenbeau_Injector
{
    partial class Form1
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.btnInject = new System.Windows.Forms.Button();
            this.pnlInjectAccent = new System.Windows.Forms.Panel();
            this.pnlBrowseAccent = new System.Windows.Forms.Panel();
            this.pnlRefreshAccent = new System.Windows.Forms.Panel();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.txtFilePath = new System.Windows.Forms.TextBox();
            this.cmbProcesses = new System.Windows.Forms.ComboBox();
            this.label_processes = new System.Windows.Forms.Label();
            this.label_path = new System.Windows.Forms.Label();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.chkWatchProcess = new System.Windows.Forms.CheckBox();
            this.lblWatchStatus = new Zenbeau_Injector.ShadowStatusLabel();
            this.lblProcessStatus = new Zenbeau_Injector.ShadowStatusLabel();
            this.lblDllStatus = new Zenbeau_Injector.ShadowStatusLabel();
            this.SuspendLayout();
            // 
            // btnInject
            // 
            this.btnInject.BackColor = System.Drawing.Color.LightGray;
            this.btnInject.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnInject.ForeColor = System.Drawing.Color.Black;
            this.btnInject.Location = new System.Drawing.Point(729, 28);
            this.btnInject.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.btnInject.Name = "btnInject";
            this.btnInject.Size = new System.Drawing.Size(104, 57);
            this.btnInject.TabIndex = 0;
            this.btnInject.Text = "Inject";
            this.btnInject.UseVisualStyleBackColor = true;
            this.btnInject.Click += new System.EventHandler(this.btnInject_Click);
            //
            // pnlInjectAccent
            //
            this.pnlInjectAccent.BackColor = System.Drawing.Color.Crimson;
            this.pnlInjectAccent.Location = new System.Drawing.Point(729, 85);
            this.pnlInjectAccent.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.pnlInjectAccent.Name = "pnlInjectAccent";
            this.pnlInjectAccent.Size = new System.Drawing.Size(104, 5);
            this.pnlInjectAccent.TabIndex = 11;
            //
            // pnlBrowseAccent
            //
            this.pnlBrowseAccent.BackColor = System.Drawing.SystemColors.MenuHighlight;
            this.pnlBrowseAccent.Location = new System.Drawing.Point(520, 85);
            this.pnlBrowseAccent.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.pnlBrowseAccent.Name = "pnlBrowseAccent";
            this.pnlBrowseAccent.Size = new System.Drawing.Size(163, 5);
            this.pnlBrowseAccent.TabIndex = 12;
            //
            // pnlRefreshAccent
            //
            this.pnlRefreshAccent.BackColor = System.Drawing.SystemColors.MenuHighlight;
            this.pnlRefreshAccent.Location = new System.Drawing.Point(127, 85);
            this.pnlRefreshAccent.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.pnlRefreshAccent.Name = "pnlRefreshAccent";
            this.pnlRefreshAccent.Size = new System.Drawing.Size(262, 5);
            this.pnlRefreshAccent.TabIndex = 13;
            // 
            // btnBrowse
            // 
            this.btnBrowse.BackColor = System.Drawing.Color.LightGray;
            this.btnBrowse.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBrowse.ForeColor = System.Drawing.Color.Black;
            this.btnBrowse.Location = new System.Drawing.Point(520, 28);
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(163, 57);
            this.btnBrowse.TabIndex = 1;
            this.btnBrowse.Text = "Browse File";
            this.btnBrowse.UseVisualStyleBackColor = true;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);
            // 
            // txtFilePath
            // 
            this.txtFilePath.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtFilePath.Location = new System.Drawing.Point(189, 122);
            this.txtFilePath.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.txtFilePath.Name = "txtFilePath";
            this.txtFilePath.ReadOnly = true;
            this.txtFilePath.Size = new System.Drawing.Size(898, 30);
            this.txtFilePath.TabIndex = 2;
            // 
            // cmbProcesses
            // 
            this.cmbProcesses.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cmbProcesses.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbProcesses.FormattingEnabled = true;
            this.cmbProcesses.Location = new System.Drawing.Point(257, 209);
            this.cmbProcesses.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.cmbProcesses.Name = "cmbProcesses";
            this.cmbProcesses.Size = new System.Drawing.Size(829, 33);
            this.cmbProcesses.TabIndex = 3;
            this.cmbProcesses.DropDown += new System.EventHandler(this.cmbProcesses_DropDown);
            this.cmbProcesses.MouseDown += new System.Windows.Forms.MouseEventHandler(this.cmbProcesses_MouseDown);
            // 
            // label_processes
            // 
            this.label_processes.AutoSize = true;
            this.label_processes.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_processes.Location = new System.Drawing.Point(61, 209);
            this.label_processes.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label_processes.Name = "label_processes";
            this.label_processes.Size = new System.Drawing.Size(181, 29);
            this.label_processes.TabIndex = 4;
            this.label_processes.Text = "Select Process:";
            // 
            // label_path
            // 
            this.label_path.AutoSize = true;
            this.label_path.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_path.Location = new System.Drawing.Point(61, 122);
            this.label_path.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label_path.Name = "label_path";
            this.label_path.Size = new System.Drawing.Size(114, 29);
            this.label_path.TabIndex = 5;
            this.label_path.Text = "File Path:";
            // 
            // btnRefresh
            // 
            this.btnRefresh.BackColor = System.Drawing.Color.LightGray;
            this.btnRefresh.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRefresh.ForeColor = System.Drawing.Color.Black;
            this.btnRefresh.Location = new System.Drawing.Point(127, 28);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(262, 57);
            this.btnRefresh.TabIndex = 6;
            this.btnRefresh.Text = "Refresh Process List";
            this.btnRefresh.UseVisualStyleBackColor = true;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // chkWatchProcess
            // 
            this.chkWatchProcess.AutoSize = true;
            this.chkWatchProcess.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkWatchProcess.Location = new System.Drawing.Point(257, 253);
            this.chkWatchProcess.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.chkWatchProcess.Name = "chkWatchProcess";
            this.chkWatchProcess.Size = new System.Drawing.Size(233, 29);
            this.chkWatchProcess.TabIndex = 7;
            this.chkWatchProcess.Text = "Watch favorite process";
            this.chkWatchProcess.UseVisualStyleBackColor = true;
            // 
            // lblWatchStatus
            // 
            this.lblWatchStatus.AutoSize = true;
            this.lblWatchStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblWatchStatus.ForeColor = System.Drawing.Color.White;
            this.lblWatchStatus.Location = new System.Drawing.Point(257, 292);
            this.lblWatchStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblWatchStatus.Name = "lblWatchStatus";
            this.lblWatchStatus.Size = new System.Drawing.Size(198, 24);
            this.lblWatchStatus.TabIndex = 8;
            this.lblWatchStatus.Text = "Watch status: Disabled";
            // 
            // lblProcessStatus
            // 
            this.lblProcessStatus.AutoSize = true;
            this.lblProcessStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblProcessStatus.ForeColor = System.Drawing.Color.White;
            this.lblProcessStatus.Location = new System.Drawing.Point(257, 346);
            this.lblProcessStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblProcessStatus.Name = "lblProcessStatus";
            this.lblProcessStatus.Size = new System.Drawing.Size(348, 24);
            this.lblProcessStatus.TabIndex = 9;
            this.lblProcessStatus.Text = "Process status: No process selected";
            // 
            // lblDllStatus
            // 
            this.lblDllStatus.AutoSize = true;
            this.lblDllStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDllStatus.ForeColor = System.Drawing.Color.White;
            this.lblDllStatus.Location = new System.Drawing.Point(257, 384);
            this.lblDllStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblDllStatus.Name = "lblDllStatus";
            this.lblDllStatus.Size = new System.Drawing.Size(271, 24);
            this.lblDllStatus.TabIndex = 10;
            this.lblDllStatus.Text = "DLL status: No DLL selected";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.SlateGray;
            this.ClientSize = new System.Drawing.Size(1188, 497);
            this.Controls.Add(this.lblDllStatus);
            this.Controls.Add(this.lblProcessStatus);
            this.Controls.Add(this.pnlInjectAccent);
            this.Controls.Add(this.pnlBrowseAccent);
            this.Controls.Add(this.pnlRefreshAccent);
            this.Controls.Add(this.btnRefresh);
            this.Controls.Add(this.chkWatchProcess);
            this.Controls.Add(this.lblWatchStatus);
            this.Controls.Add(this.label_path);
            this.Controls.Add(this.label_processes);
            this.Controls.Add(this.cmbProcesses);
            this.Controls.Add(this.txtFilePath);
            this.Controls.Add(this.btnBrowse);
            this.Controls.Add(this.btnInject);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.MaximizeBox = false;
            this.Name = "Form1";
            this.Text = "Zenbeau\'s Injector";
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnInject;
        private System.Windows.Forms.Panel pnlInjectAccent;
        private System.Windows.Forms.Panel pnlBrowseAccent;
        private System.Windows.Forms.Panel pnlRefreshAccent;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.TextBox txtFilePath;
        private System.Windows.Forms.ComboBox cmbProcesses;
        private System.Windows.Forms.Label label_processes;
        private Label label_path;
        private Button btnRefresh;
        private CheckBox chkWatchProcess;
        private Label lblWatchStatus;
        private Label lblProcessStatus;
        private Label lblDllStatus;
    }
}

